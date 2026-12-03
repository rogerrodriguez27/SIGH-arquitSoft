using System.Collections.Concurrent;
using Sigh.Hce.Dominio.Contratos;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Infraestructura.Persistencia;

/// <summary>Implementación en memoria para las pruebas (docs §6.5).</summary>
public sealed class RepositorioHistoriasEnMemoria : IRepositorioHistorias
{
    private readonly ConcurrentDictionary<Guid, HistoriaClinica> _historias = new();
    private long _correlativo;

    public Task<long> SiguienteCorrelativoAsync(CancellationToken ct = default) => Task.FromResult(Interlocked.Increment(ref _correlativo));

    public Task<HistoriaClinica?> ObtenerPorPacienteAsync(Guid pacienteId, CancellationToken ct = default) =>
        Task.FromResult(_historias.Values.FirstOrDefault(h => h.PacienteId == pacienteId));

    public Task<HistoriaClinica?> ObtenerCompletaAsync(Guid pacienteId, CancellationToken ct = default) =>
        ObtenerPorPacienteAsync(pacienteId, ct);

    public Task<IReadOnlyList<HistoriaClinica>> ObtenerVariasAsync(IReadOnlyCollection<Guid> historiaIds, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<HistoriaClinica>>([.. historiaIds.Where(_historias.ContainsKey).Select(id => _historias[id])]);

    public Task<Atencion?> ObtenerAtencionAsync(Guid atencionId, CancellationToken ct = default) =>
        Task.FromResult(_historias.Values.SelectMany(h => h.Atenciones).FirstOrDefault(a => a.Id == atencionId));

    public Task AgregarHistoriaAsync(HistoriaClinica historia, CancellationToken ct = default)
    {
        _historias[historia.Id] = historia;
        return Task.CompletedTask;
    }

    // Las entidades ya están en la historia, que se guarda por referencia.
    public Task GuardarAtencionAsync(Atencion atencion, CancellationToken ct = default) => Task.CompletedTask;

    public Task GuardarAntecedenteAsync(Antecedente antecedente, CancellationToken ct = default) => Task.CompletedTask;

    public Task GuardarNotaAsync(NotaCorreccion nota, CancellationToken ct = default) => Task.CompletedTask;
}
