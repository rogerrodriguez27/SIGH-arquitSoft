import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { conSesion, renderizarApp, respuestaJson, sesionFicticia } from '../pruebas/utilidades';

const reporte = {
  actualizadoEn: '2026-12-02T10:00:00Z', totalCasos: 9, truncado: false,
  filas: [{ periodo: '2026-11-30', codigoCie10: 'A90', diagnostico: 'Dengue', distrito: 'AYACUCHO', casos: 9 }],
};
const alerta = {
  id: 'a1', codigoCie10: 'A90', diagnostico: 'Dengue', distrito: 'AYACUCHO', semanaInicio: '2026-11-30', casos: 9, promedio: 1, umbral: 4,
  detectadaEn: '2026-12-02T10:00:00Z', estado: 'Pendiente', revisiones: [],
};

describe('Reportes y alertas', () => {
  beforeEach(() => {
    sessionStorage.clear();
    conSesion(sesionFicticia({ roles: ['Epidemiologo'], permisos: ['epidemiologia.reportes', 'bi.dashboards'] }));
  });
  afterEach(() => vi.unstubAllGlobals());

  it('consulta los casos con sus filtros y los exporta con la sesión', async () => {
    const api = vi.fn(async (url: string, _opciones: RequestInit) => (url.includes('/exportar') ? new Response('csv') : respuestaJson(200, reporte)));
    vi.stubGlobal('fetch', api);
    URL.createObjectURL = vi.fn(() => 'blob:x');
    URL.revokeObjectURL = vi.fn();
    const clic = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);
    renderizarApp('/reportes');

    await userEvent.type(screen.getByLabelText('Código CIE-10'), 'A90');
    await userEvent.click(screen.getByRole('button', { name: 'Consultar' }));
    expect(await screen.findByText('A90 Dengue')).toBeInTheDocument();
    expect(api.mock.calls[0][0]).toMatch(/periodo=Semana&codigo=A90$/);

    await userEvent.click(screen.getByRole('button', { name: 'Exportar CSV' }));
    await vi.waitFor(() => expect(clic).toHaveBeenCalled());
    expect((api.mock.calls[1][1].headers as Record<string, string>).Authorization).toBe('Bearer token-de-prueba');
    clic.mockRestore();
  });

  it('muestra el motivo si el datamart no está disponible', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => respuestaJson(409, { title: 'Conflicto', detail: 'El datamart analítico no está disponible en este momento.' })));
    renderizarApp('/alertas');

    expect(await screen.findByRole('alert')).toHaveTextContent('no está disponible');
  });

  it('registra la revisión de una alerta', async () => {
    const envios: unknown[] = [];
    vi.stubGlobal('fetch', vi.fn(async (_url: string, o: RequestInit) => {
      if (o.method !== 'POST') return respuestaJson(200, [alerta]);
      envios.push(JSON.parse(String(o.body)));
      return new Response(null, { status: 204 });
    }));
    renderizarApp('/alertas');

    await userEvent.click(await screen.findByRole('button', { name: 'Registrar revisión' }));
    await userEvent.selectOptions(screen.getByLabelText('Estado'), 'Confirmada');
    await userEvent.type(screen.getByLabelText('Comentario'), 'Brote confirmado');
    await userEvent.click(screen.getByRole('button', { name: 'Guardar' }));

    expect(await screen.findByRole('button', { name: 'Registrar revisión' })).toBeInTheDocument();
    expect(envios).toEqual([{ estado: 'Confirmada', comentario: 'Brote confirmado' }]);
  });

  it('el menú enlaza los dashboards de Metabase con su permiso', () => {
    vi.stubGlobal('fetch', vi.fn());
    renderizarApp('/');

    expect(screen.getByRole('link', { name: 'Dashboards' })).toHaveAttribute('href', expect.stringContaining('http'));
  });
});
