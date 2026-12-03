using System.Collections.Concurrent;
using Sigh.Hce.Dominio.Contratos;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Infraestructura.Persistencia;

/// <summary>Implementación en memoria para las pruebas (docs §6.5).</summary>
public sealed class RepositorioIndicacionesEnMemoria : IRepositorioIndicaciones
{
    private readonly ConcurrentDictionary<Guid, Receta> _recetas = new();
    private readonly ConcurrentDictionary<Guid, OrdenExamen> _ordenes = new();

    public Task<IReadOnlyList<Receta>> ObtenerRecetasAsync(Guid historiaId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Receta>>([.. _recetas.Values.Where(r => r.HistoriaClinicaId == historiaId)]);

    public Task<IReadOnlyList<OrdenExamen>> ObtenerOrdenesAsync(Guid historiaId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<OrdenExamen>>([.. _ordenes.Values.Where(o => o.HistoriaClinicaId == historiaId)]);

    public Task<IReadOnlyList<Receta>> ObtenerRecetasPendientesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Receta>>([.. _recetas.Values.Where(r => r.Estado == EstadoReceta.Pendiente).OrderBy(r => r.EmitidaEn)]);

    public Task<IReadOnlyList<OrdenExamen>> ObtenerOrdenesPendientesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<OrdenExamen>>([.. _ordenes.Values.Where(o => o.Estado == EstadoOrden.Pendiente).OrderBy(o => o.EmitidaEn)]);

    public Task<Receta?> ObtenerRecetaAsync(Guid recetaId, CancellationToken ct = default) =>
        Task.FromResult(_recetas.GetValueOrDefault(recetaId));

    public Task<OrdenExamen?> ObtenerOrdenAsync(Guid ordenId, CancellationToken ct = default) =>
        Task.FromResult(_ordenes.GetValueOrDefault(ordenId));

    public Task AgregarAsync(Receta receta, CancellationToken ct = default)
    {
        _recetas[receta.Id] = receta;
        return Task.CompletedTask;
    }

    public Task AgregarAsync(OrdenExamen orden, CancellationToken ct = default)
    {
        _ordenes[orden.Id] = orden;
        return Task.CompletedTask;
    }

    public Task ActualizarAsync(Receta receta, CancellationToken ct = default) => Task.CompletedTask;

    public Task ActualizarAsync(OrdenExamen orden, CancellationToken ct = default) => Task.CompletedTask;
}
