using Sigh.Compartido.Errores;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Tiempo;
using Sigh.Hce.Dominio.Contratos;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Aplicacion.Fachada;

/// <summary>Implementación de <see cref="IHceFachada"/>, interna al módulo.</summary>
internal sealed class HceFachada(IRepositorioHistorias historias, IRepositorioIndicaciones indicaciones,
    IBitacoraAuditoria bitacora, IUnidadDeTrabajo unidad, IReloj reloj) : IHceFachada
{
    public async Task<HistoriaAbierta> AbrirHistoriaAsync(Guid pacienteId, ActorHce actor, CancellationToken ct = default)
    {
        ExigirTransaccion();
        var historia = await historias.ObtenerPorPacienteAsync(pacienteId, ct);
        if (historia is null)
        {
            historia = HistoriaClinica.Abrir(pacienteId, await historias.SiguienteCorrelativoAsync(ct), reloj);
            await historias.AgregarHistoriaAsync(historia, ct);
            await AuditarAsync(actor, AccionesHce.AbrirHistoria, historia.Id, ct);
        }
        return new HistoriaAbierta(historia.Id, historia.Numero);
    }

    public async Task<HistoriaAbierta?> ObtenerHistoriaAsync(Guid pacienteId, CancellationToken ct = default) =>
        await historias.ObtenerPorPacienteAsync(pacienteId, ct) is { } h ? new HistoriaAbierta(h.Id, h.Numero) : null;

    public async Task<IReadOnlyList<IndicacionPendiente>> ObtenerRecetasPendientesAsync(CancellationToken ct = default)
    {
        var recetas = await indicaciones.ObtenerRecetasPendientesAsync(ct);
        return await PendientesAsync(recetas.Select(r => (r.Id, r.HistoriaClinicaId, r.MedicoNombre, r.EmitidaEn)), ct);
    }

    public async Task<IReadOnlyList<IndicacionPendiente>> ObtenerOrdenesPendientesAsync(CancellationToken ct = default)
    {
        var ordenes = await indicaciones.ObtenerOrdenesPendientesAsync(ct);
        return await PendientesAsync(ordenes.Select(o => (o.Id, o.HistoriaClinicaId, o.MedicoNombre, o.EmitidaEn)), ct);
    }

    public async Task<RecetaParaFarmacia> ObtenerRecetaAsync(Guid recetaId, ActorHce actor, CancellationToken ct = default)
    {
        ExigirTransaccion();
        var receta = await RecetaAsync(recetaId, ct);
        await AuditarAsync(actor, AccionesHce.ConsultarReceta, receta.HistoriaClinicaId, ct);
        return await MapearAsync(receta, ct);
    }

    public async Task<RecetaParaFarmacia> MarcarRecetaDispensadaAsync(Guid recetaId, ActorHce actor, CancellationToken ct = default)
    {
        ExigirTransaccion();
        var receta = await RecetaAsync(recetaId, ct);
        receta.MarcarDispensada(actor.UsuarioId, reloj);
        await indicaciones.ActualizarAsync(receta, ct);
        await AuditarAsync(actor, AccionesHce.DispensarReceta, receta.HistoriaClinicaId, ct);
        return await MapearAsync(receta, ct);
    }

    public async Task<OrdenParaLaboratorio> ObtenerOrdenAsync(Guid ordenId, ActorHce actor, CancellationToken ct = default)
    {
        ExigirTransaccion();
        var orden = await OrdenAsync(ordenId, ct);
        await AuditarAsync(actor, AccionesHce.ConsultarOrden, orden.HistoriaClinicaId, ct);
        return await MapearAsync(orden, ct);
    }

    public async Task<OrdenParaLaboratorio> VincularResultadosAsync(Guid ordenId, IReadOnlyCollection<ResultadoParaHce> resultados,
        ActorHce actor, CancellationToken ct = default)
    {
        ExigirTransaccion();
        var orden = await OrdenAsync(ordenId, ct);
        orden.VincularResultados(actor.UsuarioId,
            [.. resultados.Select(r => new ResultadoExamen(r.CodigoExamen, r.Valor, r.Observacion))], reloj);
        await indicaciones.ActualizarAsync(orden, ct);
        await AuditarAsync(actor, AccionesHce.RegistrarResultado, orden.HistoriaClinicaId, ct);
        return await MapearAsync(orden, ct);
    }

    private void ExigirTransaccion()
    {
        if (!unidad.TransaccionActiva)
            throw new InvalidOperationException("Esta operación de la HCE exige una transacción de IUnidadDeTrabajo (FR-022).");
    }

    private Task AuditarAsync(ActorHce actor, string accion, Guid historiaId, CancellationToken ct) =>
        bitacora.RegistrarAccesoAsync(actor.UsuarioId, actor.Rol, accion, historiaId, actor.Modulo, ct);

    private async Task<Receta> RecetaAsync(Guid id, CancellationToken ct) =>
        await indicaciones.ObtenerRecetaAsync(id, ct) ?? throw new RecursoNoEncontradoError("La receta no existe.");

    private async Task<OrdenExamen> OrdenAsync(Guid id, CancellationToken ct) =>
        await indicaciones.ObtenerOrdenAsync(id, ct) ?? throw new RecursoNoEncontradoError("La orden no existe.");

    private async Task<HistoriaClinica> HistoriaAsync(Guid id, CancellationToken ct) =>
        (await historias.ObtenerVariasAsync([id], ct)).Single();

    private async Task<IReadOnlyList<IndicacionPendiente>> PendientesAsync(
        IEnumerable<(Guid Id, Guid HistoriaId, string Medico, DateTimeOffset EmitidaEn)> indicacionesPendientes, CancellationToken ct)
    {
        var lista = indicacionesPendientes.ToList();
        var porId = (await historias.ObtenerVariasAsync([.. lista.Select(i => i.HistoriaId).Distinct()], ct)).ToDictionary(h => h.Id);
        return [.. lista.Select(i => new IndicacionPendiente(i.Id, porId[i.HistoriaId].PacienteId,
            porId[i.HistoriaId].Numero, i.Medico, i.EmitidaEn))];
    }

    private async Task<RecetaParaFarmacia> MapearAsync(Receta r, CancellationToken ct)
    {
        var historia = await HistoriaAsync(r.HistoriaClinicaId, ct);
        return new RecetaParaFarmacia(r.Id, historia.PacienteId, historia.Numero, r.MedicoId, r.MedicoNombre, r.EmitidaEn,
            r.Estado == EstadoReceta.Dispensada,
            [.. r.Items.Select(i => new ItemParaFarmacia(i.CodigoMedicamento, i.Descripcion, i.Dosis, i.Frecuencia, i.DuracionDias, i.Cantidad))]);
    }

    private async Task<OrdenParaLaboratorio> MapearAsync(OrdenExamen o, CancellationToken ct)
    {
        var historia = await HistoriaAsync(o.HistoriaClinicaId, ct);
        return new OrdenParaLaboratorio(o.Id, historia.PacienteId, historia.Numero, o.MedicoId, o.MedicoNombre, o.EmitidaEn,
            o.Estado == EstadoOrden.Atendida,
            [.. o.Examenes.Select(e => new ExamenParaLaboratorio(e.CodigoExamen, e.Descripcion, e.Unidad, e.ValoresReferencia))]);
    }
}
