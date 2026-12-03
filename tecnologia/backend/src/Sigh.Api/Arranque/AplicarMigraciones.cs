using Microsoft.EntityFrameworkCore;
using Sigh.Administracion.Infraestructura.Persistencia;
using Sigh.Admision.Infraestructura.Persistencia;
using Sigh.Farmacia.Infraestructura.Persistencia;
using Sigh.Hce.Infraestructura.Persistencia;
using Sigh.Notificaciones.Infraestructura.Persistencia;
using Sigh.Reportes.Infraestructura.Persistencia;

namespace Sigh.Api.Arranque;

/// <summary>Aplica las migraciones pendientes de cada módulo al arrancar.</summary>
public static class AplicarMigraciones
{
    public static async Task AplicarMigracionesAsync(this WebApplication app)
    {
        await using var ambito = app.Services.CreateAsyncScope();
        await ambito.ServiceProvider.GetRequiredService<AdministracionDbContext>().Database.MigrateAsync();
        await ambito.ServiceProvider.GetRequiredService<HceDbContext>().Database.MigrateAsync();
        await ambito.ServiceProvider.GetRequiredService<AdmisionDbContext>().Database.MigrateAsync();
        await ambito.ServiceProvider.GetRequiredService<FarmaciaDbContext>().Database.MigrateAsync();
        await ambito.ServiceProvider.GetRequiredService<NotificacionesDbContext>().Database.MigrateAsync();
        await ambito.ServiceProvider.GetRequiredService<ReportesDbContext>().Database.MigrateAsync();
    }
}
