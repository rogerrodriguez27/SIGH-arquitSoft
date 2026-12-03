using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sigh.Admision.Api.Solicitudes;
using Sigh.Admision.Aplicacion.Ingresos;
using Sigh.Admision.Dominio.Entidades;

namespace Sigh.Admision.Api.Controladores;

public sealed record PacienteEnAtencion(Guid PacienteId);

/// <summary>Triaje y cola de atención (HU03, RF05, RF06).</summary>
[ApiController]
[Route("api/v1/ingresos")]
[Tags("Admisión y triaje")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
public sealed class IngresosController : ControllerBase
{
    [HttpGet("pendientes-triaje")]
    [Authorize(Policy = PermisosAdmision.RegistrarPacientes)]
    [EndpointSummary("Ingresos pendientes de triaje, por orden de llegada – permiso pacientes.registrar")]
    [ProducesResponseType<IReadOnlyList<IngresoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<IngresoDto>>> Pendientes([FromServices] GestionarIngresosCasoUso casoUso, CancellationToken ct) =>
        Ok(await casoUso.ListarAsync(EstadoIngreso.PendienteTriaje, ct));

    [HttpGet("cola")]
    [Authorize(Policy = PermisosAdmision.PoliticaCola)]
    [EndpointSummary("Cola de atención por prioridad y llegada (RF06) – permiso triaje.registrar o hce.consultar")]
    [ProducesResponseType<IReadOnlyList<IngresoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<IngresoDto>>> Cola([FromServices] GestionarIngresosCasoUso casoUso, CancellationToken ct) =>
        Ok(await casoUso.ListarAsync(EstadoIngreso.EnCola, ct));

    [HttpPost("{ingresoId:guid}/triaje")]
    [Authorize(Policy = PermisosAdmision.RegistrarTriaje)]
    [EndpointSummary("Registra signos vitales, motivo y prioridad (RF05, RF06) – permiso triaje.registrar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<IActionResult> Triaje([FromServices] TriajeCasoUso casoUso, Guid ingresoId, TriajeSolicitud solicitud, CancellationToken ct)
    {
        await casoUso.RegistrarAsync(ingresoId, solicitud.Signos, solicitud.Motivo, solicitud.Prioridad!.Value, User.Actor("EnfermeroTriaje"), ct);
        return NoContent();
    }

    [HttpPost("{ingresoId:guid}/retirar")]
    [Authorize(Policy = PermisosAdmision.RegistrarPacientes)]
    [EndpointSummary("Cierra el ingreso de un paciente que se retiró sin atenderse – permiso pacientes.registrar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<IActionResult> Retirar([FromServices] GestionarIngresosCasoUso casoUso, Guid ingresoId, CancellationToken ct)
    {
        await casoUso.RetirarAsync(ingresoId, User.Actor("PersonalAdmision", "EnfermeroTriaje"), ct);
        return NoContent();
    }

    [HttpPost("{ingresoId:guid}/atender")]
    [Authorize(Policy = PermisosAdmision.RegistrarAtencion)]
    [EndpointSummary("El médico toma al paciente de la cola – permiso hce.registrar_atencion")]
    [ProducesResponseType<PacienteEnAtencion>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<ActionResult<PacienteEnAtencion>> Atender([FromServices] GestionarIngresosCasoUso casoUso, Guid ingresoId, CancellationToken ct) =>
        Ok(new PacienteEnAtencion(await casoUso.AtenderAsync(ingresoId, User.Actor("Medico"), ct)));
}
