import { useState, type FormEvent } from 'react';
import { PERIODOS, consultarCasos, exportarCasos, type FiltroCasos, type ReporteCasos } from '../api/reportes';
import { mensajeDe } from '../components/BuscadorCatalogo';

const haceDias = (dias: number) => new Date(Date.now() - dias * 86_400_000).toISOString().slice(0, 10);

/** Casos por diagnóstico, distrito y periodo, con exportación (HU11, RF16). */
export function Reportes() {
  const [filtro, setFiltro] = useState<FiltroCasos>({ desde: haceDias(90), hasta: haceDias(0), periodo: 'Semana', codigo: '', distrito: '' });
  const [reporte, setReporte] = useState<ReporteCasos | null>(null);
  const [error, setError] = useState<string | null>(null);
  const cambiar = (cambio: Partial<FiltroCasos>) => setFiltro({ ...filtro, ...cambio });

  const intentar = async (operacion: () => Promise<void>) => {
    try {
      await operacion();
      setError(null);
    } catch (e) {
      setError(mensajeDe(e));
    }
  };

  const consultar = (evento: FormEvent) => {
    evento.preventDefault();
    void intentar(async () => setReporte(await consultarCasos(filtro)));
  };

  return (
    <main className="contenido">
      <h1>Reportes epidemiológicos</h1>
      <form onSubmit={consultar} className="filtros" aria-label="Filtros del reporte">
        <label>Desde<input type="date" required value={filtro.desde} onChange={(e) => cambiar({ desde: e.target.value })} /></label>
        <label>Hasta<input type="date" required value={filtro.hasta} onChange={(e) => cambiar({ hasta: e.target.value })} /></label>
        <label>
          Agrupar por
          <select value={filtro.periodo} onChange={(e) => cambiar({ periodo: e.target.value as FiltroCasos['periodo'] })}>
            {Object.entries(PERIODOS).map(([v, t]) => <option key={v} value={v}>{t}</option>)}
          </select>
        </label>
        <label>Código CIE-10<input maxLength={20} placeholder="Todos" value={filtro.codigo} onChange={(e) => cambiar({ codigo: e.target.value })} /></label>
        <label>Distrito<input maxLength={60} placeholder="Todos" value={filtro.distrito} onChange={(e) => cambiar({ distrito: e.target.value })} /></label>
        <button type="submit">Consultar</button>
        <button type="button" onClick={() => intentar(() => exportarCasos(filtro))}>Exportar CSV</button>
      </form>
      {error && <p role="alert" className="error">{error}</p>}
      {!reporte && !error && <p className="vacio">Elija los filtros y pulse Consultar para ver los casos.</p>}
      {reporte?.filas.length === 0 && <p className="vacio">No hay casos con esos filtros.</p>}
      {reporte && (
        <>
          <p role="status">
            <strong>{reporte.totalCasos}</strong> casos
            {reporte.truncado && ' (se muestran las primeras 2000 filas; exporte para ver todo)'}
            {reporte.actualizadoEn && ` · Datos actualizados el ${new Date(reporte.actualizadoEn).toLocaleString('es-PE', { dateStyle: 'short', timeStyle: 'short' })}`}
          </p>
          <table>
            <thead><tr><th>{PERIODOS[filtro.periodo]}</th><th>Diagnóstico</th><th>Distrito</th><th>Casos</th></tr></thead>
            <tbody>
              {reporte.filas.map((f) => (
                <tr key={`${f.periodo}-${f.codigoCie10}-${f.distrito}`}>
                  <td>{f.periodo}</td>
                  <td>{f.codigoCie10} {f.diagnostico}</td>
                  <td>{f.distrito}</td>
                  <td>{f.casos}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </>
      )}
    </main>
  );
}
