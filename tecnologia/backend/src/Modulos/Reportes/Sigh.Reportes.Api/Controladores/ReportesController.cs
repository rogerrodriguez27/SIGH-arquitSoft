using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sigh.Reportes.Aplicacion;
using Sigh.Reportes.Dominio.Contratos;
using Sigh.Reportes.Dominio.Entidades;

namespace Sigh.Reportes.Api.Controladores;

/// <summary>Filtros de los reportes, en la cadena de consulta.</summary>
public sealed class FiltroCasosSolicitud
{
    [Required] public DateOnly? Desde { get; init; }
    [Required] public DateOnly? Hasta { get; init; }
    public Periodo Periodo { get; init; } = Periodo.Semana;
    [MaxLength(20)] public string? Codigo { get; init; }
    [MaxLength(60)] public string? Distrito { get; init; }

    internal FiltroCasos AFiltro() => new(Desde!.Value, Hasta!.Value, Periodo, Codigo, string.IsNullOrWhiteSpace(Distrito) ? null : Distrito);
}

/// <summary>Reportes epidemiológicos (HU11, RF16). Solo datos agregados del datamart.</summary>
[ApiController]
[Route("api/v1/reportes/casos")]
[Tags("Reportes y alertas")]
[Authorize(Policy = "epidemiologia.reportes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
public sealed class ReportesController(ReportesCasoUso reportes) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Casos por diagnóstico, distrito y periodo (RF16) – permiso epidemiologia.reportes")]
    [ProducesResponseType<ReporteCasos>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ReporteCasos>> Consultar([FromQuery] FiltroCasosSolicitud filtro, CancellationToken ct) =>
        Ok(await reportes.ConsultarAsync(filtro.AFiltro(), ct));

    [HttpGet("exportar")]
    [EndpointSummary("El mismo reporte en CSV – permiso epidemiologia.reportes")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "text/csv")]
    public async Task<IActionResult> Exportar([FromQuery] FiltroCasosSolicitud filtro, CancellationToken ct) =>
        File(await reportes.ExportarAsync(filtro.AFiltro(), ct), "text/csv; charset=utf-8", "casos.csv");
}

public sealed record RevisionSolicitud([Required] EstadoAlerta? Estado, [MaxLength(1000)] string? Comentario);

/// <summary>Alertas epidemiológicas (HU12, RF19).</summary>
[ApiController]
[Route("api/v1/alertas")]
[Tags("Reportes y alertas")]
[Authorize(Policy = "epidemiologia.reportes")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
public sealed class AlertasController(AlertasCasoUso alertas) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Alertas con su estado y sus revisiones – permiso epidemiologia.reportes")]
    [ProducesResponseType<IReadOnlyList<AlertaDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AlertaDto>>> Listar(CancellationToken ct) => Ok(await alertas.ListarAsync(ct));

    [HttpPost("{alertaId:guid}/revisiones")]
    [EndpointSummary("Registra la revisión de una alerta (RF19) – permiso epidemiologia.reportes")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<IActionResult> Revisar(Guid alertaId, RevisionSolicitud solicitud, CancellationToken ct)
    {
        await alertas.RevisarAsync(alertaId, solicitud.Estado!.Value, solicitud.Comentario, Guid.Parse(User.FindFirst("sub")!.Value),
            User.FindFirst("name")?.Value ?? string.Empty, ct);
        return NoContent();
    }
}
