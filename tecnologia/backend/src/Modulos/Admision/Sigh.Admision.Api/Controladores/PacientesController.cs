using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sigh.Admision.Api.Solicitudes;
using Sigh.Admision.Aplicacion.Ingresos;
using Sigh.Admision.Aplicacion.Pacientes;
using Sigh.Admision.Dominio.Entidades;

namespace Sigh.Admision.Api.Controladores;

/// <summary>Pacientes (HU01, HU02). Las búsquedas usan POST para que el DNI no quede en la URL ni en los logs (FR-009).</summary>
[ApiController]
[Route("api/v1/pacientes")]
[Tags("Admisión y triaje")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
public sealed class PacientesController : ControllerBase
{
    [HttpPost("consulta-identidad")]
    [Authorize(Policy = PermisosAdmision.RegistrarPacientes)]
    [EndpointSummary("Valida un DNI: primero en el SIGH y después en el servicio de identidad (RF01) – permiso pacientes.registrar")]
    [ProducesResponseType<ConsultaIdentidadDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ConsultaIdentidadDto>> ConsultarIdentidad([FromServices] ConsultarIdentidadCasoUso casoUso,
        ConsultaIdentidadSolicitud solicitud, CancellationToken ct) =>
        Ok(await casoUso.EjecutarAsync(solicitud.Dni, ct));

    [HttpPost]
    [Authorize(Policy = PermisosAdmision.RegistrarPacientes)]
    [EndpointSummary("Registra un paciente y abre su historia (RF01, RF02) – permiso pacientes.registrar")]
    [ProducesResponseType<PacienteDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<PacienteDto>> Registrar([FromServices] RegistrarPacienteCasoUso casoUso,
        RegistrarPacienteSolicitud s, CancellationToken ct)
    {
        var datos = new DatosPaciente(s.TipoDocumento!.Value, s.NumeroDocumento, s.Nombres, s.ApellidoPaterno, s.ApellidoMaterno,
            s.Sexo!.Value, s.FechaNacimiento, s.Distrito, s.Telefono);
        var paciente = await casoUso.EjecutarAsync(new RegistrarPacienteComando(datos, s.RegistroManual,
            User.Actor("PersonalAdmision", "EnfermeroTriaje")), ct);
        return Created($"/api/v1/pacientes/{paciente.Id}", paciente);
    }

    [HttpPost("buscar")]
    [Authorize(Policy = PermisosAdmision.PoliticaBuscar)]
    [EndpointSummary("Busca por documento, nombres y apellidos o número de historia (RF03) – permiso pacientes.registrar o hce.consultar")]
    [ProducesResponseType<IReadOnlyList<PacienteDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PacienteDto>>> Buscar([FromServices] BuscarPacientesCasoUso casoUso,
        BuscarPacientesSolicitud solicitud, CancellationToken ct) =>
        Ok(await casoUso.EjecutarAsync(solicitud.Busqueda, ct));

    [HttpGet("{pacienteId:guid}")]
    [Authorize(Policy = PermisosAdmision.PoliticaBuscar)]
    [EndpointSummary("Consulta un paciente – permiso pacientes.registrar o hce.consultar")]
    [ProducesResponseType<PacienteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<PacienteDto>> Obtener([FromServices] BuscarPacientesCasoUso casoUso, Guid pacienteId, CancellationToken ct) =>
        Ok(await casoUso.ObtenerAsync(pacienteId, ct));

    [HttpGet("{pacienteId:guid}/triajes")]
    [Authorize(Policy = PermisosAdmision.ConsultarHce)]
    [EndpointSummary("Consulta los últimos triajes del paciente – permiso hce.consultar")]
    [ProducesResponseType<IReadOnlyList<TriajeDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<TriajeDto>>> Triajes([FromServices] TriajeCasoUso casoUso, Guid pacienteId, CancellationToken ct) =>
        Ok(await casoUso.ConsultarAsync(pacienteId, User.Actor("Medico"), ct));

    [HttpPost("{pacienteId:guid}/ingresos")]
    [Authorize(Policy = PermisosAdmision.RegistrarPacientes)]
    [EndpointSummary("Registra el ingreso a consulta externa o emergencia (RF04) – permiso pacientes.registrar")]
    [ProducesResponseType<IngresoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<IngresoDto>> RegistrarIngreso([FromServices] GestionarIngresosCasoUso casoUso, Guid pacienteId,
        IngresoSolicitud solicitud, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await casoUso.RegistrarAsync(pacienteId, solicitud.Tipo!.Value,
            User.Actor("PersonalAdmision", "EnfermeroTriaje"), ct));
}
