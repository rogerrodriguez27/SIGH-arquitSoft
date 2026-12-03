using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sigh.Admision.Dominio.Contratos;
using Sigh.Admision.Dominio.Entidades;
using Sigh.Compartido.Errores;

namespace Sigh.Admision.Infraestructura.Persistencia;

internal sealed class RepositorioPacientesEfCore(AdmisionDbContext contexto) : IRepositorioPacientes
{
    public Task<Paciente?> ObtenerAsync(Guid id, CancellationToken ct = default) =>
        contexto.Pacientes.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Paciente>> ObtenerVariosAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) =>
        await contexto.Pacientes.AsNoTracking().Where(p => ids.Contains(p.Id)).ToListAsync(ct);

    public Task<Paciente?> ObtenerPorDocumentoAsync(TipoDocumento tipo, string numero, CancellationToken ct = default) =>
        contexto.Pacientes.AsNoTracking().FirstOrDefaultAsync(p => p.TipoDocumento == tipo && p.NumeroDocumento == numero, ct);

    public async Task<IReadOnlyList<Paciente>> BuscarAsync(IReadOnlyCollection<string> palabras, int maximo, CancellationToken ct = default)
    {
        var consulta = contexto.Pacientes.AsNoTracking();
        foreach (var palabra in palabras)
        {
            var patron = $"%{palabra.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            consulta = consulta.Where(p => EF.Functions.Like(p.TextoBusqueda, patron, "\\"));
        }
        return await consulta.OrderBy(p => p.ApellidoPaterno).ThenBy(p => p.ApellidoMaterno).ThenBy(p => p.Nombres)
            .ThenBy(p => p.Id).Take(maximo).ToListAsync(ct);
    }

    public async Task AgregarAsync(Paciente paciente, CancellationToken ct = default)
    {
        contexto.Pacientes.Add(paciente);
        try
        {
            await contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictoError("Ya existe un paciente con ese documento.");
        }
    }
}
