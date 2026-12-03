using Sigh.Administracion.Aplicacion.Publico;
using Sigh.Administracion.Dominio.Catalogos;
using Sigh.Administracion.Dominio.Contratos;

namespace Sigh.Administracion.Aplicacion.Catalogos;

/// <summary>Implementación de <see cref="IServicioCatalogos"/>, interna al módulo.</summary>
internal sealed class ServicioCatalogos(IRepositorioCatalogos catalogos) : IServicioCatalogos
{
    public async Task<ElementoCatalogoPublico?> ObtenerActivoAsync(TipoCatalogoPublico tipo, string codigo,
        CancellationToken ct = default)
    {
        var e = await catalogos.ObtenerAsync(Enum.Parse<TipoCatalogo>(tipo.ToString()),
            ElementoCatalogo.NormalizarCodigo(codigo), ct);
        return e is { Activo: true }
            ? new ElementoCatalogoPublico(e.Codigo, e.Descripcion, e.Presentacion, e.Concentracion, e.Unidad, e.ValoresReferencia)
            : null;
    }
}
