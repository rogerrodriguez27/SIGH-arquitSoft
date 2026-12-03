using Sigh.Notificaciones.Dominio.Entidades;

namespace Sigh.Notificaciones.Dominio.Contratos;

/// <summary>Puerto de la bandeja.</summary>
public interface IRepositorioNotificaciones
{
    Task AgregarAsync(Notificacion notificacion, CancellationToken ct = default);

    Task<IReadOnlyList<(Notificacion Notificacion, bool Leida)>> ObtenerBandejaAsync(Guid usuarioId, IReadOnlyCollection<string> roles,
        DateTimeOffset desde, int maximo, CancellationToken ct = default);

    Task<Notificacion?> ObtenerAsync(Guid id, CancellationToken ct = default);

    Task MarcarLeidaAsync(Lectura lectura, CancellationToken ct = default);

    /// <summary>Toma los avisos pendientes de push; cada uno se entrega a una sola instancia (plan, D2).</summary>
    Task<IReadOnlyList<Notificacion>> TomarPendientesAsync(int maximo, DateTimeOffset ahora, CancellationToken ct = default);
}

/// <summary>Puerto de las suscripciones de los navegadores.</summary>
public interface IRepositorioSuscripciones
{
    /// <summary>Si el navegador ya estaba suscrito con otro usuario, pasa a ser del actual.</summary>
    Task GuardarAsync(Suscripcion suscripcion, CancellationToken ct = default);

    Task EliminarAsync(string endpoint, Guid? usuarioId, CancellationToken ct = default);

    Task<IReadOnlyList<Suscripcion>> ObtenerDeUsuariosAsync(IReadOnlyCollection<Guid> usuarioIds, CancellationToken ct = default);
}

public enum ResultadoPush
{
    Entregado,
    SuscripcionVencida,
    Fallido,
}

/// <summary>Puerto del servicio Web Push (ADR-013). Nunca lanza un error por una falla del envío.</summary>
public interface IEnviadorPush
{
    /// <summary>Clave pública VAPID; null si el push no está configurado.</summary>
    string? ClavePublica { get; }

    Task<ResultadoPush> EnviarAsync(Suscripcion suscripcion, string contenido, CancellationToken ct = default);
}

/// <summary>Puerto de los usuarios activos de un rol, que pertenecen a Administración.</summary>
public interface IDirectorioUsuarios
{
    Task<IReadOnlyCollection<Guid>> ObtenerActivosPorRolAsync(string rol, CancellationToken ct = default);

    Task<bool> EstaActivoAsync(Guid usuarioId, CancellationToken ct = default);
}
