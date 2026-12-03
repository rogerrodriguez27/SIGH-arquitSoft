using System.Collections.Concurrent;
using Sigh.Notificaciones.Dominio.Contratos;
using Sigh.Notificaciones.Dominio.Entidades;

namespace Sigh.Notificaciones.Infraestructura.Persistencia;

/// <summary>Implementación en memoria para las pruebas (docs §6.5).</summary>
public sealed class RepositorioNotificacionesEnMemoria : IRepositorioNotificaciones, IRepositorioSuscripciones
{
    private readonly ConcurrentDictionary<(Guid, Guid), Lectura> _lecturas = new();
    private readonly ConcurrentDictionary<string, Suscripcion> _suscripciones = new();
    private readonly ConcurrentQueue<Notificacion> _pendientes = new();

    public ConcurrentQueue<Notificacion> Notificaciones { get; } = new();

    public Task AgregarAsync(Notificacion notificacion, CancellationToken ct = default)
    {
        Notificaciones.Enqueue(notificacion);
        _pendientes.Enqueue(notificacion);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<(Notificacion Notificacion, bool Leida)>> ObtenerBandejaAsync(Guid usuarioId, IReadOnlyCollection<string> roles,
        DateTimeOffset desde, int maximo, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<(Notificacion, bool)>>([.. Notificaciones.Where(n => n.CreadaEn >= desde && n.EsPara(usuarioId, roles))
            .OrderByDescending(n => n.CreadaEn).Take(maximo).Select(n => (n, _lecturas.ContainsKey((n.Id, usuarioId))))]);

    public Task<Notificacion?> ObtenerAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Notificaciones.FirstOrDefault(n => n.Id == id));

    public Task MarcarLeidaAsync(Lectura lectura, CancellationToken ct = default)
    {
        _lecturas[(lectura.NotificacionId, lectura.UsuarioId)] = lectura;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Notificacion>> TomarPendientesAsync(int maximo, DateTimeOffset ahora, CancellationToken ct = default)
    {
        var tomadas = new List<Notificacion>();
        while (tomadas.Count < maximo && _pendientes.TryDequeue(out var n))
            tomadas.Add(n);
        return Task.FromResult<IReadOnlyList<Notificacion>>(tomadas);
    }

    public Task GuardarAsync(Suscripcion suscripcion, CancellationToken ct = default)
    {
        _suscripciones[suscripcion.Endpoint] = suscripcion;
        return Task.CompletedTask;
    }

    public Task EliminarAsync(string endpoint, Guid? usuarioId, CancellationToken ct = default)
    {
        if (_suscripciones.TryGetValue(endpoint, out var s) && (usuarioId is null || s.UsuarioId == usuarioId))
            _suscripciones.TryRemove(endpoint, out _);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Suscripcion>> ObtenerDeUsuariosAsync(IReadOnlyCollection<Guid> usuarioIds, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Suscripcion>>([.. _suscripciones.Values.Where(s => usuarioIds.Contains(s.UsuarioId))]);
}
