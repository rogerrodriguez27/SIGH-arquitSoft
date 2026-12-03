using Microsoft.EntityFrameworkCore;
using Sigh.Compartido.Errores;
using Sigh.Hce.Dominio.Contratos;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Infraestructura.Persistencia;

/// <summary>Recetas y órdenes en PostgreSQL (esquema hce). No hay eliminación (RN-04).</summary>
internal sealed class RepositorioIndicacionesEfCore(HceDbContext contexto) : IRepositorioIndicaciones
{
    /// <summary>Las más antiguas primero: es el orden de atención.</summary>
    private const int MaximoPendientes = 200;

    public async Task<IReadOnlyList<Receta>> ObtenerRecetasAsync(Guid historiaId, CancellationToken ct = default) =>
        await contexto.Recetas.AsNoTracking().Where(r => r.HistoriaClinicaId == historiaId).ToListAsync(ct);

    public async Task<IReadOnlyList<OrdenExamen>> ObtenerOrdenesAsync(Guid historiaId, CancellationToken ct = default) =>
        await contexto.Ordenes.AsNoTracking().AsSplitQuery().Where(o => o.HistoriaClinicaId == historiaId).ToListAsync(ct);

    public async Task<IReadOnlyList<Receta>> ObtenerRecetasPendientesAsync(CancellationToken ct = default) =>
        await contexto.Recetas.AsNoTracking().Where(r => r.Estado == EstadoReceta.Pendiente)
            .OrderBy(r => r.EmitidaEn).Take(MaximoPendientes).ToListAsync(ct);

    public async Task<IReadOnlyList<OrdenExamen>> ObtenerOrdenesPendientesAsync(CancellationToken ct = default) =>
        await contexto.Ordenes.AsNoTracking().AsSplitQuery().Where(o => o.Estado == EstadoOrden.Pendiente)
            .OrderBy(o => o.EmitidaEn).ThenBy(o => o.Id).Take(MaximoPendientes).ToListAsync(ct);

    public Task<Receta?> ObtenerRecetaAsync(Guid recetaId, CancellationToken ct = default) =>
        contexto.Recetas.FirstOrDefaultAsync(r => r.Id == recetaId, ct);

    public Task<OrdenExamen?> ObtenerOrdenAsync(Guid ordenId, CancellationToken ct = default) =>
        contexto.Ordenes.AsSplitQuery().FirstOrDefaultAsync(o => o.Id == ordenId, ct);

    public Task AgregarAsync(Receta receta, CancellationToken ct = default)
    {
        contexto.Recetas.Add(receta);
        return contexto.SaveChangesAsync(ct);
    }

    public Task AgregarAsync(OrdenExamen orden, CancellationToken ct = default)
    {
        contexto.Ordenes.Add(orden);
        return contexto.SaveChangesAsync(ct);
    }

    public Task ActualizarAsync(Receta receta, CancellationToken ct = default) => GuardarCambioAsync("La receta", ct);

    public Task ActualizarAsync(OrdenExamen orden, CancellationToken ct = default) => GuardarCambioAsync("La orden", ct);

    private async Task GuardarCambioAsync(string que, CancellationToken ct)
    {
        try
        {
            await contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictoError($"{que} ya fue atendida en otra operación.");
        }
    }
}
