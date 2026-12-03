using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Dominio.Contratos;

/// <summary>Puerto de recetas y órdenes de examen.</summary>
public interface IRepositorioIndicaciones
{
    Task<IReadOnlyList<Receta>> ObtenerRecetasAsync(Guid historiaId, CancellationToken ct = default);

    Task<IReadOnlyList<OrdenExamen>> ObtenerOrdenesAsync(Guid historiaId, CancellationToken ct = default);

    Task<IReadOnlyList<Receta>> ObtenerRecetasPendientesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<OrdenExamen>> ObtenerOrdenesPendientesAsync(CancellationToken ct = default);

    Task<Receta?> ObtenerRecetaAsync(Guid recetaId, CancellationToken ct = default);

    Task<OrdenExamen?> ObtenerOrdenAsync(Guid ordenId, CancellationToken ct = default);

    Task AgregarAsync(Receta receta, CancellationToken ct = default);

    Task AgregarAsync(OrdenExamen orden, CancellationToken ct = default);

    /// <summary>Guarda el paso al estado final. Si otra operación se adelantó, lanza ConflictoError.</summary>
    Task ActualizarAsync(Receta receta, CancellationToken ct = default);

    Task ActualizarAsync(OrdenExamen orden, CancellationToken ct = default);
}
