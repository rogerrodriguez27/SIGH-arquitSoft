using Sigh.Admision.Aplicacion.Publico;
using Sigh.Compartido.Errores;
using Sigh.Compartido.Eventos;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Tiempo;
using Sigh.Farmacia.Aplicacion.Publico;
using Sigh.Farmacia.Dominio.Contratos;
using Sigh.Hce.Aplicacion.Fachada;

namespace Sigh.Farmacia.Aplicacion.Dispensacion;

public sealed record RecetaPendienteDto(Guid Id, string Paciente, string NumeroHistoria, string Medico, DateTimeOffset EmitidaEn);

public sealed record ItemRecetaDto(string CodigoMedicamento, string Descripcion, string Dosis, string Frecuencia,
    int DuracionDias, int Cantidad, int Stock);

public sealed record RecetaDto(Guid Id, string Paciente, string? Documento, string NumeroHistoria, string Medico,
    DateTimeOffset EmitidaEn, bool Dispensada, IReadOnlyList<ItemRecetaDto> Items);

/// <summary>Recetas pendientes y dispensación (HU09, RF14). Solo accede a la HCE por su fachada.</summary>
public sealed class RecetasCasoUso(IHceFachada hce, IPacientesFachada pacientes, IRepositorioInventario inventario,
    IUnidadDeTrabajo unidad, IPublicadorEventos eventos, IReloj reloj)
{
    private DateOnly Hoy => DateOnly.FromDateTime(reloj.Ahora.UtcDateTime);

    public async Task<IReadOnlyList<RecetaPendienteDto>> ListarPendientesAsync(CancellationToken ct = default)
    {
        var lista = await hce.ObtenerRecetasPendientesAsync(ct);
        var porId = await pacientes.ObtenerAsync([.. lista.Select(r => r.PacienteId).Distinct()], ct);
        return [.. lista.Select(r => new RecetaPendienteDto(r.Id, porId.GetValueOrDefault(r.PacienteId)?.NombreCompleto ?? string.Empty,
            r.NumeroHistoria, r.Medico, r.EmitidaEn))];
    }

    public async Task<RecetaDto> ConsultarAsync(Guid recetaId, Guid farmaceuticoId, CancellationToken ct = default)
    {
        RecetaParaFarmacia receta = null!;
        await unidad.EjecutarEnTransaccionAsync(async () => receta = await hce.ObtenerRecetaAsync(recetaId, Actor(farmaceuticoId), ct), ct);

        var paciente = (await pacientes.ObtenerAsync([receta.PacienteId], ct)).GetValueOrDefault(receta.PacienteId);
        var stock = (await inventario.ObtenerAsync([.. receta.Items.Select(i => i.CodigoMedicamento)], ct)).ToDictionary(m => m.Codigo, m => m.Stock(Hoy));
        return new RecetaDto(receta.Id, paciente?.NombreCompleto ?? string.Empty, paciente?.NumeroDocumento, receta.NumeroHistoria,
            receta.Medico, receta.EmitidaEn, receta.Dispensada, [.. receta.Items.Select(i => new ItemRecetaDto(i.CodigoMedicamento,
                i.Descripcion, i.Dosis, i.Frecuencia, i.DuracionDias, i.Cantidad, stock.GetValueOrDefault(i.CodigoMedicamento)))]);
    }

    /// <summary>El estado de la receta, el descuento del stock y los avisos se confirman juntos (FR-003).</summary>
    public Task DispensarAsync(Guid recetaId, Guid farmaceuticoId, CancellationToken ct = default) =>
        unidad.EjecutarEnTransaccionAsync(async () =>
        {
            var receta = await hce.MarcarRecetaDispensadaAsync(recetaId, Actor(farmaceuticoId), ct);
            var medicamentos = (await inventario.ObtenerAsync([.. receta.Items.Select(i => i.CodigoMedicamento)], ct)).ToDictionary(m => m.Codigo);
            var teniaStock = medicamentos.Values.Where(m => !m.StockBajo(Hoy)).Select(m => m.Codigo).ToHashSet();

            var salidas = receta.Items.SelectMany(i => medicamentos.TryGetValue(i.CodigoMedicamento, out var m)
                ? m.Descontar(i.Cantidad, Hoy)
                : throw new ReglaNegocioError($"Stock insuficiente de {i.Descripcion}: hay 0 y se necesitan {i.Cantidad}.")).ToList();
            await inventario.AgregarDispensacionAsync(new Dominio.Entidades.Dispensacion(recetaId, farmaceuticoId, salidas, reloj), ct);

            // Solo avisa al cruzar el mínimo, no en cada dispensación posterior.
            foreach (var m in medicamentos.Values.Where(m => m.StockBajo(Hoy) && teniaStock.Contains(m.Codigo)))
                await eventos.PublicarAsync(new StockBajo(m.Codigo), ct);
        }, ct);

    private static ActorHce Actor(Guid usuarioId) => new(usuarioId, "Farmaceutico", "Farmacia");
}
