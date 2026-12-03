using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Persistencia.EfCore;
using Sigh.Reportes.Dominio.Contratos;
using Sigh.Reportes.Dominio.Entidades;

namespace Sigh.Reportes.Infraestructura.Persistencia;

/// <summary>Contexto de EF Core del módulo Reportes, dueño del esquema "reportes" de sigh_oltp (principio II).</summary>
public sealed class ReportesDbContext(DbContextOptions<ReportesDbContext> opciones, ConexionOltp? conexion = null)
    : ContextoModulo(opciones, Esquema, conexion)
{
    public const string Esquema = "reportes";

    public DbSet<RevisionAlerta> Revisiones => Set<RevisionAlerta>();
}

/// <summary>Solo para generar migraciones con "dotnet ef": la cadena no tiene credenciales (principio VI).</summary>
internal sealed class FabricaDisenoReportes : IDesignTimeDbContextFactory<ReportesDbContext>
{
    public ReportesDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<ReportesDbContext>()
        .UseNpgsql("Host=localhost;Database=sigh_oltp", DependencyInjection.ConfigurarNpgsql).Options);
}

internal sealed class RevisionAlertaConfiguracion : IEntityTypeConfiguration<RevisionAlerta>
{
    public void Configure(EntityTypeBuilder<RevisionAlerta> builder)
    {
        builder.ToTable("revisiones_alerta");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.Estado).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Comentario).HasMaxLength(1000).IsRequired();
        builder.Property(r => r.UsuarioNombre).HasMaxLength(150).IsRequired();
        builder.HasIndex(r => new { r.AlertaId, r.RegistradaEn }).HasDatabaseName("ix_revisiones_alerta_fecha");
    }
}

internal sealed class RepositorioRevisionesEfCore(ReportesDbContext contexto) : IRepositorioRevisiones
{
    public Task AgregarAsync(RevisionAlerta revision, CancellationToken ct = default)
    {
        contexto.Revisiones.Add(revision);
        return contexto.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<RevisionAlerta>> ObtenerAsync(IReadOnlyCollection<Guid> alertaIds, CancellationToken ct = default) =>
        await contexto.Revisiones.AsNoTracking().Where(r => alertaIds.Contains(r.AlertaId)).ToListAsync(ct);
}
