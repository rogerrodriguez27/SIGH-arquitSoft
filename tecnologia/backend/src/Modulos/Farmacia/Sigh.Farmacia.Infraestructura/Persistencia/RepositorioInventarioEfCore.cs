using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sigh.Compartido.Errores;
using Sigh.Farmacia.Dominio.Contratos;
using Sigh.Farmacia.Dominio.Entidades;

namespace Sigh.Farmacia.Infraestructura.Persistencia;

/// <summary>Solo lee los lotes con existencias: los agotados no intervienen en ninguna operación.</summary>
internal sealed class RepositorioInventarioEfCore(FarmaciaDbContext contexto) : IRepositorioInventario
{
    public async Task<IReadOnlyList<MedicamentoInventario>> ListarAsync(CancellationToken ct = default) =>
        await contexto.Medicamentos.Include(m => m.Lotes.Where(l => l.Disponible > 0)).OrderBy(m => m.Descripcion).ToListAsync(ct);

    public async Task<IReadOnlyList<MedicamentoInventario>> ObtenerAsync(IReadOnlyCollection<string> codigos, CancellationToken ct = default) =>
        await contexto.Medicamentos.Include(m => m.Lotes.Where(l => l.Disponible > 0)).Where(m => codigos.Contains(m.Codigo)).ToListAsync(ct);

    public Task AgregarMedicamentoAsync(MedicamentoInventario medicamento, CancellationToken ct = default)
    {
        contexto.Medicamentos.Add(medicamento);
        return GuardarAsync(ct);
    }

    public Task AgregarDispensacionAsync(Dispensacion dispensacion, CancellationToken ct = default)
    {
        contexto.Dispensaciones.Add(dispensacion);
        return GuardarAsync(ct);
    }

    public async Task GuardarAsync(CancellationToken ct = default)
    {
        try
        {
            await contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e is DbUpdateConcurrencyException
            || e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictoError("El inventario cambió por otra operación. Vuelva a intentarlo.");
        }
    }
}
