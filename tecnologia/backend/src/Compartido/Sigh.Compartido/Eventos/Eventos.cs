namespace Sigh.Compartido.Eventos;

/// <summary>Hecho del negocio que otros módulos pueden escuchar. No lleva datos clínicos ni personales (principio VIII).</summary>
public interface IEventoDominio;

/// <summary>Receptor de un evento (patrón Observer, ADR-014).</summary>
public interface IManejadorEvento<in T> where T : IEventoDominio
{
    Task ManejarAsync(T evento, CancellationToken ct = default);
}

/// <summary>
/// Publica un evento sin conocer a sus receptores. Se llama dentro de la transacción de la operación, para
/// que el aviso y el registro clínico se confirmen juntos (spec 005, D2).
/// </summary>
public interface IPublicadorEventos
{
    Task PublicarAsync<T>(T evento, CancellationToken ct = default) where T : IEventoDominio;
}

/// <summary>Entrega el evento en memoria a los receptores registrados en la inyección de dependencias.</summary>
public sealed class PublicadorEventosEnMemoria(IServiceProvider servicios) : IPublicadorEventos
{
    public async Task PublicarAsync<T>(T evento, CancellationToken ct = default) where T : IEventoDominio
    {
        var receptores = (IEnumerable<IManejadorEvento<T>>?)servicios.GetService(typeof(IEnumerable<IManejadorEvento<T>>)) ?? [];
        foreach (var receptor in receptores)
            await receptor.ManejarAsync(evento, ct);
    }
}
