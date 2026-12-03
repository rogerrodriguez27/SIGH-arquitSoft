using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sigh.Compartido.Persistencia.EfCore;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Infraestructura.Persistencia.Configuraciones;

internal sealed class RecetaConfiguracion : IEntityTypeConfiguration<Receta>
{
    public void Configure(EntityTypeBuilder<Receta> builder)
    {
        builder.ToTable("recetas");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.MedicoNombre).HasMaxLength(150).IsRequired();
        builder.Property(r => r.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property<int>(ContextoModulo.PropiedadVersion).IsConcurrencyToken().HasDefaultValue(0);
        builder.HasOne<HistoriaClinica>().WithMany().HasForeignKey(r => r.HistoriaClinicaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Atencion>().WithMany().HasForeignKey(r => r.AtencionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => new { r.Estado, r.EmitidaEn }).HasDatabaseName("ix_recetas_estado_fecha");
        builder.OwnsMany(r => r.Items, i =>
        {
            i.ToTable("receta_items");
            i.WithOwner().HasForeignKey("RecetaId");
            i.HasKey("RecetaId", nameof(ItemReceta.CodigoMedicamento));
            i.Property(x => x.CodigoMedicamento).HasMaxLength(20);
            i.Property(x => x.Descripcion).HasMaxLength(400).IsRequired();
            i.Property(x => x.Dosis).HasMaxLength(100).IsRequired();
            i.Property(x => x.Frecuencia).HasMaxLength(100).IsRequired();
        });
    }
}

internal sealed class OrdenExamenConfiguracion : IEntityTypeConfiguration<OrdenExamen>
{
    public void Configure(EntityTypeBuilder<OrdenExamen> builder)
    {
        builder.ToTable("ordenes");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.MedicoNombre).HasMaxLength(150).IsRequired();
        builder.Property(o => o.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property<int>(ContextoModulo.PropiedadVersion).IsConcurrencyToken().HasDefaultValue(0);
        builder.HasOne<HistoriaClinica>().WithMany().HasForeignKey(o => o.HistoriaClinicaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Atencion>().WithMany().HasForeignKey(o => o.AtencionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(o => new { o.Estado, o.EmitidaEn }).HasDatabaseName("ix_ordenes_estado_fecha");
        builder.OwnsMany(o => o.Examenes, e =>
        {
            e.ToTable("orden_examenes");
            e.WithOwner().HasForeignKey("OrdenId");
            e.HasKey("OrdenId", nameof(ExamenSolicitado.CodigoExamen));
            e.Property(x => x.CodigoExamen).HasMaxLength(20);
            e.Property(x => x.Descripcion).HasMaxLength(200).IsRequired();
            e.Property(x => x.Unidad).HasMaxLength(30);
            e.Property(x => x.ValoresReferencia).HasMaxLength(200);
        });
        builder.OwnsMany(o => o.Resultados, r =>
        {
            r.ToTable("resultados");
            r.WithOwner().HasForeignKey("OrdenId");
            r.HasKey("OrdenId", nameof(ResultadoExamen.CodigoExamen));
            r.Property(x => x.CodigoExamen).HasMaxLength(20);
            r.Property(x => x.Valor).HasMaxLength(500).IsRequired();
            r.Property(x => x.Observacion).HasMaxLength(1000);
        });
    }
}
