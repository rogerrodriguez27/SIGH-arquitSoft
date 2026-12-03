using Sigh.Admision.Aplicacion.Publico;
using Sigh.Admision.Dominio.Contratos;
using Sigh.Admision.Dominio.Entidades;
using Sigh.Compartido.Errores;
using Sigh.Compartido.Eventos;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Tiempo;

namespace Sigh.Admision.Aplicacion.Ingresos;

/// <summary>Registro del triaje y consulta de los triajes de un paciente (HU03, RF05, RF06).</summary>
public sealed class TriajeCasoUso(IRepositorioPacientes pacientes, IRepositorioIngresos ingresos,
    IBitacoraAdmision bitacora, IUnidadDeTrabajo unidad, IPublicadorEventos eventos, IReloj reloj)
{
    private const int MaximoTriajes = 10;

    public async Task RegistrarAsync(Guid ingresoId, SignosVitales signos, string motivo, Prioridad prioridad, Actor actor,
        CancellationToken ct = default)
    {
        var ingreso = await ingresos.ObtenerAsync(ingresoId, ct) ?? throw new RecursoNoEncontradoError("El ingreso no existe.");
        ingreso.RegistrarTriaje(actor.Id, actor.Nombre, signos, motivo, prioridad, reloj);
        await unidad.EjecutarEnTransaccionAsync(async () =>
        {
            await ingresos.ActualizarAsync(ingreso, ct);
            await bitacora.RegistrarAsync(actor, AccionesAdmision.RegistrarTriaje, ingreso.HistoriaId, ct);
            if (prioridad == Prioridad.I)
                await eventos.PublicarAsync(new PacientePrioridadUno(ingreso.Id), ct);
        }, ct);
    }

    public async Task<IReadOnlyList<TriajeDto>> ConsultarAsync(Guid pacienteId, Actor actor, CancellationToken ct = default)
    {
        var paciente = await pacientes.ObtenerAsync(pacienteId, ct) ?? throw new RecursoNoEncontradoError("El paciente no existe.");
        var lista = await ingresos.ObtenerConTriajeAsync(pacienteId, MaximoTriajes, ct);
        await unidad.EjecutarEnTransaccionAsync(
            () => bitacora.RegistrarAsync(actor, AccionesAdmision.ConsultarHistoria, paciente.HistoriaId, ct), ct);
        return [.. lista.Select(i => new TriajeDto(i.Id, i.Tipo, i.Triaje!.Prioridad, i.Triaje.Motivo, i.Triaje.Signos,
            i.Triaje.EnfermeroNombre, i.Triaje.RegistradoEn))];
    }
}
