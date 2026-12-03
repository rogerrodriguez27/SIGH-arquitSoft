using System.Text.Json;
using Sigh.Compartido.Tiempo;
using Sigh.Notificaciones.Dominio.Contratos;

namespace Sigh.Notificaciones.Aplicacion;

/// <summary>
/// Envía por push los avisos pendientes, fuera de la operación clínica (EQ-10). Los destinatarios se calculan al
/// enviar: un usuario desactivado o que perdió el rol ya no recibe avisos (RF26).
/// </summary>
public sealed class EnviarPendientesCasoUso(IRepositorioNotificaciones notificaciones, IRepositorioSuscripciones suscripciones,
    IDirectorioUsuarios usuarios, IEnviadorPush enviador, IReloj reloj)
{
    private const int MaximoPorVuelta = 20;

    /// <returns>Cantidad de avisos procesados.</returns>
    public async Task<int> EjecutarAsync(CancellationToken ct = default)
    {
        if (enviador.ClavePublica is null)
            return 0;                                                 // los avisos siguen en la bandeja

        var pendientes = await notificaciones.TomarPendientesAsync(MaximoPorVuelta, reloj.Ahora, ct);
        foreach (var aviso in pendientes)
        {
            IReadOnlyCollection<Guid> destinatarios = aviso.UsuarioDestino is { } usuario
                ? await usuarios.EstaActivoAsync(usuario, ct) ? [usuario] : []
                : await usuarios.ObtenerActivosPorRolAsync(aviso.RolDestino!, ct);
            var navegadores = await suscripciones.ObtenerDeUsuariosAsync(destinatarios, ct);
            var contenido = JsonSerializer.Serialize(new { titulo = "SIGH", cuerpo = aviso.Texto, enlace = aviso.Enlace });

            var resultados = await Task.WhenAll(navegadores.Select(async s => (s.Endpoint, Resultado: await enviador.EnviarAsync(s, contenido, ct))));
            foreach (var (endpoint, _) in resultados.Where(r => r.Resultado == ResultadoPush.SuscripcionVencida))
                await suscripciones.EliminarAsync(endpoint, usuarioId: null, ct);
        }
        return pendientes.Count;
    }
}
