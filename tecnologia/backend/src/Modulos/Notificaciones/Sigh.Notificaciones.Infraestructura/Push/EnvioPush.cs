using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Sigh.Notificaciones.Aplicacion;

namespace Sigh.Notificaciones.Infraestructura.Push;

/// <summary>Envía los avisos pendientes cada 2 segundos, en segundo plano (EQ-10: 10 s o menos desde el evento).</summary>
internal sealed class EnvioPush(IServiceScopeFactory ambitos, ILogger<EnvioPush> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var temporizador = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while (await temporizador.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var ambito = ambitos.CreateAsyncScope();
                await ambito.ServiceProvider.GetRequiredService<EnviarPendientesCasoUso>().EjecutarAsync(stoppingToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogWarning(e, "Falló una vuelta del envío de notificaciones push");
            }
        }
    }
}
