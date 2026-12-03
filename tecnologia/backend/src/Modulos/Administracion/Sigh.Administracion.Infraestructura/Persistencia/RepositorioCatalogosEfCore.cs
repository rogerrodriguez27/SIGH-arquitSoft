using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sigh.Administracion.Dominio.Catalogos;
using Sigh.Administracion.Dominio.Contratos;
using Sigh.Compartido.Errores;
using Sigh.Compartido.Paginacion;

namespace Sigh.Administracion.Infraestructura.Persistencia;

/// <summary>Catálogos en PostgreSQL (esquema administracion). No hay eliminación (spec 002, FR-004).</summary>
internal sealed class RepositorioCatalogosEfCore(AdministracionDbContext contexto) : IRepositorioCatalogos
{
    public Task<ElementoCatalogo?> ObtenerAsync(TipoCatalogo tipo, string codigo, CancellationToken ct = default) =>
        contexto.ElementosCatalogo.FirstOrDefaultAsync(e => e.Tipo == tipo && e.Codigo == codigo, ct);

    public async Task<Pagina<ElementoCatalogo>> BuscarAsync(TipoCatalogo tipo, string? busqueda,
        bool incluirInactivos, int pagina, int tamano, CancellationToken ct = default)
    {
        var consulta = contexto.ElementosCatalogo.AsNoTracking()
            .Where(e => e.Tipo == tipo && (incluirInactivos || e.Activo));
        foreach (var palabra in (busqueda ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var patron = $"%{palabra.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            consulta = consulta.Where(e => EF.Functions.Like(e.TextoBusqueda, patron, "\\"));
        }

        var total = await consulta.CountAsync(ct);
        var elementos = await consulta.OrderBy(e => e.Codigo).Skip((pagina - 1) * tamano).Take(tamano).ToListAsync(ct);
        return new Pagina<ElementoCatalogo>(elementos, pagina, tamano, total);
    }

    public async Task<IReadOnlySet<(TipoCatalogo Tipo, string Codigo)>> ListarClavesAsync(CancellationToken ct = default) =>
        (await contexto.ElementosCatalogo.AsNoTracking().Select(e => new { e.Tipo, e.Codigo }).ToListAsync(ct))
            .Select(e => (e.Tipo, e.Codigo)).ToHashSet();

    public Task AgregarAsync(IReadOnlyCollection<ElementoCatalogo> elementos, CancellationToken ct = default)
    {
        contexto.ElementosCatalogo.AddRange(elementos);
        return GuardarAsync(ct);
    }

    public Task ActualizarAsync(ElementoCatalogo elemento, CancellationToken ct = default) => GuardarAsync(ct);

    private async Task GuardarAsync(CancellationToken ct)
    {
        try
        {
            await contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictoError("El elemento fue modificado por otra operación. Vuelva a intentarlo.");
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictoError("El código ya existe en el catálogo.");
        }
    }
}
