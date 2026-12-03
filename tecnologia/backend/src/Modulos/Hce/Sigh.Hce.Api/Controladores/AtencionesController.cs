using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sigh.Hce.Api.Solicitudes;
using Sigh.Hce.Aplicacion;
using Sigh.Hce.Aplicacion.Atenciones;
using Sigh.Hce.Aplicacion.Indicaciones;

namespace Sigh.Hce.Api.Controladores;

/// <summary>Notas, recetas y órdenes de una atención firmada (HU06, HU07, RN-05).</summary>
[ApiController]
[Route("api/v1/atenciones/{atencionId:guid}")]
[Tags("Historia clínica")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
public sealed class AtencionesController : ControllerBase
{
    [HttpPost("notas")]
    [Authorize(Policy = PermisosHce.RegistrarAtencion)]
    [AccesoHistoria(AccionesHce.AgregarNotaCorreccion)]
    [EndpointSummary("Agrega una nota de corrección (RN-05) – permiso hce.registrar_atencion")]
    [ProducesResponseType<RegistroCreado>(StatusCodes.Status201Created)]
    public async Task<ActionResult<RegistroCreado>> AgregarNota([FromServices] AgregarNotaCorreccionCasoUso casoUso,
        Guid atencionId, NotaCorreccionSolicitud solicitud, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created,
            new RegistroCreado(await casoUso.EjecutarAsync(atencionId, User.Medico(), solicitud.Texto, ct)));

    [HttpPost("recetas")]
    [Authorize(Policy = PermisosHce.RecetasExamenes)]
    [AccesoHistoria(AccionesHce.EmitirReceta)]
    [EndpointSummary("Emite una receta electrónica (HU06) – permiso hce.recetas_examenes")]
    [ProducesResponseType<RegistroCreado>(StatusCodes.Status201Created)]
    public async Task<ActionResult<RegistroCreado>> EmitirReceta([FromServices] EmitirRecetaCasoUso casoUso,
        Guid atencionId, RecetaSolicitud solicitud, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, new RegistroCreado(await casoUso.EjecutarAsync(atencionId, User.Medico(),
            [.. solicitud.Items.Select(i => new ItemRecetaComando(i.CodigoMedicamento, i.Dosis, i.Frecuencia, i.DuracionDias, i.Cantidad))], ct)));

    [HttpPost("ordenes")]
    [Authorize(Policy = PermisosHce.RecetasExamenes)]
    [AccesoHistoria(AccionesHce.SolicitarExamenes)]
    [EndpointSummary("Solicita exámenes de laboratorio (HU07) – permiso hce.recetas_examenes")]
    [ProducesResponseType<RegistroCreado>(StatusCodes.Status201Created)]
    public async Task<ActionResult<RegistroCreado>> SolicitarExamenes([FromServices] SolicitarExamenesCasoUso casoUso,
        Guid atencionId, OrdenSolicitud solicitud, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created,
            new RegistroCreado(await casoUso.EjecutarAsync(atencionId, User.Medico(), solicitud.CodigosExamen, ct)));
}
