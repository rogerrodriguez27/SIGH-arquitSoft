namespace Sigh.Compartido.Cache;

/// <summary>Sin caché: se usa cuando no está configurada ConnectionStrings__Redis. El sistema funciona igual.</summary>
public sealed class CacheNula : ICacheCompartida
{
    public Task<string?> ObtenerAsync(string clave) => Task.FromResult<string?>(null);

    public Task GuardarAsync(string clave, string valor, TimeSpan duracion) => Task.CompletedTask;

    public Task EliminarAsync(string clave) => Task.CompletedTask;
}
