using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sigh.Admision.Dominio.Entidades;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Persistencia.EfCore;

namespace Sigh.Admision.Infraestructura.Persistencia;

/// <summary>Contexto de EF Core del módulo Admisión y Triaje, dueño del esquema "admision" (principio II).</summary>
public sealed class AdmisionDbContext(DbContextOptions<AdmisionDbContext> opciones, ConexionOltp? conexion = null)
    : ContextoModulo(opciones, Esquema, conexion)
{
    public const string Esquema = "admision";

    public DbSet<Paciente> Pacientes => Set<Paciente>();
    public DbSet<Ingreso> Ingresos => Set<Ingreso>();
}

/// <summary>Solo para generar migraciones con "dotnet ef": la cadena no tiene credenciales (principio VI).</summary>
internal sealed class FabricaDisenoAdmision : IDesignTimeDbContextFactory<AdmisionDbContext>
{
    public AdmisionDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<AdmisionDbContext>()
        .UseNpgsql("Host=localhost;Database=sigh_oltp", DependencyInjection.ConfigurarNpgsql).Options);
}

internal sealed class PacienteConfiguracion : IEntityTypeConfiguration<Paciente>
{
    public void Configure(EntityTypeBuilder<Paciente> builder)
    {
        builder.ToTable("pacientes");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.TipoDocumento).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.NumeroDocumento).HasMaxLength(15);
        builder.Property(p => p.Nombres).HasMaxLength(80).IsRequired();
        builder.Property(p => p.ApellidoPaterno).HasMaxLength(80).IsRequired();
        builder.Property(p => p.ApellidoMaterno).HasMaxLength(80).IsRequired();
        builder.Property(p => p.Sexo).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Distrito).HasMaxLength(60).IsRequired();
        builder.Property(p => p.Telefono).HasMaxLength(15);
        builder.Property(p => p.NumeroHistoria).HasMaxLength(20).IsRequired();
        builder.Property(p => p.TextoBusqueda).HasMaxLength(600).IsRequired();
        builder.HasIndex(p => new { p.TipoDocumento, p.NumeroDocumento }).IsUnique().HasDatabaseName("ux_pacientes_documento");
        builder.Ignore(p => p.NombreCompleto);
    }
}

internal sealed class IngresoConfiguracion : IEntityTypeConfiguration<Ingreso>
{
    public void Configure(EntityTypeBuilder<Ingreso> builder)
    {
        builder.ToTable("ingresos");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.Property(i => i.Tipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(i => i.Estado).HasConversion<string>().HasMaxLength(20);
        builder.Property(i => i.Prioridad).HasConversion<short?>();
        builder.Property<int>(ContextoModulo.PropiedadVersion).IsConcurrencyToken().HasDefaultValue(0);
        builder.Ignore(i => i.Abierto);
        builder.HasOne<Paciente>().WithMany().HasForeignKey(i => i.PacienteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.Triaje).WithOne().HasForeignKey<Triaje>(t => t.IngresoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(i => i.PacienteId, "ux_ingresos_paciente_abierto").IsUnique()
            .HasFilter("estado IN ('PendienteTriaje', 'EnCola')");
        builder.HasIndex(i => new { i.Estado, i.Prioridad, i.RegistradoEn }).HasDatabaseName("ix_ingresos_cola");
    }
}

internal sealed class TriajeConfiguracion : IEntityTypeConfiguration<Triaje>
{
    public void Configure(EntityTypeBuilder<Triaje> builder)
    {
        builder.ToTable("triajes");
        builder.HasKey(t => t.IngresoId);
        builder.Property(t => t.IngresoId).ValueGeneratedNever();
        builder.Property(t => t.EnfermeroNombre).HasMaxLength(150).IsRequired();
        builder.Property(t => t.Motivo).HasMaxLength(500).IsRequired();
        builder.Property(t => t.Prioridad).HasConversion<short>();
        builder.OwnsOne(t => t.Signos, s =>
        {
            s.Property<Guid>("TriajeIngresoId").HasColumnName("ingreso_id");       // misma clave y misma tabla que el triaje
            s.Property(x => x.Temperatura).HasColumnName("temperatura").HasPrecision(4, 1);
            s.Property(x => x.FrecuenciaCardiaca).HasColumnName("frecuencia_cardiaca");
            s.Property(x => x.FrecuenciaRespiratoria).HasColumnName("frecuencia_respiratoria");
            s.Property(x => x.PresionSistolica).HasColumnName("presion_sistolica");
            s.Property(x => x.PresionDiastolica).HasColumnName("presion_diastolica");
            s.Property(x => x.SaturacionOxigeno).HasColumnName("saturacion_oxigeno");
            s.Property(x => x.Peso).HasColumnName("peso").HasPrecision(5, 2);
            s.Property(x => x.Talla).HasColumnName("talla").HasPrecision(5, 1);
        });
        builder.Navigation(t => t.Signos).IsRequired();
    }
}
