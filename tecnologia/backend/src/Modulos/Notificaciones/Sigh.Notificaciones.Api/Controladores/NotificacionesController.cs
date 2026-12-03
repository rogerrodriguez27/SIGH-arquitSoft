using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sigh.Notificaciones.Aplicacion;
using Sigh.Notificaciones.Dominio.Contratos;

namespace Sigh.Notificaciones.Api.Controladores;

public sealed record ClavesSuscripcion([Required, MaxLength(200)] string P256dh, [Required, MaxLength(100)] string Auth);

public sealed record SuscripcionSolicitud([Required, MaxLength(1000)] string Endpoint, [Required] ClavesSuscripcion Keys);

public sealed record BajaSolicitud([Required, MaxLength(1000)] string Endpoint);

public sealed record ClavePublicaRespuesta(string? ClavePublica);

/// <summary>Bandeja interna y suscripción push del usuario (HU17, HU18, RF26, RF27).</summary>
[ApiController]
[Route("api/v1/notificaciones")]
[Tags("Notificaciones")]
[Authorize(Policy = "notificaciones.recibir")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
public sealed class NotificacionesController(BandejaCasoUso bandeja, IEnviadorPush enviador) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Avisos del usuario de los últimos 30 días – permiso notificaciones.recibir")]
    [ProducesResponseType<IReadOnlyList<NotificacionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<NotificacionDto>>> Listar(CancellationToken ct) =>
        Ok(await bandeja.ListarAsync(UsuarioId(), Roles(), ct));

    [HttpPost("{id:guid}/leer")]
    [EndpointSummary("Marca un aviso como leído – permiso notificaciones.recibir")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Leer(Guid id, CancellationToken ct)
    {
        await bandeja.MarcarLeidaAsync(id, UsuarioId(), Roles(), ct);
        return NoContent();
    }

    [HttpGet("clave-publica")]
    [EndpointSummary("Clave VAPID pública; vacía si el push no está configurado – permiso notificaciones.recibir")]
    [ProducesResponseType<ClavePublicaRespuesta>(StatusCodes.Status200OK)]
    public ActionResult<ClavePublicaRespuesta> ClavePublica() => Ok(new ClavePublicaRespuesta(enviador.ClavePublica));

    [HttpPost("suscripciones")]
    [EndpointSummary("Activa el push en este navegador – permiso notificaciones.recibir")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<IActionResult> Suscribir(SuscripcionSolicitud s, CancellationToken ct)
    {
        await bandeja.SuscribirAsync(UsuarioId(), s.Endpoint, s.Keys.P256dh, s.Keys.Auth, ct);
        return NoContent();
    }

    [HttpPost("suscripciones/baja")]
    [EndpointSummary("Desactiva el push en este navegador – permiso notificaciones.recibir")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DarDeBaja(BajaSolicitud solicitud, CancellationToken ct)
    {
        await bandeja.DarDeBajaAsync(UsuarioId(), solicitud.Endpoint, ct);
        return NoContent();
    }

    private Guid UsuarioId() => Guid.Parse(User.FindFirst("sub")!.Value);

    private string[] Roles() => [.. User.FindAll("role").Select(c => c.Value)];
}
