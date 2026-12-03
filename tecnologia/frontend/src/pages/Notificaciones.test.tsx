import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { conSesion, renderizarApp, respuestaJson, sesionFicticia } from '../pruebas/utilidades';

const aviso = { id: 'n1', texto: 'Hay una nueva receta por dispensar', enlace: '/', creadaEn: '2026-12-02T10:00:00Z', leida: false };

function simularApi(clavePublica: string | null = 'QUJD') {
  const llamadas: { url: string; cuerpo: unknown }[] = [];
  vi.stubGlobal('fetch', vi.fn(async (url: string, opciones: RequestInit) => {
    if (opciones.method === 'POST') {
      llamadas.push({ url, cuerpo: opciones.body ? JSON.parse(String(opciones.body)) : undefined });
      return new Response(null, { status: 204 });
    }
    return respuestaJson(200, url.endsWith('/clave-publica') ? { clavePublica } : [aviso]);
  }));
  return llamadas;
}

/** Navegador con soporte push simulado. */
function simularNavegador(permiso: NotificationPermission) {
  let suscripcion: unknown = null;
  const registro = {
    pushManager: {
      getSubscription: async () => suscripcion,
      subscribe: async () => (suscripcion = {
        endpoint: 'https://fcm.googleapis.com/x',
        toJSON: () => ({ endpoint: 'https://fcm.googleapis.com/x', keys: { p256dh: 'p', auth: 'a' } }),
        unsubscribe: async () => { suscripcion = null; },
      }),
    },
  };
  vi.stubGlobal('PushManager', class {});
  vi.stubGlobal('Notification', { requestPermission: async () => permiso });
  Object.defineProperty(navigator, 'serviceWorker', {
    configurable: true,
    value: { getRegistration: async () => registro, register: async () => registro, ready: Promise.resolve(registro) },
  });
}

describe('Notificaciones', () => {
  beforeEach(() => {
    sessionStorage.clear();
    conSesion(sesionFicticia({ permisos: ['notificaciones.recibir'] }));
  });
  afterEach(() => {
    vi.unstubAllGlobals();
    Reflect.deleteProperty(navigator, 'serviceWorker');
  });

  it('muestra la bandeja aunque el navegador no admita push, y marca como leído al abrir', async () => {
    const llamadas = simularApi();
    renderizarApp('/notificaciones');

    await userEvent.click(await screen.findByRole('button', { name: aviso.texto }));

    await waitFor(() => expect(llamadas[0]?.url).toMatch(/n1\/leer$/));
    expect(await screen.findByRole('heading', { name: /Bienvenido/ })).toBeInTheDocument();
  });

  it('activa y desactiva el push en este navegador', async () => {
    simularNavegador('granted');
    const llamadas = simularApi();
    renderizarApp('/notificaciones');

    await userEvent.click(await screen.findByRole('button', { name: 'Activar en este navegador' }));
    await userEvent.click(await screen.findByRole('button', { name: 'Desactivar en este navegador' }));

    expect(await screen.findByRole('button', { name: 'Activar en este navegador' })).toBeInTheDocument();
    expect(llamadas.map((l) => l.cuerpo)).toEqual([
      { endpoint: 'https://fcm.googleapis.com/x', keys: { p256dh: 'p', auth: 'a' } },
      { endpoint: 'https://fcm.googleapis.com/x' },
    ]);
  });

  it('sin permiso del usuario no se suscribe', async () => {
    simularNavegador('denied');
    const llamadas = simularApi();
    renderizarApp('/notificaciones');

    await userEvent.click(await screen.findByRole('button', { name: 'Activar en este navegador' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('no dio permiso');
    expect(llamadas).toHaveLength(0);
  });

  it('sin claves VAPID no ofrece activar', async () => {
    simularNavegador('granted');
    simularApi(null);
    renderizarApp('/notificaciones');

    expect(await screen.findByRole('status')).toHaveTextContent('no está configurado');
    expect(screen.queryByRole('button', { name: /Activar/ })).not.toBeInTheDocument();
  });
});
