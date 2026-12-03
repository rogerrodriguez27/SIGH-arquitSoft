using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sigh.Admision.Dominio.Contratos;
using Sigh.Admision.Dominio.Entidades;
using Sigh.Compartido.Errores;

namespace Sigh.Admision.Infraestructura.Persistencia;

internal sealed class RepositorioIngresosEfCore(AdmisionDbContext contexto) : IRepositorioIngresos
{
    private const int MaximoLista = 200;

    public Task<Ingreso?> ObtenerAsync(Guid id, CancellationToken ct = default) =>
        contexto.Ingresos.Include(i => i.Triaje).FirstOrDefaultAsync(i => i.Id == id, ct);

    public async Task<IReadOnlyList<Ingreso>> ObtenerPorEstadoAsync(EstadoIngreso estado, CancellationToken ct = default) =>
        await contexto.Ingresos.AsNoTracking().Where(i => i.Estado == estado)
            .OrderBy(i => i.Prioridad).ThenBy(i => i.RegistradoEn).Take(MaximoLista).ToListAsync(ct);

    public async Task<IReadOnlyList<Ingreso>> ObtenerConTriajeAsync(Guid pacienteId, int maximo, CancellationToken ct = default) =>
        await contexto.Ingresos.AsNoTracking().Include(i => i.Triaje).Where(i => i.PacienteId == pacienteId && i.Triaje != null)
            .OrderByDescending(i => i.RegistradoEn).Take(maximo).ToListAsync(ct);

    public async Task AgregarAsync(Ingreso ingreso, CancellationToken ct = default)
    {
        contexto.Ingresos.Add(ingreso);
        try
        {
            await contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictoError("El paciente ya tiene un ingreso abierto.");
        }
    }

    public async Task ActualizarAsync(Ingreso ingreso, CancellationToken ct = default)
    {
        try
        {
            await contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e is DbUpdateConcurrencyException
            || e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictoError("El ingreso fue modificado por otra operación. Actualice la lista.");
        }
    }
}
