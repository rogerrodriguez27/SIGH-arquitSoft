import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { conSesion, renderizarApp, respuestaJson, sesionFicticia } from '../pruebas/utilidades';

const pendiente = { id: 'x1', paciente: 'FICTICIA ANA', numeroHistoria: 'HC-00000001', medico: 'med01', emitidaEn: '2026-12-02T10:00:00Z' };
const receta = {
  ...pendiente, documento: null, dispensada: false,
  items: [{ codigoMedicamento: 'MED-001', descripcion: 'Paracetamol', dosis: '1 tableta', frecuencia: 'Cada 8 horas', duracionDias: 3, cantidad: 9, stock: 4 }],
};
const orden = { ...pendiente, documento: null, atendida: false, examenes: [{ codigoExamen: 'LAB-001', descripcion: 'Hemoglobina', unidad: 'g/dL', valoresReferencia: '12-16' }] };
const medicamento = {
  codigo: 'MED-001', descripcion: 'Paracetamol', stock: 4, stockMinimo: 20, stockBajo: true,
  lotes: [{ id: 'l1', numero: 'L1', vencimiento: '2026-12-20', disponible: 4, vencido: false, porVencer: true }],
};

function simularApi(dispensar = () => new Response(null, { status: 204 })) {
  const envios: { url: string; cuerpo: unknown }[] = [];
  vi.stubGlobal('fetch', vi.fn(async (url: string, opciones: RequestInit) => {
    if (opciones.method !== 'GET') envios.push({ url, cuerpo: opciones.body ? JSON.parse(String(opciones.body)) : undefined });
    if (url.endsWith('/dispensar')) return dispensar();
    if (url.endsWith('/resultados')) return new Response(null, { status: 204 });
    if (url.endsWith('/recetas/x1')) return respuestaJson(200, receta);
    if (url.endsWith('/ordenes/x1')) return respuestaJson(200, orden);
    if (url.endsWith('/inventario')) return respuestaJson(200, [medicamento]);
    if (url.includes('/inventario/')) return respuestaJson(200, medicamento);
    if (url.includes('/catalogos/')) return respuestaJson(200, { elementos: [{ codigo: 'MED-001', descripcion: 'Paracetamol', activo: true }], pagina: 1, tamano: 8, total: 1 });
    return respuestaJson(200, [pendiente]);
  }));
  return envios;
}

const como = (...permisos: string[]) => {
  sessionStorage.clear();
  conSesion(sesionFicticia({ roles: [], permisos }));
};

describe('Farmacia y laboratorio', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('dispensa una receta', async () => {
    como('farmacia.dispensar');
    const envios = simularApi();
    renderizarApp('/recetas');

    await userEvent.click(await screen.findByRole('button', { name: 'Abrir receta' }));
    expect(await screen.findByText('Stock: 4')).toHaveClass('error');
    await userEvent.click(screen.getByRole('button', { name: 'Dispensar' }));

    expect(await screen.findByRole('status')).toHaveTextContent('Se dispensó la receta');
    expect(envios[0].url).toMatch(/recetas\/x1\/dispensar$/);
  });

  it('sin stock muestra el motivo y deja la receta abierta', async () => {
    como('farmacia.dispensar');
    simularApi(() => respuestaJson(422, { title: 'Regla de negocio', detail: 'Stock insuficiente de Paracetamol' }));
    renderizarApp('/recetas');

    await userEvent.click(await screen.findByRole('button', { name: 'Abrir receta' }));
    await userEvent.click(await screen.findByRole('button', { name: 'Dispensar' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Stock insuficiente');
    expect(screen.getByRole('button', { name: 'Dispensar' })).toBeEnabled();
  });

  it('registra los resultados de una orden', async () => {
    como('laboratorio.resultados');
    const envios = simularApi();
    renderizarApp('/laboratorio');

    await userEvent.click(await screen.findByRole('button', { name: 'Abrir orden' }));
    await userEvent.type(await screen.findByLabelText('Resultado (g/dL)'), '13.5');
    await userEvent.click(screen.getByRole('button', { name: 'Registrar resultados' }));

    expect(await screen.findByRole('status')).toHaveTextContent('quedaron en la historia');
    expect(envios[0].cuerpo).toEqual({ resultados: [{ codigoExamen: 'LAB-001', valor: '13.5', observacion: null }] });
  });

  it('señala el stock bajo y el vencimiento, y registra un lote', async () => {
    como('farmacia.inventario');
    const envios = simularApi();
    renderizarApp('/inventario');

    expect(await screen.findByText('Stock bajo')).toBeInTheDocument();
    expect(screen.getByText('Por vencer')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Registrar lote' }));
    const f = within(screen.getByRole('form', { name: 'Registrar lote' }));
    await userEvent.type(f.getByLabelText('Medicamento'), 'para{Enter}');
    await userEvent.click(await f.findByRole('button', { name: /MED-001/ }));
    await userEvent.type(f.getByLabelText('Número de lote'), 'L2');
    await userEvent.type(f.getByLabelText('Vencimiento'), '2027-12-31');
    await userEvent.click(f.getByRole('button', { name: 'Guardar' }));

    expect(await screen.findByRole('status')).toHaveTextContent('Se registró el lote.');
    expect(envios[0].cuerpo).toEqual({ codigoMedicamento: 'MED-001', numero: 'L2', vencimiento: '2027-12-31', cantidad: 1 });
  });
});
