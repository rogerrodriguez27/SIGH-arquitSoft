using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sigh.Hce.Api.Solicitudes;
using Sigh.Hce.Aplicacion;
using Sigh.Hce.Aplicacion.Atenciones;
using Sigh.Hce.Aplicacion.ConsultarHistoria;
using Sigh.Hce.Aplicacion.RegistrarAtencion;

namespace Sigh.Hce.Api.Controladores;

/// <summary>Historia clínica del paciente (HU04, HU05, spec 003). No hay PUT ni DELETE (RN-04).</summary>
[ApiController]
[Route("api/v1/pacientes/{pacienteId:guid}")]
[Tags("Historia clínica")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
public sealed class HistoriasController : ControllerBase
{
    [HttpGet("historia")]
    [Authorize(Policy = PermisosHce.Consultar)]
    [AccesoHistoria(AccionesHce.ConsultarHistoria)]
    [EndpointSummary("Consulta la historia clínica completa (HU04) – permiso hce.consultar")]
    [ProducesResponseType<HistoriaDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HistoriaDto>> Consultar([FromServices] ConsultarHistoriaCasoUso casoUso,
        Guid pacienteId, CancellationToken ct) =>
        Ok(await casoUso.EjecutarAsync(pacienteId, User.Medico(), ct));

    [HttpPost("antecedentes")]
    [Authorize(Policy = PermisosHce.RegistrarAtencion)]
    [AccesoHistoria(AccionesHce.RegistrarAntecedente)]
    [EndpointSummary("Agrega un antecedente – permiso hce.registrar_atencion")]
    [ProducesResponseType<RegistroCreado>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<ActionResult<RegistroCreado>> AgregarAntecedente([FromServices] AgregarAntecedenteCasoUso casoUso,
        Guid pacienteId, AntecedenteSolicitud solicitud, CancellationToken ct) =>
        Created($"/api/v1/pacientes/{pacienteId}/historia",
            new RegistroCreado(await casoUso.EjecutarAsync(pacienteId, User.Medico(), solicitud.Descripcion, ct)));

    [HttpPost("atenciones")]
    [Authorize(Policy = PermisosHce.RegistrarAtencion)]
    [AccesoHistoria(AccionesHce.RegistrarAtencion)]
    [EndpointSummary("Registra y firma una atención (HU05, RN-01 a RN-04) – permiso hce.registrar_atencion")]
    [ProducesResponseType<RegistroCreado>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<ActionResult<RegistroCreado>> RegistrarAtencion([FromServices] RegistrarAtencionCasoUso casoUso,
        Guid pacienteId, RegistrarAtencionSolicitud solicitud, CancellationToken ct) =>
        Created($"/api/v1/pacientes/{pacienteId}/historia",
            new RegistroCreado(await casoUso.EjecutarAsync(new RegistrarAtencionComando(pacienteId, User.Medico(),
                solicitud.Evolucion, solicitud.CodigosCie10, solicitud.Tratamiento), ct)));
}
