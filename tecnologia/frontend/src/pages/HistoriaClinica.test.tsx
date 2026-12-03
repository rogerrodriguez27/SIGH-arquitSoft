import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { conSesion, renderizarApp, respuestaJson, sesionFicticia } from '../pruebas/utilidades';

const RUTA = '/pacientes/11111111-1111-1111-1111-111111111111/historia';
const sesion = sesionFicticia({ roles: ['Medico'], permisos: ['hce.consultar', 'hce.registrar_atencion', 'hce.recetas_examenes'] });

const atencion = {
  id: 'a1', medicoId: sesion.usuario.id, medico: 'med01', fechaFirma: '2026-12-02T10:00:00Z', evolucion: 'Tos y fiebre',
  tratamiento: 'Reposo', diagnosticos: [{ codigoCie10: 'J18.9', descripcion: 'Neumonía' }],
  notas: [{ id: 'n1', texto: 'Inició hace 3 días', autor: 'med01', registradaEn: '2026-12-02T11:00:00Z' }], recetas: [],
  ordenes: [{
    id: 'o1', estado: 'Atendida', emitidaEn: '2026-12-02T10:05:00Z',
    examenes: [{ codigoExamen: 'LAB-001', descripcion: 'Hemoglobina', unidad: 'g/dL', valoresReferencia: '12-16' }],
    resultados: [{ codigoExamen: 'LAB-001', valor: '13.5', observacion: null }],
  }],
};
const historia = { id: 'h1', pacienteId: 'p1', numero: 'HC-00000007', abiertaEn: '2026-12-01T10:00:00Z', antecedentes: [], atenciones: [atencion] };

function simularApi() {
  const envios: { url: string; cuerpo: unknown }[] = [];
  vi.stubGlobal('fetch', vi.fn(async (url: string, opciones: RequestInit) => {
    if (opciones.method === 'POST') {
      envios.push({ url, cuerpo: JSON.parse(String(opciones.body)) });
      return respuestaJson(201, { id: 'nuevo' });
    }
    if (url.includes('/catalogos/cie10')) {
      return respuestaJson(200, { elementos: [{ codigo: 'J18.9', descripcion: 'Neumonía', activo: true }], pagina: 1, tamano: 8, total: 1 });
    }
    if (url.includes('/catalogos/medicamentos')) {
      return respuestaJson(200, { elementos: [{ codigo: 'MED-001', descripcion: 'Paracetamol', activo: true }], pagina: 1, tamano: 8, total: 1 });
    }
    if (url.endsWith('/triajes')) {
      return respuestaJson(200, [{ ingresoId: 'i1', tipo: 'Emergencia', prioridad: 'II', motivo: 'Fiebre alta', signos: { temperatura: 39 }, enfermero: 'enf01', registradoEn: '2026-12-02T09:00:00Z' }]);
    }
    if (url.endsWith('/historia')) return respuestaJson(200, historia);
    return respuestaJson(200, { nombreCompleto: 'FICTICIA PRUEBA ANA', sexo: 'Femenino', fechaNacimiento: null });
  }));
  return envios;
}

describe('Historia clínica', () => {
  beforeEach(() => {
    sessionStorage.clear();
    conSesion(sesion);
  });
  afterEach(() => vi.unstubAllGlobals());

  it('muestra la historia completa sin opciones para editar o eliminar', async () => {
    simularApi();
    renderizarApp(RUTA);

    expect(await screen.findByRole('heading', { name: 'Historia clínica HC-00000007' })).toBeInTheDocument();
    expect(await screen.findByText('FICTICIA PRUEBA ANA')).toBeInTheDocument();
    expect(await screen.findByText(/Fiebre alta/)).toBeInTheDocument();
    expect(screen.getByText(/J18.9 Neumonía/)).toBeInTheDocument();
    expect(screen.getByText(/Inició hace 3 días/)).toBeInTheDocument();
    expect(screen.getByText(/13.5 g\/dL \(referencia: 12-16\)/)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /eliminar|editar/i })).not.toBeInTheDocument();
  });

  it('registra y firma una atención con un diagnóstico del catálogo', async () => {
    const envios = simularApi();
    renderizarApp(RUTA);

    await userEvent.click(await screen.findByRole('button', { name: 'Nueva atención' }));
    const formulario = within(screen.getByRole('form', { name: 'Nueva atención' }));
    await userEvent.type(formulario.getByLabelText('Evolución'), 'Control');
    await userEvent.type(formulario.getByLabelText('Diagnóstico CIE-10'), 'neumonia{Enter}');
    await userEvent.click(await formulario.findByRole('button', { name: /J18.9/ }));
    await userEvent.type(formulario.getByLabelText('Tratamiento'), 'Alta');
    await userEvent.click(formulario.getByRole('button', { name: 'Registrar y firmar' }));

    expect(await screen.findByRole('status')).toHaveTextContent('La atención quedó firmada.');
    expect(envios).toHaveLength(1);
    expect(envios[0].cuerpo).toEqual({ evolucion: 'Control', tratamiento: 'Alta', codigosCie10: ['J18.9'] });
  });

  it('emite una receta desde su atención', async () => {
    const envios = simularApi();
    renderizarApp(RUTA);

    await userEvent.click(await screen.findByRole('button', { name: 'Emitir receta' }));
    const formulario = within(screen.getByRole('form', { name: 'Emitir receta' }));
    await userEvent.type(formulario.getByLabelText('Medicamento'), 'para{Enter}');
    await userEvent.click(await formulario.findByRole('button', { name: /MED-001/ }));
    await userEvent.type(formulario.getByLabelText('Dosis'), '1 tableta');
    await userEvent.type(formulario.getByLabelText('Frecuencia'), 'Cada 8 horas');
    await userEvent.click(formulario.getByRole('button', { name: 'Emitir' }));

    expect(await screen.findByRole('status')).toHaveTextContent('Se emitió la receta.');
    expect(envios[0].url).toMatch(/\/atenciones\/a1\/recetas$/);
    expect(envios[0].cuerpo).toEqual({
      items: [{ codigoMedicamento: 'MED-001', dosis: '1 tableta', frecuencia: 'Cada 8 horas', duracionDias: 1, cantidad: 1 }],
    });
  });

  it('sin el permiso no consulta la historia', () => {
    sessionStorage.clear();
    conSesion(sesionFicticia({ roles: ['Farmaceutico'], permisos: ['farmacia.dispensar'] }));
    simularApi();
    renderizarApp(RUTA);

    expect(screen.getByRole('alert')).toHaveTextContent('No tiene permiso');
    expect(fetch).not.toHaveBeenCalled();
  });
});
