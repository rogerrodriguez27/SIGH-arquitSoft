using System.Collections.Concurrent;
using Sigh.Farmacia.Dominio.Contratos;
using Sigh.Farmacia.Dominio.Entidades;

namespace Sigh.Farmacia.Infraestructura.Persistencia;

/// <summary>Implementación en memoria para las pruebas (docs §6.5).</summary>
public sealed class RepositorioInventarioEnMemoria : IRepositorioInventario
{
    private readonly ConcurrentDictionary<string, MedicamentoInventario> _medicamentos = new();

    public List<Dispensacion> Dispensaciones { get; } = [];

    public Task<IReadOnlyList<MedicamentoInventario>> ListarAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<MedicamentoInventario>>([.. _medicamentos.Values]);

    public Task<IReadOnlyList<MedicamentoInventario>> ObtenerAsync(IReadOnlyCollection<string> codigos, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<MedicamentoInventario>>([.. codigos.Where(_medicamentos.ContainsKey).Select(c => _medicamentos[c])]);

    public Task AgregarMedicamentoAsync(MedicamentoInventario medicamento, CancellationToken ct = default)
    {
        _medicamentos[medicamento.Codigo] = medicamento;
        return Task.CompletedTask;
    }

    public Task AgregarDispensacionAsync(Dispensacion dispensacion, CancellationToken ct = default)
    {
        Dispensaciones.Add(dispensacion);
        return Task.CompletedTask;
    }

    public Task GuardarAsync(CancellationToken ct = default) => Task.CompletedTask;
}
