using Sigh.Administracion.Dominio.Catalogos;

namespace Sigh.Administracion.Aplicacion.Catalogos;

/// <summary>Elemento de un catálogo para la API (spec 002, plan.md).</summary>
public sealed record ElementoCatalogoDto(string Codigo, string Descripcion, string? Presentacion,
    string? Concentracion, string? Unidad, string? ValoresReferencia, bool Activo)
{
    internal static ElementoCatalogoDto Desde(ElementoCatalogo e) => new(e.Codigo, e.Descripcion, e.Presentacion,
        e.Concentracion, e.Unidad, e.ValoresReferencia, e.Activo);
}
