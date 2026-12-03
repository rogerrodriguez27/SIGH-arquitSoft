using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Sigh.Compartido.Eventos;
using Sigh.Compartido.Persistencia;
using Sigh.Notificaciones.Aplicacion;

namespace Sigh.Notificaciones.Api.Controladores;

public sealed record AlertaInternaSolicitud([Required] Guid? AlertaId);

/// <summary>
/// Endpoint interno para el proceso de alerta epidemiológica (ADR-014). Exige el token de Interno__Token y el proxy
/// público no lo expone. Sin token configurado, rechaza todo.
/// </summary>
[ApiController]
[Route("interno/v1/alertas-epidemiologicas")]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class AlertasInternasController(IPublicadorEventos eventos, IUnidadDeTrabajo unidad, IConfiguration configuracion) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Avisar([FromHeader(Name = "X-Token-Interno")] string? token, AlertaInternaSolicitud solicitud, CancellationToken ct)
    {
        var esperado = configuracion["Interno:Token"];
        if (string.IsNullOrEmpty(esperado) || !CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(token ?? string.Empty)), SHA256.HashData(Encoding.UTF8.GetBytes(esperado))))
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autorizado");

        await unidad.EjecutarEnTransaccionAsync(
            () => eventos.PublicarAsync(new AlertaEpidemiologicaDetectada(solicitud.AlertaId!.Value), ct), ct);
        return NoContent();
    }
}
