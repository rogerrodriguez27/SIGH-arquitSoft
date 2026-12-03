using Sigh.Admision.Aplicacion;
using Sigh.Admision.Dominio.Contratos;
using Sigh.Administracion.Aplicacion.Publico;

namespace Sigh.Admision.Infraestructura.Auditoria;

/// <summary>Adapter: delega en el servicio de bitácora de Administración.</summary>
internal sealed class BitacoraAdmision(IServicioBitacora servicio) : IBitacoraAdmision
{
    public Task RegistrarAsync(Actor actor, string accion, Guid historiaId, CancellationToken ct = default) =>
        servicio.RegistrarAccesoAsync(new RegistroAcceso(actor.Id, actor.Rol, accion, historiaId, AccionesAdmision.Modulo), ct);
}
