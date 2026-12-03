import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { useParams } from 'react-router';
import { PRIORIDADES, consultarTriajes, obtenerPaciente, type Paciente, type Triaje } from '../api/admision';
import type { ElementoCatalogo, TipoCatalogo } from '../api/catalogos';
import {
  agregarAntecedente,
  agregarNota,
  consultarHistoria,
  emitirReceta,
  registrarAtencion,
  solicitarExamenes,
  type Atencion,
  type Historia,
  type ItemReceta,
} from '../api/historias';
import { useSesion } from '../auth/ContextoSesion';
import { BuscadorCatalogo, mensajeDe } from '../components/BuscadorCatalogo';
import { Formulario } from '../components/Formulario';

const fecha = (iso: string) => new Date(iso).toLocaleString('es-PE', { dateStyle: 'short', timeStyle: 'short' });

/** Historia clínica completa y registro de atenciones (HU04 a HU07). Lo firmado no se edita ni se elimina. */
export function HistoriaClinica() {
  const { pacienteId = '' } = useParams();
  const { sesion } = useSesion();
  const [historia, setHistoria] = useState<Historia | null>(null);
  const [paciente, setPaciente] = useState<Paciente | null>(null);
  const [triajes, setTriajes] = useState<Triaje[]>([]);
  const [formulario, setFormulario] = useState<string | null>(null);
  const [mensaje, setMensaje] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const cargar = useCallback(async () => {
    try {
      setHistoria(await consultarHistoria(pacienteId));
      setError(null);
    } catch (e) {
      setError(mensajeDe(e));
    }
  }, [pacienteId]);

  useEffect(() => {
    void cargar();
  }, [cargar]);

  // La identificación y el triaje son de Admisión: si fallan, la historia se muestra igual.
  useEffect(() => {
    obtenerPaciente(pacienteId).then(setPaciente, () => setPaciente(null));
    consultarTriajes(pacienteId).then(setTriajes, () => setTriajes([]));
  }, [pacienteId]);

  const guardar = async (operacion: Promise<unknown>, aviso: string) => {
    await operacion;
    setMensaje(aviso);
    setFormulario(null);
    await cargar();
  };
  const cerrar = () => setFormulario(null);

  if (!historia) {
    return (
      <main className="contenido">
        <h1>Historia clínica</h1>
        {error ? <p role="alert" className="error">{error}</p> : <p>Cargando…</p>}
      </main>
    );
  }

  return (
    <main className="contenido">
      <h1>Historia clínica {historia.numero}</h1>
      <p>
        {paciente && <><strong>{paciente.nombreCompleto}</strong> · {paciente.sexo}{paciente.fechaNacimiento && ` · Nacimiento: ${paciente.fechaNacimiento}`} · </>}
        Abierta el {fecha(historia.abiertaEn)}
      </p>
      {triajes[0] && <UltimoTriaje triaje={triajes[0]} />}
      {mensaje && <p role="status" className="aviso">{mensaje}</p>}
      {error && <p role="alert" className="error">{error}</p>}
      <div className="acciones">
        <button type="button" onClick={() => setFormulario('atencion')}>Nueva atención</button>
        <button type="button" onClick={() => setFormulario('antecedente')}>Nuevo antecedente</button>
      </div>

      {formulario === 'atencion' && (
        <FormularioAtencion
          alCancelar={cerrar}
          alGuardar={(datos) => guardar(registrarAtencion(pacienteId, datos), 'La atención quedó firmada.')}
        />
      )}
      {formulario === 'antecedente' && (
        <FormularioTexto
          titulo="Nuevo antecedente" etiqueta="Antecedente" maximo={1000} alCancelar={cerrar}
          alGuardar={(texto) => guardar(agregarAntecedente(pacienteId, texto), 'Se registró el antecedente.')}
        />
      )}

      <section aria-label="Antecedentes">
        <h2>Antecedentes</h2>
        {historia.antecedentes.length === 0 && <p className="vacio">Sin antecedentes registrados.</p>}
        <ul>
          {historia.antecedentes.map((a) => (
            <li key={a.id}>{a.descripcion} <small>({a.autor}, {fecha(a.registradoEn)})</small></li>
          ))}
        </ul>
      </section>

      <section aria-label="Atenciones">
        <h2>Atenciones</h2>
        {historia.atenciones.length === 0 && <p className="vacio">Sin atenciones registradas.</p>}
        {historia.atenciones.map((a) => (
          <TarjetaAtencion key={a.id} atencion={a}>
            <div className="acciones">
              <button type="button" onClick={() => setFormulario(`nota-${a.id}`)}>Nota de corrección</button>
              {a.medicoId === sesion?.usuario.id && (
                <>
                  <button type="button" onClick={() => setFormulario(`receta-${a.id}`)}>Emitir receta</button>
                  <button type="button" onClick={() => setFormulario(`orden-${a.id}`)}>Solicitar exámenes</button>
                </>
              )}
            </div>
            {formulario === `nota-${a.id}` && (
              <FormularioTexto
                titulo="Nota de corrección" etiqueta="Corrección" maximo={4000} alCancelar={cerrar}
                alGuardar={(texto) => guardar(agregarNota(a.id, texto), 'Se agregó la nota; el original no cambió.')}
              />
            )}
            {formulario === `receta-${a.id}` && (
              <FormularioReceta alCancelar={cerrar} alGuardar={(items) => guardar(emitirReceta(a.id, items), 'Se emitió la receta.')} />
            )}
            {formulario === `orden-${a.id}` && (
              <FormularioOrden alCancelar={cerrar} alGuardar={(codigos) => guardar(solicitarExamenes(a.id, codigos), 'Se envió la orden al laboratorio.')} />
            )}
          </TarjetaAtencion>
        ))}
      </section>
    </main>
  );
}

function UltimoTriaje({ triaje: t }: { triaje: Triaje }) {
  const s = t.signos;
  const signos = [
    s.temperatura != null && `T ${s.temperatura} °C`,
    s.frecuenciaCardiaca != null && `FC ${s.frecuenciaCardiaca}`,
    s.frecuenciaRespiratoria != null && `FR ${s.frecuenciaRespiratoria}`,
    s.presionSistolica != null && `PA ${s.presionSistolica}/${s.presionDiastolica}`,
    s.saturacionOxigeno != null && `SatO₂ ${s.saturacionOxigeno} %`,
    s.peso != null && `${s.peso} kg`,
    s.talla != null && `${s.talla} cm`,
  ].filter(Boolean);
  return (
    <section className="panel" aria-label="Último triaje">
      <h2>Último triaje · {fecha(t.registradoEn)}</h2>
      <p><strong>Prioridad {PRIORIDADES[t.prioridad]}</strong> · {t.motivo}</p>
      <p>{signos.join(' · ')}</p>
    </section>
  );
}

function TarjetaAtencion({ atencion: a, children }: { atencion: Atencion; children: ReactNode }) {
  return (
    <article className="panel" aria-label={`Atención del ${fecha(a.fechaFirma)}`}>
      <h3>{fecha(a.fechaFirma)} · {a.medico}</h3>
      <p><strong>Evolución:</strong> {a.evolucion}</p>
      <p><strong>Diagnósticos:</strong> {a.diagnosticos.map((d) => `${d.codigoCie10} ${d.descripcion}`).join('; ')}</p>
      <p><strong>Tratamiento:</strong> {a.tratamiento}</p>
      {a.notas.map((n) => (
        <p key={n.id} className="nota"><strong>Nota de corrección</strong> ({n.autor}, {fecha(n.registradaEn)}): {n.texto}</p>
      ))}
      {a.recetas.map((r) => (
        <div key={r.id}>
          <strong>Receta</strong> · {r.estado}
          <ul>
            {r.items.map((i) => (
              <li key={i.codigoMedicamento}>{i.descripcion}: {i.dosis}, {i.frecuencia}, {i.duracionDias} días (cantidad {i.cantidad})</li>
            ))}
          </ul>
        </div>
      ))}
      {a.ordenes.map((o) => (
        <div key={o.id}>
          <strong>Exámenes</strong> · {o.estado}
          <ul>
            {o.examenes.map((e) => {
              const r = o.resultados.find((x) => x.codigoExamen === e.codigoExamen);
              return (
                <li key={e.codigoExamen}>
                  {e.descripcion}
                  {r && `: ${[r.valor, e.unidad].filter(Boolean).join(' ')}`}
                  {r && e.valoresReferencia && ` (referencia: ${e.valoresReferencia})`}
                  {r?.observacion && ` – ${r.observacion}`}
                </li>
              );
            })}
          </ul>
        </div>
      ))}
      {children}
    </article>
  );
}

interface PropsFormulario<T> {
  alGuardar: (datos: T) => Promise<void>;
  alCancelar: () => void;
}

function FormularioTexto({ titulo, etiqueta, maximo, alGuardar, alCancelar }: PropsFormulario<string> & {
  titulo: string;
  etiqueta: string;
  maximo: number;
}) {
  const [texto, setTexto] = useState('');
  return (
    <Formulario titulo={titulo} alEnviar={() => alGuardar(texto)} alCancelar={alCancelar}>
      <label>
        {etiqueta}
        <textarea required maxLength={maximo} rows={3} value={texto} onChange={(e) => setTexto(e.target.value)} />
      </label>
    </Formulario>
  );
}

/** Lista de elementos del catálogo elegidos, sin repetir. */
function SeleccionCatalogo({ tipo, etiqueta, elegidos, alCambiar }: {
  tipo: TipoCatalogo;
  etiqueta: string;
  elegidos: ElementoCatalogo[];
  alCambiar: (elegidos: ElementoCatalogo[]) => void;
}) {
  return (
    <>
      <BuscadorCatalogo
        tipo={tipo}
        etiqueta={etiqueta}
        alElegir={(nuevo) => alCambiar([...elegidos.filter((x) => x.codigo !== nuevo.codigo), nuevo])}
      />
      <ul aria-label={`${etiqueta}: elegidos`}>
        {elegidos.map((x) => (
          <li key={x.codigo}>
            {x.codigo} {x.descripcion}{' '}
            <button type="button" aria-label={`Quitar ${x.codigo}`} onClick={() => alCambiar(elegidos.filter((y) => y !== x))}>Quitar</button>
          </li>
        ))}
      </ul>
    </>
  );
}

function FormularioAtencion({ alGuardar, alCancelar }: PropsFormulario<{ evolucion: string; codigosCie10: string[]; tratamiento: string }>) {
  const [evolucion, setEvolucion] = useState('');
  const [tratamiento, setTratamiento] = useState('');
  const [diagnosticos, setDiagnosticos] = useState<ElementoCatalogo[]>([]);
  return (
    <Formulario
      titulo="Nueva atención" boton="Registrar y firmar" alCancelar={alCancelar}
      alEnviar={() => alGuardar({ evolucion, tratamiento, codigosCie10: diagnosticos.map((d) => d.codigo) })}
    >
      <p>Al firmar, la atención no podrá modificarse. Las correcciones se agregan como notas.</p>
      <label>
        Evolución
        <textarea required maxLength={8000} rows={5} value={evolucion} onChange={(e) => setEvolucion(e.target.value)} />
      </label>
      <SeleccionCatalogo tipo="cie10" etiqueta="Diagnóstico CIE-10" elegidos={diagnosticos} alCambiar={setDiagnosticos} />
      <label>
        Tratamiento
        <textarea required maxLength={4000} rows={3} value={tratamiento} onChange={(e) => setTratamiento(e.target.value)} />
      </label>
    </Formulario>
  );
}

function FormularioOrden({ alGuardar, alCancelar }: PropsFormulario<string[]>) {
  const [examenes, setExamenes] = useState<ElementoCatalogo[]>([]);
  return (
    <Formulario titulo="Solicitar exámenes" boton="Enviar orden" alCancelar={alCancelar} alEnviar={() => alGuardar(examenes.map((x) => x.codigo))}>
      <SeleccionCatalogo tipo="examenes" etiqueta="Examen" elegidos={examenes} alCambiar={setExamenes} />
    </Formulario>
  );
}

function FormularioReceta({ alGuardar, alCancelar }: PropsFormulario<Omit<ItemReceta, 'descripcion'>[]>) {
  const [items, setItems] = useState<ItemReceta[]>([]);
  const cambiar = (codigo: string, cambio: Partial<ItemReceta>) =>
    setItems(items.map((i) => (i.codigoMedicamento === codigo ? { ...i, ...cambio } : i)));
  return (
    <Formulario
      titulo="Emitir receta" boton="Emitir" alCancelar={alCancelar}
      alEnviar={() => alGuardar(items.map(({ descripcion: _, ...item }) => item))}
    >
      <BuscadorCatalogo
        tipo="medicamentos"
        etiqueta="Medicamento"
        alElegir={(m) =>
          setItems([
            ...items.filter((i) => i.codigoMedicamento !== m.codigo),
            { codigoMedicamento: m.codigo, descripcion: m.descripcion, dosis: '', frecuencia: '', duracionDias: 1, cantidad: 1 },
          ])
        }
      />
      {items.map((i) => (
        <fieldset key={i.codigoMedicamento}>
          <legend>{i.descripcion}</legend>
          <label>Dosis<input required maxLength={100} value={i.dosis} onChange={(e) => cambiar(i.codigoMedicamento, { dosis: e.target.value })} /></label>
          <label>Frecuencia<input required maxLength={100} value={i.frecuencia} onChange={(e) => cambiar(i.codigoMedicamento, { frecuencia: e.target.value })} /></label>
          <label>Días<input required type="number" min={1} max={365} value={i.duracionDias} onChange={(e) => cambiar(i.codigoMedicamento, { duracionDias: Number(e.target.value) })} /></label>
          <label>Cantidad<input required type="number" min={1} max={1000} value={i.cantidad} onChange={(e) => cambiar(i.codigoMedicamento, { cantidad: Number(e.target.value) })} /></label>
          <button type="button" onClick={() => setItems(items.filter((x) => x !== i))}>Quitar</button>
        </fieldset>
      ))}
    </Formulario>
  );
}
