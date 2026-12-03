using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sigh.Farmacia.Aplicacion.Inventario;

namespace Sigh.Farmacia.Api.Controladores;

public sealed record LoteSolicitud([Required, MaxLength(20)] string CodigoMedicamento, [Required, MaxLength(40)] string Numero,
    [Required] DateOnly? Vencimiento, [Range(1, 1_000_000)] int Cantidad);

public sealed record StockMinimoSolicitud([Range(0, 100_000)] int StockMinimo);

/// <summary>Inventario de medicamentos (HU08, RF12, RF13).</summary>
[ApiController]
[Route("api/v1/farmacia/inventario")]
[Tags("Farmacia")]
[Authorize(Policy = "farmacia.inventario")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
public sealed class InventarioController(InventarioCasoUso inventario) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Stock, mínimos y lotes, con avisos de stock bajo y vencimiento – permiso farmacia.inventario")]
    [ProducesResponseType<IReadOnlyList<MedicamentoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MedicamentoDto>>> Listar(CancellationToken ct) => Ok(await inventario.ListarAsync(ct));

    [HttpPost("lotes")]
    [EndpointSummary("Registra el ingreso de un lote (RF12) – permiso farmacia.inventario")]
    [ProducesResponseType<MedicamentoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<ActionResult<MedicamentoDto>> RegistrarLote(LoteSolicitud s, CancellationToken ct) =>
        Created("/api/v1/farmacia/inventario", await inventario.RegistrarLoteAsync(s.CodigoMedicamento, s.Numero, s.Vencimiento!.Value,
            s.Cantidad, Guid.Parse(User.FindFirst("sub")!.Value), ct));

    [HttpPut("{codigo}/stock-minimo")]
    [EndpointSummary("Cambia el stock mínimo – permiso farmacia.inventario")]
    [ProducesResponseType<MedicamentoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<MedicamentoDto>> CambiarStockMinimo(string codigo, StockMinimoSolicitud solicitud, CancellationToken ct) =>
        Ok(await inventario.CambiarStockMinimoAsync(codigo, solicitud.StockMinimo, ct));
}
