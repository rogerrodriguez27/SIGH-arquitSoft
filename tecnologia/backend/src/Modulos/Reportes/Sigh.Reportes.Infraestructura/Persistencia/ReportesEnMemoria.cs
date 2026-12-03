using System.Collections.Concurrent;
using Sigh.Reportes.Dominio.Contratos;
using Sigh.Reportes.Dominio.Entidades;

namespace Sigh.Reportes.Infraestructura.Persistencia;

/// <summary>Datamart y revisiones en memoria para las pruebas (docs §6.5).</summary>
public sealed class ReportesEnMemoria : IConsultasDatamart, IRepositorioRevisiones
{
    private readonly ConcurrentQueue<RevisionAlerta> _revisiones = new();

    public List<CasosAgrupados> Casos { get; } = [];
    public List<AlertaDetectada> Alertas { get; } = [];

    public Task<IReadOnlyList<CasosAgrupados>> ConsultarCasosAsync(FiltroCasos filtro, int maximo, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<CasosAgrupados>>([.. Casos.Where(c => c.Periodo >= filtro.Desde && c.Periodo <= filtro.Hasta).Take(maximo)]);

    public Task<IReadOnlyList<AlertaDetectada>> ConsultarAlertasAsync(int maximo, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<AlertaDetectada>>([.. Alertas.Take(maximo)]);

    public Task<bool> ExisteAlertaAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Alertas.Any(a => a.Id == id));

    public Task<DateTimeOffset?> UltimaCargaAsync(CancellationToken ct = default) => Task.FromResult<DateTimeOffset?>(null);

    public Task AgregarAsync(RevisionAlerta revision, CancellationToken ct = default)
    {
        _revisiones.Enqueue(revision);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<RevisionAlerta>> ObtenerAsync(IReadOnlyCollection<Guid> alertaIds, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RevisionAlerta>>([.. _revisiones.Where(r => alertaIds.Contains(r.AlertaId))]);
}
