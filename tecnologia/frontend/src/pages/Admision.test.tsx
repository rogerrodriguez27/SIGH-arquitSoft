import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { conSesion, renderizarApp, respuestaJson, sesionFicticia } from '../pruebas/utilidades';

const ana = {
  id: 'p1', tipoDocumento: 'Dni', numeroDocumento: '00000001', nombres: 'ANA', apellidoPaterno: 'FICTICIA', apellidoMaterno: 'PRUEBA',
  nombreCompleto: 'FICTICIA PRUEBA ANA', sexo: 'Femenino', fechaNacimiento: null, distrito: 'AYACUCHO', telefono: null,
  identidadVerificada: true, numeroHistoria: 'HC-00000001',
};
const ingreso = {
  id: 'i1', pacienteId: 'p1', paciente: ana.nombreCompleto, numeroHistoria: ana.numeroHistoria, tipo: 'Emergencia',
  prioridad: 'I', registradoEn: '2026-12-02T09:00:00Z',
};

function simularApi(identidad: unknown = { estado: 'NoDisponible', paciente: null, identidad: null }) {
  const llamadas: { url: string; cuerpo: Record<string, unknown> | undefined }[] = [];
  vi.stubGlobal('fetch', vi.fn(async (url: string, opciones: RequestInit) => {
    llamadas.push({ url, cuerpo: opciones.body ? JSON.parse(String(opciones.body)) : undefined });
    if (url.endsWith('/consulta-identidad')) return respuestaJson(200, identidad);
    if (url.endsWith('/pacientes/buscar')) return respuestaJson(200, [ana]);
    if (url.endsWith('/pacientes')) return respuestaJson(201, ana);
    if (url.endsWith('/cola') || url.endsWith('/pendientes-triaje')) return respuestaJson(200, [ingreso]);
    if (url.endsWith('/atender')) return respuestaJson(200, { pacienteId: 'p1' });
    if (url.endsWith('/triaje')) return new Response(null, { status: 204 });
    if (url.endsWith('/historia')) return respuestaJson(404, { title: 'Recurso no encontrado' });
    return respuestaJson(201, ingreso);
  }));
  return llamadas;
}

const como = (permisos: string[]) => {
  sessionStorage.clear();
  conSesion(sesionFicticia({ roles: [], permisos }));
};

describe('Admisión y triaje', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('busca sin poner el documento en la URL y registra el ingreso', async () => {
    como(['pacientes.registrar']);
    const llamadas = simularApi();
    renderizarApp('/pacientes');

    await userEvent.type(screen.getByLabelText('Buscar'), '00000001{Enter}');
    await userEvent.click(await screen.findByRole('button', { name: 'Ingresar a emergencia' }));

    expect(await screen.findByRole('status')).toHaveTextContent('Se registró el ingreso de FICTICIA PRUEBA ANA');
    expect(llamadas.some((l) => l.url.includes('00000001'))).toBe(false);
    expect(llamadas.at(-1)?.cuerpo).toEqual({ tipo: 'Emergencia' });
    expect(screen.queryByRole('link', { name: 'Historia clínica' })).not.toBeInTheDocument();
  });

  it('si el servicio de identidad falla, permite el registro manual', async () => {
    como(['pacientes.registrar']);
    const llamadas = simularApi();
    renderizarApp('/pacientes');

    await userEvent.click(screen.getByRole('button', { name: 'Registrar paciente' }));
    const f = within(screen.getByRole('form', { name: 'Registrar paciente' }));
    await userEvent.type(f.getByLabelText('Número de documento'), '00000001');
    await userEvent.click(f.getByRole('button', { name: 'Validar DNI' }));
    expect(await f.findByRole('status')).toHaveTextContent('Continúe con el registro manual');
    await userEvent.type(f.getByLabelText('Nombres'), 'Ana');
    await userEvent.type(f.getByLabelText('Apellido paterno'), 'Ficticia');
    await userEvent.click(f.getByRole('button', { name: 'Registrar' }));

    expect(await screen.findByText(/con la historia HC-00000001/)).toBeInTheDocument();
    expect(llamadas.at(-1)?.cuerpo).toMatchObject({ registroManual: true, nombres: 'Ana', numeroDocumento: '00000001' });
  });

  it('con la identidad encontrada completa los nombres y no deja editarlos', async () => {
    como(['pacientes.registrar']);
    simularApi({ estado: 'Encontrado', paciente: null, identidad: { nombres: 'ANA', apellidoPaterno: 'FICTICIA', apellidoMaterno: 'PRUEBA' } });
    renderizarApp('/pacientes');

    await userEvent.click(screen.getByRole('button', { name: 'Registrar paciente' }));
    await userEvent.type(screen.getByLabelText('Número de documento'), '00000001');
    await userEvent.click(screen.getByRole('button', { name: 'Validar DNI' }));

    expect(await screen.findByDisplayValue('FICTICIA')).toHaveAttribute('readonly');
  });

  it('registra el triaje con signos, motivo y prioridad', async () => {
    como(['pacientes.registrar', 'triaje.registrar']);
    const llamadas = simularApi();
    renderizarApp('/triaje');

    await userEvent.click(await screen.findByRole('button', { name: 'Registrar triaje' }));
    await userEvent.type(screen.getByLabelText('Temperatura (°C)'), '38.5');
    await userEvent.type(screen.getByLabelText('Motivo de consulta'), 'Fiebre');
    await userEvent.selectOptions(screen.getByLabelText('Prioridad'), 'I');
    await userEvent.click(screen.getByRole('button', { name: 'Guardar' }));

    expect(await screen.findByRole('status')).toHaveTextContent('está en la cola de atención');
    expect(llamadas.find((l) => l.url.endsWith('/i1/triaje'))?.cuerpo).toEqual({ signos: { temperatura: 38.5 }, motivo: 'Fiebre', prioridad: 'I' });
  });

  it('el médico atiende desde la cola y llega a la historia', async () => {
    como(['hce.consultar', 'hce.registrar_atencion']);
    simularApi();
    renderizarApp('/cola');

    expect(await screen.findByText('I – Emergencia')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Atender' }));

    expect(await screen.findByRole('heading', { name: /Historia clínica/ })).toBeInTheDocument();
  });
});
