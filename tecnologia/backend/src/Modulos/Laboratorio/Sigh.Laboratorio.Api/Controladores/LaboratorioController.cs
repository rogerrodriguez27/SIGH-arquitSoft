using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sigh.Hce.Aplicacion.Fachada;
using Sigh.Laboratorio.Aplicacion;

namespace Sigh.Laboratorio.Api.Controladores;

public sealed record ResultadoSolicitud([Required, MaxLength(20)] string CodigoExamen, [Required, MaxLength(500)] string Valor,
    [MaxLength(1000)] string? Observacion);

public sealed record ResultadosSolicitud([Required, MinLength(1), MaxLength(20)] List<ResultadoSolicitud> Resultados);

/// <summary>Órdenes de laboratorio y sus resultados (HU10, RF15).</summary>
[ApiController]
[Route("api/v1/laboratorio/ordenes")]
[Tags("Laboratorio")]
[Authorize(Policy = "laboratorio.resultados")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
public sealed class LaboratorioController(OrdenesCasoUso ordenes) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Órdenes pendientes – permiso laboratorio.resultados")]
    [ProducesResponseType<IReadOnlyList<OrdenPendienteDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrdenPendienteDto>>> Listar(CancellationToken ct) => Ok(await ordenes.ListarPendientesAsync(ct));

    [HttpGet("{ordenId:guid}")]
    [EndpointSummary("Detalle de una orden; queda en la bitácora – permiso laboratorio.resultados")]
    [ProducesResponseType<OrdenDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<OrdenDto>> Consultar(Guid ordenId, CancellationToken ct) =>
        Ok(await ordenes.ConsultarAsync(ordenId, UsuarioId(), ct));

    [HttpPost("{ordenId:guid}/resultados")]
    [EndpointSummary("Registra un resultado por examen y los vincula a la historia (RF15) – permiso laboratorio.resultados")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<IActionResult> Registrar(Guid ordenId, ResultadosSolicitud solicitud, CancellationToken ct)
    {
        await ordenes.RegistrarResultadosAsync(ordenId,
            [.. solicitud.Resultados.Select(r => new ResultadoParaHce(r.CodigoExamen, r.Valor, r.Observacion))], UsuarioId(), ct);
        return NoContent();
    }

    private Guid UsuarioId() => Guid.Parse(User.FindFirst("sub")!.Value);
}
