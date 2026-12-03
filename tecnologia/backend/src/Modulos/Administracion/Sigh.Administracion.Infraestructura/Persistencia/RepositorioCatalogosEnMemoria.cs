using System.Collections.Concurrent;
using Sigh.Administracion.Dominio.Catalogos;
using Sigh.Administracion.Dominio.Contratos;
using Sigh.Compartido.Paginacion;

namespace Sigh.Administracion.Infraestructura.Persistencia;

/// <summary>Implementación en memoria para pruebas (docs §2).</summary>
public sealed class RepositorioCatalogosEnMemoria : IRepositorioCatalogos
{
    private readonly ConcurrentDictionary<(TipoCatalogo, string), ElementoCatalogo> _elementos = new();

    public Task<ElementoCatalogo?> ObtenerAsync(TipoCatalogo tipo, string codigo, CancellationToken ct = default) =>
        Task.FromResult(_elementos.GetValueOrDefault((tipo, codigo)));

    public Task<Pagina<ElementoCatalogo>> BuscarAsync(TipoCatalogo tipo, string? busqueda, bool incluirInactivos,
        int pagina, int tamano, CancellationToken ct = default)
    {
        var palabras = (busqueda ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var lista = _elementos.Values
            .Where(e => e.Tipo == tipo && (incluirInactivos || e.Activo) && palabras.All(e.TextoBusqueda.Contains))
            .OrderBy(e => e.Codigo, StringComparer.Ordinal).ToList();
        return Task.FromResult(new Pagina<ElementoCatalogo>(
            lista.Skip((pagina - 1) * tamano).Take(tamano).ToList(), pagina, tamano, lista.Count));
    }

    public Task<IReadOnlySet<(TipoCatalogo Tipo, string Codigo)>> ListarClavesAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlySet<(TipoCatalogo, string)>>(_elementos.Keys.ToHashSet());

    public Task AgregarAsync(IReadOnlyCollection<ElementoCatalogo> elementos, CancellationToken ct = default)
    {
        foreach (var e in elementos) _elementos[(e.Tipo, e.Codigo)] = e;
        return Task.CompletedTask;
    }

    public Task ActualizarAsync(ElementoCatalogo elemento, CancellationToken ct = default) => Task.CompletedTask;
}
