using Sigh.Admision.Aplicacion.Publico;
using Sigh.Compartido.Eventos;
using Sigh.Compartido.Persistencia;
using Sigh.Hce.Aplicacion.Fachada;
using Sigh.Laboratorio.Aplicacion.Publico;

namespace Sigh.Laboratorio.Aplicacion;

public sealed record OrdenPendienteDto(Guid Id, string Paciente, string NumeroHistoria, string Medico, DateTimeOffset EmitidaEn);

public sealed record OrdenDto(Guid Id, string Paciente, string? Documento, string NumeroHistoria, string Medico,
    DateTimeOffset EmitidaEn, bool Atendida, IReadOnlyList<ExamenParaLaboratorio> Examenes);

/// <summary>
/// Órdenes pendientes y registro de resultados (HU10, RF15). Los resultados pertenecen a la historia, por eso
/// el módulo no tiene tablas propias y usa solo la fachada de la HCE (spec 005, D1).
/// </summary>
public sealed class OrdenesCasoUso(IHceFachada hce, IPacientesFachada pacientes, IUnidadDeTrabajo unidad, IPublicadorEventos eventos)
{
    public async Task<IReadOnlyList<OrdenPendienteDto>> ListarPendientesAsync(CancellationToken ct = default)
    {
        var lista = await hce.ObtenerOrdenesPendientesAsync(ct);
        var porId = await pacientes.ObtenerAsync([.. lista.Select(o => o.PacienteId).Distinct()], ct);
        return [.. lista.Select(o => new OrdenPendienteDto(o.Id, porId.GetValueOrDefault(o.PacienteId)?.NombreCompleto ?? string.Empty,
            o.NumeroHistoria, o.Medico, o.EmitidaEn))];
    }

    public async Task<OrdenDto> ConsultarAsync(Guid ordenId, Guid usuarioId, CancellationToken ct = default)
    {
        OrdenParaLaboratorio orden = null!;
        await unidad.EjecutarEnTransaccionAsync(async () => orden = await hce.ObtenerOrdenAsync(ordenId, Actor(usuarioId), ct), ct);
        var paciente = (await pacientes.ObtenerAsync([orden.PacienteId], ct)).GetValueOrDefault(orden.PacienteId);
        return new OrdenDto(orden.Id, paciente?.NombreCompleto ?? string.Empty, paciente?.NumeroDocumento, orden.NumeroHistoria,
            orden.Medico, orden.EmitidaEn, orden.Atendida, orden.Examenes);
    }

    /// <summary>Los resultados y el aviso al médico tratante se confirman juntos.</summary>
    public Task RegistrarResultadosAsync(Guid ordenId, IReadOnlyCollection<ResultadoParaHce> resultados, Guid usuarioId, CancellationToken ct = default) =>
        unidad.EjecutarEnTransaccionAsync(async () =>
        {
            var orden = await hce.VincularResultadosAsync(ordenId, resultados, Actor(usuarioId), ct);
            await eventos.PublicarAsync(new ResultadoLaboratorioRegistrado(ordenId, orden.MedicoId, orden.PacienteId), ct);
        }, ct);

    private static ActorHce Actor(Guid usuarioId) => new(usuarioId, "PersonalLaboratorio", "Laboratorio");
}
