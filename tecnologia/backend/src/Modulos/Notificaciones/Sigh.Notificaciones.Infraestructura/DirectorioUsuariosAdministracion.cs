using Sigh.Administracion.Aplicacion.Publico;
using Sigh.Notificaciones.Dominio.Contratos;

namespace Sigh.Notificaciones.Infraestructura;

/// <summary>Adapter al servicio de usuarios de Administración.</summary>
internal sealed class DirectorioUsuariosAdministracion(IServicioUsuarios usuarios) : IDirectorioUsuarios
{
    public Task<IReadOnlyCollection<Guid>> ObtenerActivosPorRolAsync(string rol, CancellationToken ct = default) =>
        usuarios.ObtenerActivosPorRolAsync(rol, ct);

    public Task<bool> EstaActivoAsync(Guid usuarioId, CancellationToken ct = default) => usuarios.EstaActivoAsync(usuarioId, ct);
}
