using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Persistencia.EfCore;
using Sigh.Notificaciones.Dominio.Entidades;

namespace Sigh.Notificaciones.Infraestructura.Persistencia;

/// <summary>Contexto de EF Core del módulo Notificaciones, dueño del esquema "notificaciones" (principio II).</summary>
public sealed class NotificacionesDbContext(DbContextOptions<NotificacionesDbContext> opciones, ConexionOltp? conexion = null)
    : ContextoModulo(opciones, Esquema, conexion)
{
    public const string Esquema = "notificaciones";

    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
    public DbSet<Lectura> Lecturas => Set<Lectura>();
    public DbSet<Suscripcion> Suscripciones => Set<Suscripcion>();
}

/// <summary>Solo para generar migraciones con "dotnet ef": la cadena no tiene credenciales (principio VI).</summary>
internal sealed class FabricaDisenoNotificaciones : IDesignTimeDbContextFactory<NotificacionesDbContext>
{
    public NotificacionesDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<NotificacionesDbContext>()
        .UseNpgsql("Host=localhost;Database=sigh_oltp", DependencyInjection.ConfigurarNpgsql).Options);
}

internal sealed class NotificacionConfiguracion : IEntityTypeConfiguration<Notificacion>
{
    public void Configure(EntityTypeBuilder<Notificacion> builder)
    {
        builder.ToTable("notificaciones");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).ValueGeneratedNever();
        builder.Property(n => n.Tipo).HasConversion<string>().HasMaxLength(30);
        builder.Property(n => n.RolDestino).HasMaxLength(30);
        builder.Property(n => n.Enlace).HasMaxLength(200).IsRequired();
        builder.Ignore(n => n.Texto);
        builder.HasIndex(n => n.CreadaEn).HasDatabaseName("ix_notificaciones_creada_en");
        builder.HasIndex(n => n.CreadaEn, "ix_notificaciones_pendientes").HasFilter("push_procesada_en IS NULL");
    }
}

internal sealed class LecturaConfiguracion : IEntityTypeConfiguration<Lectura>
{
    public void Configure(EntityTypeBuilder<Lectura> builder)
    {
        builder.ToTable("lecturas");
        builder.HasKey(l => new { l.NotificacionId, l.UsuarioId });
        builder.HasOne<Notificacion>().WithMany().HasForeignKey(l => l.NotificacionId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class SuscripcionConfiguracion : IEntityTypeConfiguration<Suscripcion>
{
    public void Configure(EntityTypeBuilder<Suscripcion> builder)
    {
        builder.ToTable("suscripciones");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.Endpoint).HasMaxLength(1000).IsRequired();
        builder.Property(s => s.ClaveP256dh).HasMaxLength(200).IsRequired();
        builder.Property(s => s.ClaveAuth).HasMaxLength(100).IsRequired();
        builder.HasIndex(s => s.Endpoint).IsUnique().HasDatabaseName("ux_suscripciones_endpoint");
        builder.HasIndex(s => s.UsuarioId).HasDatabaseName("ix_suscripciones_usuario");
    }
}
