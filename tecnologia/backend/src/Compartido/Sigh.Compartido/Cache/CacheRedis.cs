using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Sigh.Compartido.Cache;

/// <summary>Caché en Redis. Un fallo de Redis se registra en el log y la operación continúa (spec 002, D3).</summary>
public sealed class CacheRedis(IConnectionMultiplexer redis, ILogger<CacheRedis> logger) : ICacheCompartida
{
    public Task<string?> ObtenerAsync(string clave) =>
        IntentarAsync(async bd => (string?)await bd.StringGetAsync(clave));

    public Task GuardarAsync(string clave, string valor, TimeSpan duracion) =>
        IntentarAsync(async bd => await bd.StringSetAsync(clave, valor, duracion));

    public Task EliminarAsync(string clave) =>
        IntentarAsync(async bd => await bd.KeyDeleteAsync(clave));

    private async Task<T?> IntentarAsync<T>(Func<IDatabase, Task<T>> operacion)
    {
        // Sin conexión no se espera el tiempo límite: se sigue de inmediato con la base de datos.
        if (!redis.IsConnected)
            return default;
        try
        {
            return await operacion(redis.GetDatabase());
        }
        catch (Exception e) when (e is RedisException or TimeoutException)
        {
            logger.LogWarning("Redis no respondió ({Tipo}); se continúa sin caché.", e.GetType().Name);
            return default;
        }
    }
}
