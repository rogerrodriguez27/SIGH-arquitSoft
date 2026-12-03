using System.Text;
using Sigh.Compartido.Errores;
using Sigh.Reportes.Dominio.Contratos;

namespace Sigh.Reportes.Aplicacion;

public sealed record ReporteCasos(DateTimeOffset? ActualizadoEn, int TotalCasos, bool Truncado, IReadOnlyList<CasosAgrupados> Filas);

/// <summary>Casos por diagnóstico, zona y periodo, y su exportación (HU11, RF16). Solo lee el datamart.</summary>
public sealed class ReportesCasoUso(IConsultasDatamart datamart)
{
    private const int MaximoPantalla = 2000;
    private const int MaximoExportacion = 100_000;
    private const int MaximoDias = 366 * 5;

    public async Task<ReporteCasos> ConsultarAsync(FiltroCasos filtro, CancellationToken ct = default)
    {
        var filas = await datamart.ConsultarCasosAsync(Validar(filtro), MaximoPantalla + 1, ct);
        var visibles = filas.Take(MaximoPantalla).ToList();
        return new ReporteCasos(await datamart.UltimaCargaAsync(ct), visibles.Sum(f => f.Casos), filas.Count > MaximoPantalla, visibles);
    }

    /// <summary>CSV separado por punto y coma y con BOM, para que Excel en español lo abra bien.</summary>
    public async Task<byte[]> ExportarAsync(FiltroCasos filtro, CancellationToken ct = default)
    {
        var filas = await datamart.ConsultarCasosAsync(Validar(filtro), MaximoExportacion, ct);
        var csv = new StringBuilder("Periodo;Código CIE-10;Diagnóstico;Distrito;Casos\r\n");
        foreach (var f in filas)
            csv.Append($"{f.Periodo:yyyy-MM-dd};{Celda(f.CodigoCie10)};{Celda(f.Diagnostico)};{Celda(f.Distrito)};{f.Casos}\r\n");
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(csv.ToString())];
    }

    /// <summary>Entre comillas, y sin que la hoja de cálculo lo interprete como fórmula.</summary>
    private static string Celda(string texto)
    {
        var seguro = texto.Length > 0 && "=+-@\t\r".Contains(texto[0]) ? "'" + texto : texto;
        return $"\"{seguro.Replace("\"", "\"\"")}\"";
    }

    private static FiltroCasos Validar(FiltroCasos f)
    {
        if (f.Desde > f.Hasta)
            throw new ReglaNegocioError("La fecha inicial no puede ser posterior a la final.");
        if (f.Hasta.DayNumber - f.Desde.DayNumber > MaximoDias)
            throw new ReglaNegocioError("El periodo no puede superar 5 años.");
        return f;
    }
}
