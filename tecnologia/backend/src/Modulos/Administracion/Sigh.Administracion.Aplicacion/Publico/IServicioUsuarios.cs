namespace Sigh.Administracion.Aplicacion.Publico;

/// <summary>Usuarios activos para decidir a quién avisar (spec 006, D3). No expone datos personales.</summary>
public interface IServicioUsuarios
{
    Task<IReadOnlyCollection<Guid>> ObtenerActivosPorRolAsync(string rol, CancellationToken ct = default);

    Task<bool> EstaActivoAsync(Guid usuarioId, CancellationToken ct = default);
}
