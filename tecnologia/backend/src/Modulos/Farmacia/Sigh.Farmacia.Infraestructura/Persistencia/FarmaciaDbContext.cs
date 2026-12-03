using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Persistencia.EfCore;
using Sigh.Farmacia.Dominio.Entidades;

namespace Sigh.Farmacia.Infraestructura.Persistencia;

/// <summary>Contexto de EF Core del módulo Farmacia, dueño del esquema "farmacia" (principio II).</summary>
public sealed class FarmaciaDbContext(DbContextOptions<FarmaciaDbContext> opciones, ConexionOltp? conexion = null)
    : ContextoModulo(opciones, Esquema, conexion)
{
    public const string Esquema = "farmacia";

    public DbSet<MedicamentoInventario> Medicamentos => Set<MedicamentoInventario>();
    public DbSet<Dispensacion> Dispensaciones => Set<Dispensacion>();
}

/// <summary>Solo para generar migraciones con "dotnet ef": la cadena no tiene credenciales (principio VI).</summary>
internal sealed class FabricaDisenoFarmacia : IDesignTimeDbContextFactory<FarmaciaDbContext>
{
    public FarmaciaDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<FarmaciaDbContext>()
        .UseNpgsql("Host=localhost;Database=sigh_oltp", DependencyInjection.ConfigurarNpgsql).Options);
}

internal sealed class MedicamentoConfiguracion : IEntityTypeConfiguration<MedicamentoInventario>
{
    public void Configure(EntityTypeBuilder<MedicamentoInventario> builder)
    {
        builder.ToTable("medicamentos");
        builder.HasKey(m => m.Codigo);
        builder.Property(m => m.Codigo).HasMaxLength(20);
        builder.Property(m => m.Descripcion).HasMaxLength(400).IsRequired();
        builder.HasMany(m => m.Lotes).WithOne().HasForeignKey(l => l.CodigoMedicamento).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LoteConfiguracion : IEntityTypeConfiguration<Lote>
{
    public void Configure(EntityTypeBuilder<Lote> builder)
    {
        builder.ToTable("lotes", t => t.HasCheckConstraint("ck_lotes_disponible", "disponible >= 0 AND disponible <= recibido"));
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedNever();
        builder.Property(l => l.Numero).HasMaxLength(40).IsRequired();
        builder.Property<int>(ContextoModulo.PropiedadVersion).IsConcurrencyToken().HasDefaultValue(0);
        builder.HasIndex(l => new { l.CodigoMedicamento, l.Vencimiento }).HasDatabaseName("ix_lotes_medicamento_vencimiento");
    }
}

internal sealed class DispensacionConfiguracion : IEntityTypeConfiguration<Dispensacion>
{
    public void Configure(EntityTypeBuilder<Dispensacion> builder)
    {
        builder.ToTable("dispensaciones");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedNever();
        builder.HasIndex(d => d.RecetaId).IsUnique().HasDatabaseName("ux_dispensaciones_receta");
        builder.OwnsMany(d => d.Salidas, s =>
        {
            s.ToTable("dispensacion_salidas");
            s.WithOwner().HasForeignKey("DispensacionId");
            s.HasKey("DispensacionId", nameof(Salida.LoteId));
            s.Property(x => x.CodigoMedicamento).HasMaxLength(20).IsRequired();
            s.HasOne<Lote>().WithMany().HasForeignKey(x => x.LoteId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
