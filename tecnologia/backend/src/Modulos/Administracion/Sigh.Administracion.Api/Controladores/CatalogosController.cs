using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sigh.Administracion.Api.Respuestas;
using Sigh.Administracion.Aplicacion.Catalogos;
using Sigh.Administracion.Aplicacion.Catalogos.BuscarCatalogo;
using Sigh.Administracion.Aplicacion.Catalogos.GestionarCatalogos;
using Sigh.Administracion.Dominio.Catalogos;
using Sigh.Administracion.Dominio.Permisos;
using Sigh.Compartido.Errores;

namespace Sigh.Administracion.Api.Controladores;

/// <summary>Datos editables de un elemento de catálogo (spec 002, plan.md).</summary>
public record EditarElementoSolicitud(
    [Required, StringLength(200, MinimumLength = 3)] string Descripcion,
    [MaxLength(100)] string? Presentacion,
    [MaxLength(60)] string? Concentracion,
    [MaxLength(30)] string? Unidad,
    [MaxLength(200)] string? ValoresReferencia)
{
    internal DatosElemento ADatos() => new(Descripcion, Presentacion, Concentracion, Unidad, ValoresReferencia);
}

public sealed record RegistrarElementoSolicitud(
    [Required, MaxLength(20)] string Codigo,
    string Descripcion, string? Presentacion, string? Concentracion, string? Unidad, string? ValoresReferencia)
    : EditarElementoSolicitud(Descripcion, Presentacion, Concentracion, Unidad, ValoresReferencia);

/// <summary>Catálogos clínicos (HU15, RF23). No existe DELETE: los elementos solo se desactivan.</summary>
[ApiController]
[Route("api/v1/catalogos/{tipo}")]
[Tags("Catalogos")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
public sealed class CatalogosController(BuscarCatalogoCasoUso buscar, GestionarCatalogosCasoUso gestionar) : ControllerBase
{
    [HttpGet]
    [Authorize]
    [EndpointSummary("Busca en un catálogo: cie10, medicamentos o examenes (RF23)")]
    [EndpointDescription("Cualquier usuario con sesión. Los elementos desactivados solo se incluyen si el usuario tiene el permiso catalogos.gestionar.")]
    [ProducesResponseType<PaginaRespuesta<ElementoCatalogoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginaRespuesta<ElementoCatalogoDto>>> Buscar(string tipo,
        [FromQuery, MaxLength(100)] string? busqueda, [FromQuery] bool incluirInactivos = false,
        [FromQuery, Range(1, 100_000)] int pagina = 1, [FromQuery, Range(1, 100)] int tamano = 20, CancellationToken ct = default)
    {
        var verInactivos = incluirInactivos && User.HasClaim("perm", CodigoPermiso.GestionarCatalogos);
        return Ok(PaginaRespuesta<ElementoCatalogoDto>.Desde(
            await buscar.EjecutarAsync(Tipo(tipo), busqueda, verInactivos, pagina, tamano, ct)));
    }

    [HttpPost]
    [Authorize(Policy = CodigoPermiso.GestionarCatalogos)]
    [EndpointSummary("Registra un elemento – permiso catalogos.gestionar")]
    [ProducesResponseType<ElementoCatalogoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<ActionResult<ElementoCatalogoDto>> Registrar(string tipo, RegistrarElementoSolicitud solicitud, CancellationToken ct)
    {
        var creado = await gestionar.RegistrarAsync(ActorId(), Tipo(tipo), solicitud.Codigo, solicitud.ADatos(), ct);
        return Created($"/api/v1/catalogos/{tipo}/{creado.Codigo}", creado);
    }

    [HttpPut("{codigo}")]
    [Authorize(Policy = CodigoPermiso.GestionarCatalogos)]
    [EndpointSummary("Edita un elemento, sin cambiar su código – permiso catalogos.gestionar")]
    [ProducesResponseType<ElementoCatalogoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<ActionResult<ElementoCatalogoDto>> Editar(string tipo, string codigo, EditarElementoSolicitud solicitud, CancellationToken ct) =>
        Ok(await gestionar.EditarAsync(ActorId(), Tipo(tipo), codigo, solicitud.ADatos(), ct));

    [HttpPost("{codigo}/desactivar")]
    [Authorize(Policy = CodigoPermiso.GestionarCatalogos)]
    [EndpointSummary("Desactiva un elemento – permiso catalogos.gestionar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Desactivar(string tipo, string codigo, CancellationToken ct)
    {
        await gestionar.CambiarEstadoAsync(ActorId(), Tipo(tipo), codigo, activo: false, ct);
        return NoContent();
    }

    [HttpPost("{codigo}/reactivar")]
    [Authorize(Policy = CodigoPermiso.GestionarCatalogos)]
    [EndpointSummary("Reactiva un elemento – permiso catalogos.gestionar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reactivar(string tipo, string codigo, CancellationToken ct)
    {
        await gestionar.CambiarEstadoAsync(ActorId(), Tipo(tipo), codigo, activo: true, ct);
        return NoContent();
    }

    private static TipoCatalogo Tipo(string ruta) => ruta switch
    {
        "cie10" => TipoCatalogo.Cie10,
        "medicamentos" => TipoCatalogo.Medicamento,
        "examenes" => TipoCatalogo.Examen,
        _ => throw new RecursoNoEncontradoError("El catálogo no existe."),
    };

    private Guid ActorId() => Guid.Parse(User.FindFirst("sub")!.Value);
}
