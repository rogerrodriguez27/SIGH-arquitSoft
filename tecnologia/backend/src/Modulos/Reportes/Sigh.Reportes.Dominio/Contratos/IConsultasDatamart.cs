using Sigh.Reportes.Dominio.Entidades;

namespace Sigh.Reportes.Dominio.Contratos;

public enum Periodo
{
    Dia,
    Semana,
    Mes,
}

public sealed record FiltroCasos(DateOnly Desde, DateOnly Hasta, Periodo Periodo, string? Codigo = null, string? Distrito = null);

/// <summary>Casos de un diagnóstico en una zona y un periodo (RF16). Datos agregados, sin pacientes.</summary>
public sealed record CasosAgrupados(DateOnly Periodo, string CodigoCie10, string Diagnostico, string Distrito, int Casos);

public sealed record AlertaDetectada(Guid Id, string CodigoCie10, string Diagnostico, string Distrito, DateOnly SemanaInicio,
    int Casos, decimal Promedio, decimal Umbral, DateTimeOffset DetectadaEn);

/// <summary>Puerto de solo lectura del datamart (patrón Repository de solo lectura, docs/03).</summary>
public interface IConsultasDatamart
{
    Task<IReadOnlyList<CasosAgrupados>> ConsultarCasosAsync(FiltroCasos filtro, int maximo, CancellationToken ct = default);

    Task<IReadOnlyList<AlertaDetectada>> ConsultarAlertasAsync(int maximo, CancellationToken ct = default);

    Task<bool> ExisteAlertaAsync(Guid id, CancellationToken ct = default);

    /// <summary>Momento de la última carga del ETL; null si todavía no hubo ninguna.</summary>
    Task<DateTimeOffset?> UltimaCargaAsync(CancellationToken ct = default);
}

/// <summary>Puerto de las revisiones, que se guardan en sigh_oltp (spec 007, supuestos).</summary>
public interface IRepositorioRevisiones
{
    Task AgregarAsync(RevisionAlerta revision, CancellationToken ct = default);

    Task<IReadOnlyList<RevisionAlerta>> ObtenerAsync(IReadOnlyCollection<Guid> alertaIds, CancellationToken ct = default);
}
