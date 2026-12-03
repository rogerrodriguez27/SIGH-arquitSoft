using System.Text.Json;
using Sigh.Administracion.Aplicacion.Publico;
using Sigh.Compartido.Cache;
using Sigh.Hce.Dominio.Contratos;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Infraestructura.Catalogos;

/// <summary>
/// Patrón Decorator (ADR-006): Redis envuelve a Administración. La caché no es fuente de verdad: si falla,
/// responde Administración. Los códigos no válidos no se guardan. Administración borra la clave al cambiar
/// el elemento (spec 002, FR-010).
/// </summary>
internal sealed class CatalogoCie10EnCache(ICatalogoCie10 interno, ICacheCompartida cache) : ICatalogoCie10
{
    public Task<Diagnostico?> BuscarAsync(string codigo, CancellationToken ct = default) =>
        cache.ObtenerCatalogoAsync(TipoCatalogoPublico.Cie10, codigo, () => interno.BuscarAsync(codigo, ct));
}

internal sealed class CatalogoMedicamentosEnCache(ICatalogoMedicamentos interno, ICacheCompartida cache) : ICatalogoMedicamentos
{
    public Task<MedicamentoCatalogo?> BuscarAsync(string codigo, CancellationToken ct = default) =>
        cache.ObtenerCatalogoAsync(TipoCatalogoPublico.Medicamento, codigo, () => interno.BuscarAsync(codigo, ct));
}

internal sealed class CatalogoExamenesEnCache(ICatalogoExamenes interno, ICacheCompartida cache) : ICatalogoExamenes
{
    public Task<ExamenSolicitado?> BuscarAsync(string codigo, CancellationToken ct = default) =>
        cache.ObtenerCatalogoAsync(TipoCatalogoPublico.Examen, codigo, () => interno.BuscarAsync(codigo, ct));
}

internal static class LecturaConCache
{
    private static readonly TimeSpan Duracion = TimeSpan.FromHours(12);

    public static async Task<T?> ObtenerCatalogoAsync<T>(this ICacheCompartida cache, TipoCatalogoPublico tipo, string codigo,
        Func<Task<T?>> consultar) where T : class
    {
        if (string.IsNullOrWhiteSpace(codigo))
            return null;
        var clave = ClavesCache.Catalogo(tipo.ToString(), codigo);
        if (await cache.ObtenerAsync(clave) is { } guardado)
            return JsonSerializer.Deserialize<T>(guardado);

        var valor = await consultar();
        if (valor is not null)
            await cache.GuardarAsync(clave, JsonSerializer.Serialize(valor), Duracion);
        return valor;
    }
}
