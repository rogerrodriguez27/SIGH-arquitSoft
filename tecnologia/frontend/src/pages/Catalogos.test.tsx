import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { conSesion, renderizarApp, respuestaJson, sesionFicticia } from '../pruebas/utilidades';

const neumonia = { codigo: 'J18.9', descripcion: 'Neumonía', activo: true };

function simularApi() {
  const llamadas: { url: string; metodo: string; cuerpo: unknown }[] = [];
  vi.stubGlobal(
    'fetch',
    vi.fn(async (url: string, opciones: RequestInit) => {
      const metodo = opciones.method ?? 'GET';
      llamadas.push({ url, metodo, cuerpo: opciones.body ? JSON.parse(String(opciones.body)) : undefined });
      if (metodo === 'GET') return respuestaJson(200, { elementos: [neumonia], pagina: 1, tamano: 20, total: 1 });
      return opciones.body ? respuestaJson(201, neumonia) : new Response(null, { status: 204 });
    }),
  );
  return llamadas;
}

describe('Catálogos', () => {
  beforeEach(() => {
    sessionStorage.clear();
    conSesion(sesionFicticia({ roles: ['Administrador'], permisos: ['catalogos.gestionar'] }));
  });
  afterEach(() => vi.unstubAllGlobals());

  it('registra un medicamento con sus datos propios', async () => {
    const llamadas = simularApi();
    renderizarApp('/catalogos');
    await screen.findByText('J18.9');

    await userEvent.selectOptions(screen.getByLabelText('Catálogo'), 'medicamentos');
    await userEvent.click(screen.getByRole('button', { name: 'Nuevo elemento' }));
    const formulario = within(screen.getByRole('form', { name: 'Elemento del catálogo' }));
    await userEvent.type(formulario.getByLabelText('Código'), 'MED-100');
    await userEvent.type(formulario.getByLabelText('Descripción'), 'Paracetamol');
    await userEvent.type(formulario.getByLabelText('Presentación'), 'Tableta');
    await userEvent.type(formulario.getByLabelText('Concentración'), '1 g');
    await userEvent.click(formulario.getByRole('button', { name: 'Guardar' }));

    expect(await screen.findByRole('status')).toHaveTextContent('Se guardó MED-100.');
    const alta = llamadas.find((l) => l.metodo === 'POST');
    expect(alta?.url).toMatch(/\/api\/v1\/catalogos\/medicamentos$/);
    expect(alta?.cuerpo).toEqual({ codigo: 'MED-100', descripcion: 'Paracetamol', presentacion: 'Tableta', concentracion: '1 g' });
  });

  it('desactiva un elemento y no ofrece eliminarlo', async () => {
    const llamadas = simularApi();
    renderizarApp('/catalogos');

    await userEvent.click(await screen.findByRole('button', { name: 'Desactivar' }));

    await waitFor(() => expect(llamadas.some((l) => l.url.endsWith('/cie10/J18.9/desactivar'))).toBe(true));
    expect(screen.queryByRole('button', { name: /eliminar/i })).not.toBeInTheDocument();
  });

  it('sin el permiso no muestra la pantalla', () => {
    sessionStorage.clear();
    conSesion(sesionFicticia());
    simularApi();

    renderizarApp('/catalogos');

    expect(screen.getByRole('alert')).toHaveTextContent('No tiene permiso');
    expect(screen.queryByRole('link', { name: 'Catálogos' })).not.toBeInTheDocument();
  });
});
