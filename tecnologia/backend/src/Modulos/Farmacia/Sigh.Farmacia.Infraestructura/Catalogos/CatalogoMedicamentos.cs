using System.Text.Json;
using Sigh.Administracion.Aplicacion.Publico;
using Sigh.Compartido.Cache;
using Sigh.Farmacia.Dominio.Contratos;

namespace Sigh.Farmacia.Infraestructura.Catalogos;

/// <summary>Adapter al servicio de catálogos de Administración.</summary>
internal sealed class CatalogoMedicamentosAdministracion(IServicioCatalogos catalogos) : ICatalogoMedicamentos
{
    public async Task<MedicamentoCatalogo?> BuscarAsync(string codigo, CancellationToken ct = default) =>
        await catalogos.ObtenerActivoAsync(TipoCatalogoPublico.Medicamento, codigo, ct) is { } e
            ? new MedicamentoCatalogo(e.Codigo, string.Join(' ', new[] { e.Descripcion, e.Concentracion, e.Presentacion }
                .Where(t => !string.IsNullOrWhiteSpace(t))))
            : null;
}

/// <summary>
/// Decorator con la caché compartida (ADR-006). Usa la misma clave y el mismo formato {Codigo, Descripcion}
/// que la HCE, así que comparten la entrada y Administración borra una sola clave al cambiar el medicamento.
/// </summary>
internal sealed class CatalogoMedicamentosEnCache(ICatalogoMedicamentos interno, ICacheCompartida cache) : ICatalogoMedicamentos
{
    private static readonly TimeSpan Duracion = TimeSpan.FromHours(12);

    public async Task<MedicamentoCatalogo?> BuscarAsync(string codigo, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(codigo))
            return null;
        var clave = ClavesCache.Catalogo(nameof(TipoCatalogoPublico.Medicamento), codigo);
        if (await cache.ObtenerAsync(clave) is { } guardado)
            return JsonSerializer.Deserialize<MedicamentoCatalogo>(guardado);
        var valor = await interno.BuscarAsync(codigo, ct);
        if (valor is not null)
            await cache.GuardarAsync(clave, JsonSerializer.Serialize(valor), Duracion);
        return valor;
    }
}
