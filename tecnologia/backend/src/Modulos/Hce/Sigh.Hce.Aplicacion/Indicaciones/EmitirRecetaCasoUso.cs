using Sigh.Compartido.Errores;
using Sigh.Compartido.Eventos;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Tiempo;
using Sigh.Hce.Aplicacion.Fachada;
using Sigh.Hce.Dominio.Contratos;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Aplicacion.Indicaciones;

public sealed record ItemRecetaComando(string CodigoMedicamento, string Dosis, string Frecuencia, int DuracionDias, int Cantidad);

/// <summary>Emite una receta electrónica desde una atención firmada del médico (HU06, RF10).</summary>
public sealed class EmitirRecetaCasoUso(IRepositorioHistorias historias, IRepositorioIndicaciones indicaciones,
    ICatalogoMedicamentos medicamentos, IBitacoraAuditoria bitacora, IUnidadDeTrabajo unidad, IPublicadorEventos eventos,
    IReloj reloj)
{
    public async Task<Guid> EjecutarAsync(Guid atencionId, Profesional medico, IReadOnlyList<ItemRecetaComando> items,
        CancellationToken ct = default)
    {
        var atencion = await historias.ObtenerAtencionDelAutorAsync(bitacora, atencionId, medico, AccionesHce.EmitirReceta, ct);

        var indicados = new List<ItemReceta>();
        foreach (var item in items)
        {
            var medicamento = await medicamentos.BuscarAsync(item.CodigoMedicamento, ct)
                ?? throw new ReglaNegocioError($"El medicamento '{item.CodigoMedicamento}' no está disponible en el catálogo.");
            indicados.Add(new ItemReceta(medicamento.Codigo, medicamento.Descripcion, item.Dosis, item.Frecuencia,
                item.DuracionDias, item.Cantidad));
        }
        var receta = Receta.Emitir(atencion, medico, indicados, reloj);

        await unidad.EjecutarEnTransaccionAsync(async () =>
        {
            await indicaciones.AgregarAsync(receta, ct);
            await bitacora.RegistrarAccesoAsync(medico.Id, AccionesHce.RolMedico, AccionesHce.EmitirReceta,
                atencion.HistoriaClinicaId, ct: ct);
            await eventos.PublicarAsync(new RecetaEmitida(receta.Id), ct);
        }, ct);
        return receta.Id;
    }
}

internal static class AtencionDelAutor
{
    /// <summary>Si no es el autor, el intento queda en la bitácora como denegado (RN-06) y se rechaza.</summary>
    public static async Task<Atencion> ObtenerAtencionDelAutorAsync(this IRepositorioHistorias historias,
        IBitacoraAuditoria bitacora, Guid atencionId, Profesional medico, string accion, CancellationToken ct)
    {
        var atencion = await historias.ObtenerAtencionAsync(atencionId, ct)
            ?? throw new RecursoNoEncontradoError("La atención no existe.");
        if (atencion.MedicoId == medico.Id)
            return atencion;

        await bitacora.RegistrarIntentoDenegadoAsync(medico.Id, AccionesHce.RolMedico, accion, atencion.HistoriaClinicaId, ct);
        throw new ReglaNegocioError("Solo el médico que registró la atención puede emitir recetas u órdenes desde ella.");
    }
}
