using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Infraestructura.Persistencia.Configuraciones;

internal sealed class HistoriaConfiguracion : IEntityTypeConfiguration<HistoriaClinica>
{
    public void Configure(EntityTypeBuilder<HistoriaClinica> builder)
    {
        builder.ToTable("historias_clinicas");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.Id).ValueGeneratedNever();
        builder.Property(h => h.Numero).HasMaxLength(20).IsRequired();
        builder.HasIndex(h => h.Numero).IsUnique().HasDatabaseName("ux_historias_clinicas_numero");
        builder.HasIndex(h => h.PacienteId).IsUnique().HasDatabaseName("ux_historias_clinicas_paciente");
        builder.HasMany(h => h.Atenciones).WithOne().HasForeignKey(a => a.HistoriaClinicaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(h => h.Antecedentes).WithOne().HasForeignKey(a => a.HistoriaClinicaId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class AntecedenteConfiguracion : IEntityTypeConfiguration<Antecedente>
{
    public void Configure(EntityTypeBuilder<Antecedente> builder)
    {
        builder.ToTable("antecedentes");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.AutorNombre).HasMaxLength(150).IsRequired();
        builder.Property(a => a.Descripcion).HasMaxLength(1000).IsRequired();
    }
}

internal sealed class AtencionConfiguracion : IEntityTypeConfiguration<Atencion>
{
    public void Configure(EntityTypeBuilder<Atencion> builder)
    {
        builder.ToTable("atenciones");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.MedicoNombre).HasMaxLength(150).IsRequired();
        builder.Property(a => a.Evolucion).HasMaxLength(8000).IsRequired();
        builder.Property(a => a.Tratamiento).HasMaxLength(4000).IsRequired();
        builder.Property(a => a.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasIndex(a => new { a.HistoriaClinicaId, a.RegistradaEn }).HasDatabaseName("ix_atenciones_historia_fecha");
        builder.HasMany(a => a.Notas).WithOne().HasForeignKey(n => n.AtencionId).OnDelete(DeleteBehavior.Restrict);
        builder.OwnsMany(a => a.Diagnosticos, d =>
        {
            d.ToTable("atencion_diagnosticos");
            d.WithOwner().HasForeignKey("AtencionId");
            d.HasKey("AtencionId", nameof(Diagnostico.CodigoCie10));
            d.Property(x => x.CodigoCie10).HasMaxLength(20);
            d.Property(x => x.Descripcion).HasMaxLength(200).IsRequired();
        });
    }
}

internal sealed class NotaCorreccionConfiguracion : IEntityTypeConfiguration<NotaCorreccion>
{
    public void Configure(EntityTypeBuilder<NotaCorreccion> builder)
    {
        builder.ToTable("notas_correccion");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).ValueGeneratedNever();
        builder.Property(n => n.AutorNombre).HasMaxLength(150).IsRequired();
        builder.Property(n => n.Texto).HasMaxLength(4000).IsRequired();
    }
}
