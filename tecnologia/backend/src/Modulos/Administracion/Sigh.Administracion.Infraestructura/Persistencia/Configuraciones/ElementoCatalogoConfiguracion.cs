using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sigh.Compartido.Persistencia.EfCore;
using Sigh.Administracion.Dominio.Catalogos;

namespace Sigh.Administracion.Infraestructura.Persistencia.Configuraciones;

/// <summary>Tabla catalogo_elementos (spec 002, plan.md).</summary>
internal sealed class ElementoCatalogoConfiguracion : IEntityTypeConfiguration<ElementoCatalogo>
{
    public void Configure(EntityTypeBuilder<ElementoCatalogo> builder)
    {
        builder.ToTable("catalogo_elementos", t => t.HasCheckConstraint(
            "ck_catalogo_elementos_tipo", "tipo IN ('Cie10','Medicamento','Examen')"));
        builder.HasKey(e => new { e.Tipo, e.Codigo });
        builder.Property(e => e.Tipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Codigo).HasMaxLength(20);
        builder.Property(e => e.Descripcion).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Presentacion).HasMaxLength(100);
        builder.Property(e => e.Concentracion).HasMaxLength(60);
        builder.Property(e => e.Unidad).HasMaxLength(30);
        builder.Property(e => e.ValoresReferencia).HasMaxLength(200);
        builder.Property(e => e.TextoBusqueda).HasMaxLength(230).IsRequired();
        builder.Property<int>(ContextoModulo.PropiedadVersion).IsConcurrencyToken().HasDefaultValue(0);
    }
}
