using Sigh.Administracion.Dominio.Catalogos;
using Sigh.Administracion.Dominio.Contratos;
using Sigh.Compartido.Errores;
using Sigh.Compartido.Paginacion;

namespace Sigh.Administracion.Aplicacion.Catalogos.BuscarCatalogo;

/// <summary>Búsqueda por código o descripción, sin distinguir mayúsculas ni tildes (spec 002, FR-006).</summary>
public sealed class BuscarCatalogoCasoUso(IRepositorioCatalogos catalogos)
{
    public async Task<Pagina<ElementoCatalogoDto>> EjecutarAsync(TipoCatalogo tipo, string? busqueda,
        bool incluirInactivos, int pagina, int tamano, CancellationToken ct = default)
    {
        if (pagina < 1 || tamano is < 1 or > 100)
            throw new ReglaNegocioError("La página debe ser 1 o mayor y el tamaño entre 1 y 100.");

        var resultado = await catalogos.BuscarAsync(tipo, ElementoCatalogo.NormalizarTexto(busqueda),
            incluirInactivos, pagina, tamano, ct);
        return new Pagina<ElementoCatalogoDto>(resultado.Elementos.Select(ElementoCatalogoDto.Desde).ToList(),
            resultado.NumeroPagina, resultado.Tamano, resultado.Total);
    }
}
