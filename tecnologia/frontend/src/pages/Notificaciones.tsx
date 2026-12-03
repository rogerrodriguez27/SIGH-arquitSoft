import { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router';
import { ErrorApi } from '../api/cliente';
import {
  activarPush,
  desactivarPush,
  estadoPush,
  listarNotificaciones,
  marcarLeida,
  type EstadoPush,
  type Notificacion,
} from '../api/notificaciones';

const TEXTO_ESTADO: Record<EstadoPush, string> = {
  'no-soportado': 'Este navegador no admite notificaciones push. En iPhone, instale el SIGH como aplicación.',
  'no-configurado': 'El envío push no está configurado en el servidor. Los avisos llegan a esta bandeja.',
  activo: 'Las notificaciones push están activas en este navegador.',
  inactivo: 'Las notificaciones push están desactivadas en este navegador.',
};

const mensaje = (e: unknown) =>
  e instanceof ErrorApi ? (e.detalle ?? e.titulo) : e instanceof Error ? e.message : 'No se pudo completar la operación.';

/** Bandeja interna y activación del push en este navegador (HU17, HU18, RF26, RF27). */
export function Notificaciones() {
  const navegar = useNavigate();
  const [lista, setLista] = useState<Notificacion[]>([]);
  const [estado, setEstado] = useState<EstadoPush | null>(null);
  const [ocupado, setOcupado] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const cargar = useCallback(async () => {
    try {
      setLista(await listarNotificaciones());
      setEstado(await estadoPush());
      setError(null);
    } catch (e) {
      setError(mensaje(e));
    }
  }, []);

  useEffect(() => {
    void cargar();
  }, [cargar]);

  const cambiar = async (operacion: () => Promise<void>) => {
    setOcupado(true);
    try {
      await operacion();
      await cargar();
    } catch (e) {
      setError(mensaje(e));
    }
    setOcupado(false);
  };

  const abrir = async (n: Notificacion) => {
    if (!n.leida) await marcarLeida(n.id).catch(() => undefined);   // aunque falle, se abre el enlace
    navegar(n.enlace);
  };

  return (
    <main className="contenido">
      <h1>Notificaciones</h1>
      {error && <p role="alert" className="error">{error}</p>}
      {estado && <p role="status">{TEXTO_ESTADO[estado]}</p>}
      <div className="acciones">
        {estado === 'inactivo' && <button type="button" disabled={ocupado} onClick={() => cambiar(activarPush)}>Activar en este navegador</button>}
        {estado === 'activo' && <button type="button" disabled={ocupado} onClick={() => cambiar(desactivarPush)}>Desactivar en este navegador</button>}
        <button type="button" onClick={cargar}>Actualizar</button>
      </div>
      <ul className="bandeja">
        {lista.map((n) => (
          <li key={n.id} className={n.leida ? undefined : 'sin-leer'}>
            <button type="button" onClick={() => abrir(n)}>{n.texto}</button>{' '}
            <small>{new Date(n.creadaEn).toLocaleString('es-PE', { dateStyle: 'short', timeStyle: 'short' })}{!n.leida && ' · Sin leer'}</small>
          </li>
        ))}
      </ul>
      {lista.length === 0 && <p className="vacio">No tiene avisos en los últimos 30 días.</p>}
    </main>
  );
}
