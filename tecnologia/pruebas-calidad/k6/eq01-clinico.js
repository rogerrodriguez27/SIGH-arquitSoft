// EQ-01 y EQ-06 con operaciones clínicas: 100 médicos trabajan 2 minutos mientras el ETL se ejecuta sin parar.
// Medida: el 95 % de las respuestas en 2 s o menos y menos del 1 % de errores. Datos ficticios.
import http from 'k6/http';
import { check, fail, sleep } from 'k6';
import { API, crearUsuarioListo, encabezados, prefijoEjecucion, tokenAdministrador } from './lib/comun.js';

const MEDICOS = 100;

export const options = {
  setupTimeout: '10m',
  scenarios: { medicos: { executor: 'constant-vus', vus: MEDICOS, duration: '2m' } },
  thresholds: {
    'http_req_duration{fase:medicion}': ['p(95)<2000'],
    'http_req_duration{operacion:buscar-paciente}': ['p(95)<2000'],
    'http_req_duration{operacion:consultar-historia}': ['p(95)<2000'],
    'http_req_duration{operacion:registrar-atencion}': ['p(95)<2000'],
    'http_req_duration{operacion:emitir-receta}': ['p(95)<2000'],
    'http_req_failed{fase:medicion}': ['rate<0.01'],
    checks: ['rate>0.99'],
  },
  tags: { fase: 'medicion' },
};

const post = (token, ruta, cuerpo, operacion) =>
  http.post(`${API}/api/v1/${ruta}`, JSON.stringify(cuerpo), { ...encabezados(token), tags: { operacion } });

export function setup() {
  const admin = tokenAdministrador();
  const prefijo = prefijoEjecucion();
  const tokens = [];
  for (let i = 0; i < MEDICOS; i++) tokens.push(crearUsuarioListo(admin, `${prefijo}m${i}`, ['Medico']).token);
  // Los pacientes ficticios los crea semilla_demo.py.
  const pacientes = post(tokens[0], 'pacientes/buscar', { busqueda: 'HC-0000' }, 'preparacion').json();
  if (!pacientes.length) fail('No hay pacientes: ejecute la semilla de demostración.');
  const codigo = (tipo) => http.get(`${API}/api/v1/catalogos/${tipo}?tamano=1`, encabezados(admin)).json('elementos.0.codigo');
  return { tokens, pacientes: pacientes.map((p) => p.id), cie10: codigo('cie10'), medicamento: codigo('medicamentos') };
}

export default function (d) {
  const token = d.tokens[(__VU - 1) % d.tokens.length];
  const paciente = d.pacientes[Math.floor(Math.random() * d.pacientes.length)];

  check(post(token, 'pacientes/buscar', { busqueda: 'ficticia' }, 'buscar-paciente'), { 'buscar → 200': (r) => r.status === 200 });
  check(http.get(`${API}/api/v1/pacientes/${paciente}/historia`, { ...encabezados(token), tags: { operacion: 'consultar-historia', name: 'historia' } }),
    { 'historia → 200': (r) => r.status === 200 });
  sleep(2);
  if (Math.random() < 0.2) {
    const atencion = http.post(`${API}/api/v1/pacientes/${paciente}/atenciones`,
      JSON.stringify({ evolucion: 'Evolución ficticia', codigosCie10: [d.cie10], tratamiento: 'Tratamiento ficticio' }),
      { ...encabezados(token), tags: { operacion: 'registrar-atencion', name: 'atenciones' } });
    check(atencion, { 'atención → 201': (r) => r.status === 201 });
    const receta = http.post(`${API}/api/v1/atenciones/${atencion.json('id')}/recetas`,
      JSON.stringify({ items: [{ codigoMedicamento: d.medicamento, dosis: '1', frecuencia: 'Cada 8 horas', duracionDias: 3, cantidad: 3 }] }),
      { ...encabezados(token), tags: { operacion: 'emitir-receta', name: 'recetas' } });
    check(receta, { 'receta → 201': (r) => r.status === 201 });
  }
  sleep(1);
}
