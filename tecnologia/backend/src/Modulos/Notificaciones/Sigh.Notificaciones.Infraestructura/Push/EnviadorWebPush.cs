using System.Net;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sigh.Notificaciones.Dominio.Contratos;
using Sigh.Notificaciones.Dominio.Entidades;

namespace Sigh.Notificaciones.Infraestructura.Push;

/// <summary>Sección WebPush. Las claves VAPID llegan solo por variables de entorno (ADR-012, ADR-013).</summary>
public sealed class OpcionesWebPush
{
    public string PublicKey { get; set; } = string.Empty;
    public string PrivateKey { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
}

/// <summary>Adapter del estándar Web Push. Una falla del servicio nunca sale de aquí (EQ-10).</summary>
internal sealed class EnviadorWebPush(HttpClient http, IOptions<OpcionesWebPush> opciones, ILogger<EnviadorWebPush> logger) : IEnviadorPush
{
    private const int SegundosVigencia = 3600;

    public string? ClavePublica =>
        opciones.Value is { PublicKey.Length: > 0, PrivateKey.Length: > 0, Subject.Length: > 0 } o ? o.PublicKey : null;

    public async Task<ResultadoPush> EnviarAsync(Suscripcion suscripcion, string contenido, CancellationToken ct = default)
    {
        try
        {
            var o = opciones.Value;
            using var vapid = new VapidAuthentication(o.PublicKey, o.PrivateKey) { Subject = o.Subject };
            var destino = new PushSubscription { Endpoint = suscripcion.Endpoint };
            destino.SetKey(PushEncryptionKeyName.P256DH, suscripcion.ClaveP256dh);
            destino.SetKey(PushEncryptionKeyName.Auth, suscripcion.ClaveAuth);
            var cliente = new PushServiceClient(http) { AutoRetryAfter = false };
            await cliente.RequestPushMessageDeliveryAsync(destino,
                new PushMessage(contenido) { Urgency = PushMessageUrgency.High, TimeToLive = SegundosVigencia }, vapid, ct);
            return ResultadoPush.Entregado;
        }
        catch (PushServiceClientException e) when (e.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
        {
            return ResultadoPush.SuscripcionVencida;
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning("No se pudo entregar una notificación push: {Motivo}",
                e is PushServiceClientException p ? $"HTTP {(int)p.StatusCode}" : e.GetType().Name);
            return ResultadoPush.Fallido;
        }
    }
}
