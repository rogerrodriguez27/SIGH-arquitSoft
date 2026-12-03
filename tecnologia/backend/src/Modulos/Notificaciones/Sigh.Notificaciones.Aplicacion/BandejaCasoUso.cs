using Sigh.Compartido.Errores;
using Sigh.Compartido.Tiempo;
using Sigh.Notificaciones.Dominio.Contratos;
using Sigh.Notificaciones.Dominio.Entidades;

namespace Sigh.Notificaciones.Aplicacion;

public sealed record NotificacionDto(Guid Id, TipoNotificacion Tipo, string Texto, string Enlace, DateTimeOffset CreadaEn, bool Leida);

/// <summary>Bandeja interna y suscripción del navegador (HU18, RF26, RF27).</summary>
public sealed class BandejaCasoUso(IRepositorioNotificaciones notificaciones, IRepositorioSuscripciones suscripciones, IReloj reloj)
{
    private const int Maximo = 100;
    private static readonly TimeSpan Antiguedad = TimeSpan.FromDays(30);

    public async Task<IReadOnlyList<NotificacionDto>> ListarAsync(Guid usuarioId, IReadOnlyCollection<string> roles, CancellationToken ct = default) =>
        [.. (await notificaciones.ObtenerBandejaAsync(usuarioId, roles, reloj.Ahora - Antiguedad, Maximo, ct))
            .Select(x => new NotificacionDto(x.Notificacion.Id, x.Notificacion.Tipo, x.Notificacion.Texto, x.Notificacion.Enlace,
                x.Notificacion.CreadaEn, x.Leida))];

    public async Task MarcarLeidaAsync(Guid id, Guid usuarioId, IReadOnlyCollection<string> roles, CancellationToken ct = default)
    {
        if (await notificaciones.ObtenerAsync(id, ct) is not { } notificacion || !notificacion.EsPara(usuarioId, roles))
            throw new RecursoNoEncontradoError("La notificación no existe.");
        await notificaciones.MarcarLeidaAsync(new Lectura(id, usuarioId, reloj.Ahora), ct);
    }

    public Task SuscribirAsync(Guid usuarioId, string endpoint, string p256dh, string auth, CancellationToken ct = default) =>
        suscripciones.GuardarAsync(new Suscripcion(usuarioId, endpoint, p256dh, auth, reloj), ct);

    public Task DarDeBajaAsync(Guid usuarioId, string endpoint, CancellationToken ct = default) =>
        suscripciones.EliminarAsync(endpoint, usuarioId, ct);
}
