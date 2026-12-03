using Microsoft.EntityFrameworkCore;
using Sigh.Notificaciones.Dominio.Contratos;
using Sigh.Notificaciones.Dominio.Entidades;

namespace Sigh.Notificaciones.Infraestructura.Persistencia;

internal sealed class RepositorioNotificacionesEfCore(NotificacionesDbContext contexto) : IRepositorioNotificaciones
{
    /// <summary>Un aviso más antiguo ya no se envía por push (por ejemplo, tras configurar las claves): queda en la bandeja.</summary>
    private static readonly TimeSpan VigenciaPush = TimeSpan.FromHours(1);

    public Task AgregarAsync(Notificacion notificacion, CancellationToken ct = default)
    {
        contexto.Notificaciones.Add(notificacion);
        return contexto.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<(Notificacion Notificacion, bool Leida)>> ObtenerBandejaAsync(Guid usuarioId,
        IReadOnlyCollection<string> roles, DateTimeOffset desde, int maximo, CancellationToken ct = default)
    {
        var filas = await contexto.Notificaciones.AsNoTracking()
            .Where(n => n.CreadaEn >= desde && (n.UsuarioDestino == usuarioId || roles.Contains(n.RolDestino!)))
            .OrderByDescending(n => n.CreadaEn).Take(maximo)
            .Select(n => new { n, Leida = contexto.Lecturas.Any(l => l.NotificacionId == n.Id && l.UsuarioId == usuarioId) })
            .ToListAsync(ct);
        return [.. filas.Select(f => (f.n, f.Leida))];
    }

    public Task<Notificacion?> ObtenerAsync(Guid id, CancellationToken ct = default) =>
        contexto.Notificaciones.AsNoTracking().FirstOrDefaultAsync(n => n.Id == id, ct);

    public Task MarcarLeidaAsync(Lectura lectura, CancellationToken ct = default) =>
        contexto.Database.ExecuteSqlAsync($"""
            INSERT INTO notificaciones.lecturas (notificacion_id, usuario_id, leida_en)
            VALUES ({lectura.NotificacionId}, {lectura.UsuarioId}, {lectura.LeidaEn}) ON CONFLICT DO NOTHING
            """, ct);

    public async Task<IReadOnlyList<Notificacion>> TomarPendientesAsync(int maximo, DateTimeOffset ahora, CancellationToken ct = default) =>
        await contexto.Notificaciones.FromSql($"""
            UPDATE notificaciones.notificaciones SET push_procesada_en = {ahora}
            WHERE id IN (
                SELECT id FROM notificaciones.notificaciones
                WHERE push_procesada_en IS NULL AND creada_en >= {ahora - VigenciaPush}
                ORDER BY creada_en LIMIT {maximo} FOR UPDATE SKIP LOCKED)
            RETURNING *
            """).AsNoTracking().ToListAsync(ct);
}

internal sealed class RepositorioSuscripcionesEfCore(NotificacionesDbContext contexto) : IRepositorioSuscripciones
{
    public Task GuardarAsync(Suscripcion s, CancellationToken ct = default) =>
        contexto.Database.ExecuteSqlAsync($"""
            INSERT INTO notificaciones.suscripciones (id, usuario_id, endpoint, clave_p256dh, clave_auth, creada_en)
            VALUES ({s.Id}, {s.UsuarioId}, {s.Endpoint}, {s.ClaveP256dh}, {s.ClaveAuth}, {s.CreadaEn})
            ON CONFLICT (endpoint) DO UPDATE SET usuario_id = EXCLUDED.usuario_id, clave_p256dh = EXCLUDED.clave_p256dh,
                clave_auth = EXCLUDED.clave_auth, creada_en = EXCLUDED.creada_en
            """, ct);

    public Task EliminarAsync(string endpoint, Guid? usuarioId, CancellationToken ct = default) =>
        contexto.Suscripciones.Where(s => s.Endpoint == endpoint && (usuarioId == null || s.UsuarioId == usuarioId)).ExecuteDeleteAsync(ct);

    public async Task<IReadOnlyList<Suscripcion>> ObtenerDeUsuariosAsync(IReadOnlyCollection<Guid> usuarioIds, CancellationToken ct = default) =>
        await contexto.Suscripciones.AsNoTracking().Where(s => usuarioIds.Contains(s.UsuarioId)).ToListAsync(ct);
}
