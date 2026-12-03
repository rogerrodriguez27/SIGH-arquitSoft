using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Sigh.Farmacia.Aplicacion.Inventario;

namespace Sigh.Farmacia.Infraestructura;

/// <summary>Revisa los lotes por vencer al arrancar y cada 6 horas (RF13). Una falla no detiene la API.</summary>
internal sealed class RevisionVencimientos(IServiceScopeFactory ambitos, ILogger<RevisionVencimientos> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var temporizador = new PeriodicTimer(TimeSpan.FromHours(6));
        do
        {
            try
            {
                await using var ambito = ambitos.CreateAsyncScope();
                var avisados = await ambito.ServiceProvider.GetRequiredService<InventarioCasoUso>().AvisarVencimientosAsync(stoppingToken);
                logger.LogInformation("Revisión de vencimientos: {Lotes} lotes avisados", avisados);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogWarning(e, "No se pudo completar la revisión de vencimientos");
            }
        }
        while (await temporizador.WaitForNextTickAsync(stoppingToken));
    }
}
