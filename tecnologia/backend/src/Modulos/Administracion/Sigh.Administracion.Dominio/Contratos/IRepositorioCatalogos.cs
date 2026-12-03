using Sigh.Administracion.Dominio.Catalogos;
using Sigh.Compartido.Paginacion;

namespace Sigh.Administracion.Dominio.Contratos;

/// <summary>Puerto de persistencia de los catálogos. No existe operación de eliminación (spec 002, FR-004).</summary>
public interface IRepositorioCatalogos
{
    /// <summary>Busca por el código ya normalizado.</summary>
    Task<ElementoCatalogo?> ObtenerAsync(TipoCatalogo tipo, string codigo, CancellationToken ct = default);

    /// <summary>Elementos cuyo código o descripción contienen todas las palabras, ordenados por código.</summary>
    Task<Pagina<ElementoCatalogo>> BuscarAsync(TipoCatalogo tipo, string? busqueda, bool incluirInactivos,
        int pagina, int tamano, CancellationToken ct = default);

    /// <summary>Tipo y código de todos los elementos, activos o no.</summary>
    Task<IReadOnlySet<(TipoCatalogo Tipo, string Codigo)>> ListarClavesAsync(CancellationToken ct = default);

    Task AgregarAsync(IReadOnlyCollection<ElementoCatalogo> elementos, CancellationToken ct = default);

    /// <summary>Guarda los cambios. Si otra operación lo modificó antes, lanza ConflictoError.</summary>
    Task ActualizarAsync(ElementoCatalogo elemento, CancellationToken ct = default);
}
