using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sigh.Compartido.Errores;
using Sigh.Hce.Dominio.Contratos;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Infraestructura.Persistencia;

/// <summary>Historias en PostgreSQL (esquema hce). No hay eliminación (RN-04).</summary>
internal sealed class RepositorioHistoriasEfCore(HceDbContext contexto) : IRepositorioHistorias
{
    public Task<long> SiguienteCorrelativoAsync(CancellationToken ct = default) =>
        contexto.Database.SqlQueryRaw<long>(
            $"SELECT nextval('{HceDbContext.Esquema}.{HceDbContext.SecuenciaHistorias}') AS \"Value\"").SingleAsync(ct);

    public Task<HistoriaClinica?> ObtenerPorPacienteAsync(Guid pacienteId, CancellationToken ct = default) =>
        contexto.Historias.FirstOrDefaultAsync(h => h.PacienteId == pacienteId, ct);

    public Task<HistoriaClinica?> ObtenerCompletaAsync(Guid pacienteId, CancellationToken ct = default) =>
        contexto.Historias.AsNoTracking().AsSplitQuery()
            .Include(h => h.Antecedentes)
            .Include(h => h.Atenciones).ThenInclude(a => a.Notas)
            .FirstOrDefaultAsync(h => h.PacienteId == pacienteId, ct);

    public async Task<IReadOnlyList<HistoriaClinica>> ObtenerVariasAsync(IReadOnlyCollection<Guid> historiaIds,
        CancellationToken ct = default) =>
        await contexto.Historias.AsNoTracking().Where(h => historiaIds.Contains(h.Id)).ToListAsync(ct);

    public Task<Atencion?> ObtenerAtencionAsync(Guid atencionId, CancellationToken ct = default) =>
        contexto.Atenciones.FirstOrDefaultAsync(a => a.Id == atencionId, ct);

    public async Task AgregarHistoriaAsync(HistoriaClinica historia, CancellationToken ct = default)
    {
        contexto.Historias.Add(historia);
        try
        {
            await contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictoError("La historia clínica del paciente se está abriendo en otra operación. Vuelva a intentarlo.");
        }
    }

    public Task GuardarAtencionAsync(Atencion atencion, CancellationToken ct = default) => AgregarAsync(atencion, ct);

    public Task GuardarAntecedenteAsync(Antecedente antecedente, CancellationToken ct = default) => AgregarAsync(antecedente, ct);

    public Task GuardarNotaAsync(NotaCorreccion nota, CancellationToken ct = default) => AgregarAsync(nota, ct);

    private Task AgregarAsync<T>(T entidad, CancellationToken ct) where T : class
    {
        contexto.Set<T>().Add(entidad);
        return contexto.SaveChangesAsync(ct);
    }
}
