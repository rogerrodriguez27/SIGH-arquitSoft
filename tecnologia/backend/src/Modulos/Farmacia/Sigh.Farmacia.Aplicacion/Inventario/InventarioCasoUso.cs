using Sigh.Compartido.Errores;
using Sigh.Compartido.Eventos;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Tiempo;
using Sigh.Farmacia.Aplicacion.Publico;
using Sigh.Farmacia.Dominio.Contratos;
using Sigh.Farmacia.Dominio.Entidades;

namespace Sigh.Farmacia.Aplicacion.Inventario;

public sealed record LoteDto(Guid Id, string Numero, DateOnly Vencimiento, int Disponible, bool Vencido, bool PorVencer);

public sealed record MedicamentoDto(string Codigo, string Descripcion, int Stock, int StockMinimo, bool StockBajo, IReadOnlyList<LoteDto> Lotes)
{
    internal static MedicamentoDto Desde(MedicamentoInventario m, DateOnly hoy) => new(m.Codigo, m.Descripcion, m.Stock(hoy),
        m.StockMinimo, m.StockBajo(hoy), [.. m.Lotes.Where(l => l.Disponible > 0).OrderBy(l => l.Vencimiento)
            .Select(l => new LoteDto(l.Id, l.Numero, l.Vencimiento, l.Disponible, !l.Vigente(hoy), l.PorVencer(hoy)))]);
}

/// <summary>Inventario de medicamentos: lotes, stock, mínimos y vencimientos (HU08, RF12, RF13).</summary>
public sealed class InventarioCasoUso(IRepositorioInventario inventario, ICatalogoMedicamentos catalogo,
    IUnidadDeTrabajo unidad, IPublicadorEventos eventos, IReloj reloj)
{
    private DateOnly Hoy => DateOnly.FromDateTime(reloj.Ahora.UtcDateTime);

    public async Task<IReadOnlyList<MedicamentoDto>> ListarAsync(CancellationToken ct = default) =>
        [.. (await inventario.ListarAsync(ct)).Select(m => MedicamentoDto.Desde(m, Hoy))];

    public async Task<MedicamentoDto> RegistrarLoteAsync(string codigo, string numero, DateOnly vencimiento, int cantidad,
        Guid usuarioId, CancellationToken ct = default)
    {
        var elemento = await catalogo.BuscarAsync(codigo, ct)
            ?? throw new ReglaNegocioError($"El medicamento '{codigo}' no está disponible en el catálogo.");
        var existente = (await inventario.ObtenerAsync([elemento.Codigo], ct)).SingleOrDefault();
        var medicamento = existente ?? new MedicamentoInventario(elemento.Codigo, elemento.Descripcion);
        medicamento.RegistrarLote(numero, vencimiento, cantidad, usuarioId, reloj);

        if (existente is null)
            await inventario.AgregarMedicamentoAsync(medicamento, ct);
        else
            await inventario.GuardarAsync(ct);
        return MedicamentoDto.Desde(medicamento, Hoy);
    }

    public async Task<MedicamentoDto> CambiarStockMinimoAsync(string codigo, int minimo, CancellationToken ct = default)
    {
        var medicamento = (await inventario.ObtenerAsync([codigo], ct)).SingleOrDefault()
            ?? throw new RecursoNoEncontradoError("El medicamento no está en el inventario.");
        medicamento.CambiarStockMinimo(minimo);
        await inventario.GuardarAsync(ct);
        return MedicamentoDto.Desde(medicamento, Hoy);
    }

    /// <summary>Avisa una sola vez por cada lote próximo a vencer (RF13). Devuelve los lotes avisados.</summary>
    public async Task<int> AvisarVencimientosAsync(CancellationToken ct = default)
    {
        var porVencer = (await inventario.ListarAsync(ct)).SelectMany(m => m.Lotes)
            .Where(l => l.AvisadoEn is null && l.PorVencer(Hoy)).ToList();
        if (porVencer.Count == 0)
            return 0;

        await unidad.EjecutarEnTransaccionAsync(async () =>
        {
            foreach (var lote in porVencer)
                lote.MarcarAvisado(reloj);
            await inventario.GuardarAsync(ct);
            foreach (var codigo in porVencer.Select(l => l.CodigoMedicamento).Distinct())
                await eventos.PublicarAsync(new MedicamentoPorVencer(codigo), ct);
        }, ct);
        return porVencer.Count;
    }
}
