using Sigh.Hce.Dominio.Contratos;

namespace Sigh.Hce.Aplicacion.Auditoria;

/// <summary>
/// Registra en la bitácora un acceso rechazado por falta de permiso (RN-06, EQ-04). Si el paciente o la
/// atención no existen, no hay historia que auditar y solo queda el evento general ACCESO_DENEGADO.
/// </summary>
public sealed class RegistrarRechazoCasoUso(IRepositorioHistorias historias, IBitacoraAuditoria bitacora)
{
    public async Task EjecutarAsync(Guid usuarioId, string rol, string accion, Guid? pacienteId, Guid? atencionId,
        CancellationToken ct = default)
    {
        Guid? historiaId = null;
        if (pacienteId is { } paciente)
            historiaId = (await historias.ObtenerPorPacienteAsync(paciente, ct))?.Id;
        else if (atencionId is { } atencion)
            historiaId = (await historias.ObtenerAtencionAsync(atencion, ct))?.HistoriaClinicaId;

        if (historiaId is { } historia)
            await bitacora.RegistrarIntentoDenegadoAsync(usuarioId, rol, accion, historia, ct);
    }
}
