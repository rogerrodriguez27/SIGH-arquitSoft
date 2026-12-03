// Bandeja y suscripción push (spec 006, HU17, HU18).
import { solicitar } from './cliente';

export interface Notificacion {
  id: string;
  texto: string;
  enlace: string;
  creadaEn: string;
  leida: boolean;
}

const RUTA = '/api/v1/notificaciones';

export const listarNotificaciones = () => solicitar<Notificacion[]>(RUTA);
export const marcarLeida = (id: string) => solicitar<void>(`${RUTA}/${id}/leer`, { metodo: 'POST' });

const soportado = () => 'serviceWorker' in navigator && 'PushManager' in window && 'Notification' in window;

function aBytes(base64url: string): Uint8Array<ArrayBuffer> {
  const base64 = base64url.replace(/-/g, '+').replace(/_/g, '/').padEnd(Math.ceil(base64url.length / 4) * 4, '=');
  return Uint8Array.from(atob(base64), (c) => c.charCodeAt(0));
}

export type EstadoPush = 'no-soportado' | 'no-configurado' | 'activo' | 'inactivo';

async function suscripcionActual(): Promise<PushSubscription | null> {
  const registro = await navigator.serviceWorker.getRegistration('/sw.js');
  return (await registro?.pushManager.getSubscription()) ?? null;
}

export async function estadoPush(): Promise<EstadoPush> {
  if (!soportado()) return 'no-soportado';
  const { clavePublica } = await solicitar<{ clavePublica: string | null }>(`${RUTA}/clave-publica`);
  if (!clavePublica) return 'no-configurado';
  return (await suscripcionActual()) ? 'activo' : 'inactivo';
}

/** Pide permiso al usuario, suscribe este navegador y lo registra en la API (RC20, RF26). */
export async function activarPush(): Promise<void> {
  const { clavePublica } = await solicitar<{ clavePublica: string | null }>(`${RUTA}/clave-publica`);
  if (!clavePublica) throw new Error('El envío push no está configurado.');
  if ((await Notification.requestPermission()) !== 'granted') {
    throw new Error('El navegador no dio permiso para mostrar notificaciones.');
  }
  await navigator.serviceWorker.register('/sw.js');
  const registro = await navigator.serviceWorker.ready;
  const suscripcion = await registro.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: aBytes(clavePublica) });
  const { endpoint, keys } = suscripcion.toJSON();
  await solicitar<void>(`${RUTA}/suscripciones`, { metodo: 'POST', cuerpo: { endpoint, keys } });
}

export async function desactivarPush(): Promise<void> {
  const suscripcion = await suscripcionActual();
  if (!suscripcion) return;
  await solicitar<void>(`${RUTA}/suscripciones/baja`, { metodo: 'POST', cuerpo: { endpoint: suscripcion.endpoint } });
  await suscripcion.unsubscribe();
}
