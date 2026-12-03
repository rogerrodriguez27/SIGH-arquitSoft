using Sigh.Administracion.Dominio.Catalogos;
using Sigh.Administracion.Dominio.Contratos;
using Sigh.Administracion.Dominio.Seguridad;
using Sigh.Compartido.Cache;
using Sigh.Compartido.Errores;
using Sigh.Compartido.Tiempo;

namespace Sigh.Administracion.Aplicacion.Catalogos.GestionarCatalogos;

/// <summary>
/// Altas, ediciones y cambios de estado de los catálogos (HU15, RF23). Cada cambio borra su clave de la
/// caché (FR-010) y queda como evento de seguridad (FR-007).
/// </summary>
public sealed class GestionarCatalogosCasoUso(
    IRepositorioCatalogos catalogos,
    IRepositorioEventosSeguridad eventos,
    ICacheCompartida cache,
    IReloj reloj)
{
    public async Task<ElementoCatalogoDto> RegistrarAsync(Guid actorId, TipoCatalogo tipo, string codigo,
        DatosElemento datos, CancellationToken ct = default)
    {
        var elemento = ElementoCatalogo.Crear(tipo, codigo, datos);
        if (await catalogos.ObtenerAsync(tipo, elemento.Codigo, ct) is not null)
            throw new ConflictoError("El código ya existe en el catálogo.");

        await catalogos.AgregarAsync([elemento], ct);
        await ConfirmarAsync(actorId, elemento, "registrado", ct);
        return ElementoCatalogoDto.Desde(elemento);
    }

    public async Task<ElementoCatalogoDto> EditarAsync(Guid actorId, TipoCatalogo tipo, string codigo,
        DatosElemento datos, CancellationToken ct = default)
    {
        var elemento = await ObtenerExistenteAsync(tipo, codigo, ct);
        elemento.Editar(datos);
        await catalogos.ActualizarAsync(elemento, ct);
        await ConfirmarAsync(actorId, elemento, "editado", ct);
        return ElementoCatalogoDto.Desde(elemento);
    }

    public async Task CambiarEstadoAsync(Guid actorId, TipoCatalogo tipo, string codigo, bool activo,
        CancellationToken ct = default)
    {
        var elemento = await ObtenerExistenteAsync(tipo, codigo, ct);
        if (activo) elemento.Reactivar();
        else elemento.Desactivar();
        await catalogos.ActualizarAsync(elemento, ct);
        await ConfirmarAsync(actorId, elemento, activo ? "reactivado" : "desactivado", ct);
    }

    private async Task<ElementoCatalogo> ObtenerExistenteAsync(TipoCatalogo tipo, string codigo, CancellationToken ct) =>
        await catalogos.ObtenerAsync(tipo, ElementoCatalogo.NormalizarCodigo(codigo), ct)
        ?? throw new RecursoNoEncontradoError("El elemento no existe en el catálogo.");

    private async Task ConfirmarAsync(Guid actorId, ElementoCatalogo elemento, string accion, CancellationToken ct)
    {
        await cache.EliminarAsync(ClavesCache.Catalogo(elemento.Tipo.ToString(), elemento.Codigo));
        await eventos.AgregarAsync(EventoSeguridad.Crear(TipoEventoSeguridad.CatalogoModificado, reloj, actorId,
            detalle: $"{elemento.Tipo} {elemento.Codigo} {accion}"), ct);
    }
}
