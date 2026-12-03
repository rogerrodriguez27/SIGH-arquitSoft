import { useCallback, useEffect, useState } from 'react';
import { ESTADOS_ALERTA, listarAlertas, revisarAlerta, type Alerta, type EstadoAlerta } from '../api/reportes';
import { mensajeDe } from '../components/BuscadorCatalogo';
import { Formulario } from '../components/Formulario';

/** Alertas epidemiológicas y su revisión (HU12, RF19). Cada revisión queda en el historial. */
export function Alertas() {
  const [lista, setLista] = useState<Alerta[]>([]);
  const [abierta, setAbierta] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const cargar = useCallback(async () => {
    try {
      setLista(await listarAlertas());
      setError(null);
    } catch (e) {
      setError(mensajeDe(e));
    }
  }, []);

  useEffect(() => {
    void cargar();
  }, [cargar]);

  return (
    <main className="contenido">
      <h1>Alertas epidemiológicas</h1>
      {error && <p role="alert" className="error">{error}</p>}
      {lista.length === 0 && !error && <p className="vacio">No hay alertas registradas.</p>}
      {lista.map((a) => (
        <article key={a.id} className="panel" aria-label={`Alerta de ${a.diagnostico} en ${a.distrito}`}>
          <h2>{a.codigoCie10} {a.diagnostico} · {a.distrito}</h2>
          <p>
            <strong>{a.casos} casos en 7 días</strong> (promedio semanal: {a.promedio}; umbral: {a.umbral}) · Semana del {a.semanaInicio}
          </p>
          <p>Estado: <strong>{ESTADOS_ALERTA[a.estado]}</strong></p>
          {a.revisiones.length > 0 && (
            <ul>
              {a.revisiones.map((r) => (
                <li key={r.registradaEn}>
                  {ESTADOS_ALERTA[r.estado]}{r.comentario && `: ${r.comentario}`}{' '}
                  <small>({r.usuario}, {new Date(r.registradaEn).toLocaleString('es-PE', { dateStyle: 'short', timeStyle: 'short' })})</small>
                </li>
              ))}
            </ul>
          )}
          {abierta === a.id ? (
            <FormularioRevision alerta={a} alCancelar={() => setAbierta(null)} alTerminar={async () => { setAbierta(null); await cargar(); }} />
          ) : (
            <button type="button" onClick={() => setAbierta(a.id)}>Registrar revisión</button>
          )}
        </article>
      ))}
    </main>
  );
}

function FormularioRevision({ alerta, alTerminar, alCancelar }: { alerta: Alerta; alTerminar: () => Promise<void>; alCancelar: () => void }) {
  const [estado, setEstado] = useState<EstadoAlerta>('EnRevision');
  const [comentario, setComentario] = useState('');
  return (
    <Formulario
      titulo="Revisión de la alerta" alCancelar={alCancelar}
      alEnviar={async () => {
        await revisarAlerta(alerta.id, estado, comentario);
        await alTerminar();
      }}
    >
      <label>
        Estado
        <select value={estado} onChange={(e) => setEstado(e.target.value as EstadoAlerta)}>
          {Object.entries(ESTADOS_ALERTA).filter(([v]) => v !== 'Pendiente').map(([v, t]) => <option key={v} value={v}>{t}</option>)}
        </select>
      </label>
      <label>
        Comentario
        <textarea required={estado !== 'EnRevision'} maxLength={1000} rows={3} value={comentario} onChange={(e) => setComentario(e.target.value)} />
      </label>
    </Formulario>
  );
}
