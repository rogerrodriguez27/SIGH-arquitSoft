import { useCallback, useEffect, useState } from 'react';
import { PRIORIDADES, TIPOS_INGRESO, listarPendientesTriaje, registrarTriaje, retirarIngreso, type Ingreso, type Prioridad, type SignosVitales } from '../api/admision';
import { useSesion } from '../auth/ContextoSesion';
import { mensajeDe } from '../components/BuscadorCatalogo';
import { Formulario } from '../components/Formulario';

const SIGNOS: { campo: keyof SignosVitales; etiqueta: string; paso?: string }[] = [
  { campo: 'temperatura', etiqueta: 'Temperatura (°C)', paso: '0.1' },
  { campo: 'frecuenciaCardiaca', etiqueta: 'Frecuencia cardiaca (lpm)' },
  { campo: 'frecuenciaRespiratoria', etiqueta: 'Frecuencia respiratoria (rpm)' },
  { campo: 'presionSistolica', etiqueta: 'Presión sistólica (mmHg)' },
  { campo: 'presionDiastolica', etiqueta: 'Presión diastólica (mmHg)' },
  { campo: 'saturacionOxigeno', etiqueta: 'Saturación de oxígeno (%)' },
  { campo: 'peso', etiqueta: 'Peso (kg)', paso: '0.01' },
  { campo: 'talla', etiqueta: 'Talla (cm)', paso: '0.1' },
];

/** Ingresos pendientes de triaje y registro de signos vitales, motivo y prioridad (HU03). */
export function Triaje() {
  const { tienePermiso } = useSesion();
  const [lista, setLista] = useState<Ingreso[]>([]);
  const [elegido, setElegido] = useState<Ingreso | null>(null);
  const [mensaje, setMensaje] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const cargar = useCallback(async () => {
    try {
      setLista(await listarPendientesTriaje());
      setError(null);
    } catch (e) {
      setError(mensajeDe(e));
    }
  }, []);

  useEffect(() => {
    void cargar();
  }, [cargar]);

  const retirar = async (i: Ingreso) => {
    try {
      await retirarIngreso(i.id);
      setMensaje(`Se marcó como retirado a ${i.paciente}.`);
      await cargar();
    } catch (e) {
      setError(mensajeDe(e));
    }
  };

  return (
    <main className="contenido">
      <h1>Pendientes de triaje</h1>
      {mensaje && <p role="status" className="aviso">{mensaje}</p>}
      {error && <p role="alert" className="error">{error}</p>}
      <button type="button" onClick={cargar}>Actualizar</button>
      {elegido && (
        <FormularioTriaje
          key={elegido.id}
          ingreso={elegido}
          alCancelar={() => setElegido(null)}
          alGuardar={async () => {
            setMensaje(`${elegido.paciente} está en la cola de atención.`);
            setElegido(null);
            await cargar();
          }}
        />
      )}
      <table>
        <thead><tr><th>Llegada</th><th>Historia</th><th>Paciente</th><th>Tipo</th><th>Acciones</th></tr></thead>
        <tbody>
          {lista.map((i) => (
            <tr key={i.id}>
              <td>{new Date(i.registradoEn).toLocaleTimeString('es-PE', { timeStyle: 'short' })}</td>
              <td>{i.numeroHistoria}</td>
              <td>{i.paciente}</td>
              <td>{TIPOS_INGRESO[i.tipo]}</td>
              <td className="acciones">
                {tienePermiso('triaje.registrar') && <button type="button" onClick={() => setElegido(i)}>Registrar triaje</button>}
                <button type="button" onClick={() => retirar(i)}>Se retiró</button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      {lista.length === 0 && <p className="vacio">No hay ingresos pendientes de triaje.</p>}
    </main>
  );
}

function FormularioTriaje({ ingreso, alGuardar, alCancelar }: { ingreso: Ingreso; alGuardar: () => Promise<void>; alCancelar: () => void }) {
  const [signos, setSignos] = useState<SignosVitales>({});
  const [motivo, setMotivo] = useState('');
  const [prioridad, setPrioridad] = useState<Prioridad | ''>('');

  return (
    <Formulario
      titulo={`Triaje de ${ingreso.paciente}`} alCancelar={alCancelar}
      alEnviar={async () => {
        await registrarTriaje(ingreso.id, { signos, motivo, prioridad: prioridad as Prioridad });
        await alGuardar();
      }}
    >
      <fieldset>
        <legend>Signos vitales (al menos uno)</legend>
        {SIGNOS.map((s) => (
          <label key={s.campo}>
            {s.etiqueta}
            <input
              type="number" step={s.paso ?? '1'} min={0} value={signos[s.campo] ?? ''}
              onChange={(e) => setSignos({ ...signos, [s.campo]: e.target.value === '' ? null : Number(e.target.value) })}
            />
          </label>
        ))}
      </fieldset>
      <label>
        Motivo de consulta
        <textarea required minLength={3} maxLength={500} rows={2} value={motivo} onChange={(e) => setMotivo(e.target.value)} />
      </label>
      <label>
        Prioridad
        <select required value={prioridad} onChange={(e) => setPrioridad(e.target.value as Prioridad)}>
          <option value="">Elija la prioridad</option>
          {Object.entries(PRIORIDADES).map(([v, t]) => <option key={v} value={v}>{t}</option>)}
        </select>
      </label>
    </Formulario>
  );
}
