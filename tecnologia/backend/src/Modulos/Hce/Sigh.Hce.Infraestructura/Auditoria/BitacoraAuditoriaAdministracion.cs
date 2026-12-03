using Sigh.Administracion.Aplicacion.Publico;
using Sigh.Hce.Dominio.Contratos;

namespace Sigh.Hce.Infraestructura.Auditoria;

/// <summary>Adapter: delega en el servicio de bitácora de Administración (FR-018 de la spec 001).</summary>
internal sealed class BitacoraAuditoriaAdministracion(IServicioBitacora servicio) : IBitacoraAuditoria
{
    public Task RegistrarAccesoAsync(Guid usuarioId, string rol, string accion, Guid historiaId, string moduloOrigen = "Hce",
        CancellationToken ct = default) =>
        servicio.RegistrarAccesoAsync(new RegistroAcceso(usuarioId, rol, accion, historiaId, moduloOrigen), ct);

    public Task RegistrarIntentoDenegadoAsync(Guid usuarioId, string rol, string accion, Guid historiaId, CancellationToken ct = default) =>
        servicio.RegistrarIntentoDenegadoAsync(new RegistroAcceso(usuarioId, rol, accion, historiaId, "Hce"), ct);
}
