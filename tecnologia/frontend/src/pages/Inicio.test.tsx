import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { BuscadorCatalogo } from '../components/BuscadorCatalogo';
import { conSesion, renderizarApp, respuestaJson, sesionFicticia } from '../pruebas/utilidades';

const ingreso = (n: number) => ({
  id: `i${n}`, pacienteId: `p${n}`, paciente: `Paciente Ficticio ${n}`, numeroHistoria: `HC-0000000${n}`,
  tipo: 'Emergencia', prioridad: 'I', registradoEn: '2026-12-03T10:00:00Z',
});

describe('Inicio', () => {
  beforeEach(() => sessionStorage.clear());

  it('muestra solo los paneles del rol y resume el trabajo pendiente', async () => {
    const fetchSimulado = vi.fn(async (url: string | URL | Request) =>
      String(url).includes('/ingresos/cola') ? respuestaJson(200, [1, 2, 3, 4, 5, 6, 7].map(ingreso)) : respuestaJson(500, { title: 'Error' }));
    vi.stubGlobal('fetch', fetchSimulado);
    conSesion(sesionFicticia());
    renderizarApp('/');

    const cola = within(await screen.findByRole('region', { name: 'Cola de atención' }));
    expect(await cola.findByText('Paciente Ficticio 5')).toBeInTheDocument();
    expect(cola.queryByText('Paciente Ficticio 6')).not.toBeInTheDocument();
    expect(cola.getByText('y 2 más')).toBeInTheDocument();
    expect(cola.getByRole('link', { name: 'Ver la cola' })).toHaveAttribute('href', '/cola');

    const avisos = within(screen.getByRole('region', { name: 'Avisos sin leer' }));
    expect(await avisos.findByText(/No se pudo cargar/)).toBeInTheDocument();       // un fallo no afecta a los demás
    expect(screen.queryByRole('region', { name: 'Usuarios' })).not.toBeInTheDocument();
    expect(fetchSimulado).toHaveBeenCalledTimes(2);                                 // no pide datos sin permiso
  });
});

describe('BuscadorCatalogo', () => {
  it('quita «Sin coincidencias» al cambiar el texto', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => respuestaJson(200, { elementos: [], pagina: 1, tamano: 20, total: 0 })));
    render(<BuscadorCatalogo tipo="cie10" etiqueta="Diagnóstico" alElegir={() => undefined} />);

    await userEvent.type(screen.getByLabelText('Diagnóstico'), 'xyz{Enter}');
    expect(await screen.findByText(/Sin coincidencias/)).toBeInTheDocument();
    await userEvent.type(screen.getByLabelText('Diagnóstico'), '{Backspace}');
    expect(screen.queryByText(/Sin coincidencias/)).not.toBeInTheDocument();
  });
});
