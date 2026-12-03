using Sigh.Compartido.Errores;
using Sigh.Compartido.Tiempo;

namespace Sigh.Notificaciones.Dominio.Entidades;

/// <summary>Navegador de un usuario que aceptó las notificaciones push (HU18, RF26, RC20).</summary>
public sealed class Suscripcion
{
    /// <summary>Servicios push de Chrome y Edge, Firefox, Windows y Safari.</summary>
    private static readonly string[] Servicios =
        ["fcm.googleapis.com", ".push.services.mozilla.com", ".notify.windows.com", ".push.apple.com"];

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Endpoint { get; private set; } = string.Empty;
    public string ClaveP256dh { get; private set; } = string.Empty;
    public string ClaveAuth { get; private set; } = string.Empty;
    public DateTimeOffset CreadaEn { get; private set; }

    private Suscripcion() { }                                        // requerido por EF Core

    public Suscripcion(Guid usuarioId, string endpoint, string p256dh, string auth, IReloj reloj)
    {
        if (!EsServicioConocido(endpoint))
            throw new ReglaNegocioError("La dirección de la suscripción no pertenece a un servicio push conocido.");
        if (p256dh is not { Length: > 0 and <= 200 } || auth is not { Length: > 0 and <= 100 })
            throw new ReglaNegocioError("Las claves de la suscripción no son válidas.");
        (Id, UsuarioId, Endpoint, ClaveP256dh, ClaveAuth, CreadaEn) = (Guid.NewGuid(), usuarioId, endpoint, p256dh, auth, reloj.Ahora);
    }

    /// <summary>Evita que la API pueda usarse para llamar a servidores arbitrarios (FR-003).</summary>
    private static bool EsServicioConocido(string? endpoint) =>
        endpoint is { Length: <= 1000 } && Uri.TryCreate(endpoint, UriKind.Absolute, out var url)
        && url is { Scheme: "https", IsDefaultPort: true, UserInfo: "" }
        && Servicios.Any(s => s[0] == '.' ? url.Host.EndsWith(s, StringComparison.Ordinal) : url.Host == s);
}
