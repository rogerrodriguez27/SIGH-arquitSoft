using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sigh.Farmacia.Aplicacion.Dispensacion;

namespace Sigh.Farmacia.Api.Controladores;

/// <summary>Recetas pendientes y dispensación (HU09, RF14).</summary>
[ApiController]
[Route("api/v1/farmacia/recetas")]
[Tags("Farmacia")]
[Authorize(Policy = "farmacia.dispensar")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
public sealed class RecetasController(RecetasCasoUso recetas) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Recetas pendientes – permiso farmacia.dispensar")]
    [ProducesResponseType<IReadOnlyList<RecetaPendienteDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RecetaPendienteDto>>> Listar(CancellationToken ct) => Ok(await recetas.ListarPendientesAsync(ct));

    [HttpGet("{recetaId:guid}")]
    [EndpointSummary("Detalle de una receta; queda en la bitácora – permiso farmacia.dispensar")]
    [ProducesResponseType<RecetaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<RecetaDto>> Consultar(Guid recetaId, CancellationToken ct) =>
        Ok(await recetas.ConsultarAsync(recetaId, UsuarioId(), ct));

    [HttpPost("{recetaId:guid}/dispensar")]
    [EndpointSummary("Dispensa la receta y descuenta el stock (RF14) – permiso farmacia.dispensar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<IActionResult> Dispensar(Guid recetaId, CancellationToken ct)
    {
        await recetas.DispensarAsync(recetaId, UsuarioId(), ct);
        return NoContent();
    }

    private Guid UsuarioId() => Guid.Parse(User.FindFirst("sub")!.Value);
}
