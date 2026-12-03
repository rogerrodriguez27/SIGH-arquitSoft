using Sigh.Admision.Dominio.Contratos;
using Sigh.Admision.Dominio.Entidades;
using Sigh.Compartido.Errores;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Tiempo;

namespace Sigh.Admision.Aplicacion.Ingresos;

/// <summary>Ingreso, retiro y paso a la atención médica (HU02, RF04).</summary>
public sealed class GestionarIngresosCasoUso(IRepositorioPacientes pacientes, IRepositorioIngresos ingresos,
    IBitacoraAdmision bitacora, IUnidadDeTrabajo unidad, IReloj reloj)
{
    public async Task<IngresoDto> RegistrarAsync(Guid pacienteId, TipoIngreso tipo, Actor actor, CancellationToken ct = default)
    {
        var paciente = await pacientes.ObtenerAsync(pacienteId, ct) ?? throw new RecursoNoEncontradoError("El paciente no existe.");
        var ingreso = Ingreso.Registrar(paciente, tipo, actor.Id, reloj);
        await unidad.EjecutarEnTransaccionAsync(async () =>
        {
            await ingresos.AgregarAsync(ingreso, ct);
            await bitacora.RegistrarAsync(actor, AccionesAdmision.RegistrarIngreso, ingreso.HistoriaId, ct);
        }, ct);
        return IngresoDto.Desde(ingreso, paciente);
    }

    public async Task RetirarAsync(Guid ingresoId, Actor actor, CancellationToken ct = default)
    {
        var ingreso = await ObtenerAsync(ingresoId, ct);
        ingreso.Retirar(actor.Id, reloj);
        await ingresos.ActualizarAsync(ingreso, ct);
    }

    /// <summary>El médico toma al paciente de la cola. Devuelve el paciente para abrir su historia.</summary>
    public async Task<Guid> AtenderAsync(Guid ingresoId, Actor actor, CancellationToken ct = default)
    {
        var ingreso = await ObtenerAsync(ingresoId, ct);
        ingreso.Atender(actor.Id, reloj);
        await ingresos.ActualizarAsync(ingreso, ct);
        return ingreso.PacienteId;
    }

    public async Task<IReadOnlyList<IngresoDto>> ListarAsync(EstadoIngreso estado, CancellationToken ct = default)
    {
        var lista = await ingresos.ObtenerPorEstadoAsync(estado, ct);
        var porId = (await pacientes.ObtenerVariosAsync([.. lista.Select(i => i.PacienteId).Distinct()], ct)).ToDictionary(p => p.Id);
        return [.. lista.Select(i => IngresoDto.Desde(i, porId[i.PacienteId]))];
    }

    private async Task<Ingreso> ObtenerAsync(Guid id, CancellationToken ct) =>
        await ingresos.ObtenerAsync(id, ct) ?? throw new RecursoNoEncontradoError("El ingreso no existe.");
}
