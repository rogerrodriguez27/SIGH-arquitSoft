using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using Sigh.Admision.Aplicacion.Publico;
using Sigh.Compartido.Eventos;
using Sigh.Compartido.Persistencia;
using Sigh.Farmacia.Aplicacion.Publico;
using Sigh.Hce.Aplicacion.Fachada;
using Sigh.Laboratorio.Aplicacion.Publico;
using Sigh.Notificaciones.Aplicacion;
using Sigh.Notificaciones.Dominio.Contratos;
using Sigh.Notificaciones.Infraestructura.Persistencia;
using Sigh.Notificaciones.Infraestructura.Push;

namespace Sigh.Notificaciones.Infraestructura;

/// <summary>Registro del módulo Notificaciones. Es el único que conoce Web Push (principio VIII).</summary>
public static class DependencyInjection
{
    public static IServiceCollection AgregarModuloNotificaciones(this IServiceCollection services, IConfiguration configuracion)
    {
        services.AddDbContext<NotificacionesDbContext>((sp, opciones) =>
            opciones.UseNpgsql(sp.GetRequiredService<ConexionOltp>().Conexion, ConfigurarNpgsql));
        services.AddScoped<IRepositorioNotificaciones, RepositorioNotificacionesEfCore>();
        services.AddScoped<IRepositorioSuscripciones, RepositorioSuscripcionesEfCore>();
        services.AddScoped<IDirectorioUsuarios, DirectorioUsuariosAdministracion>();
        services.AddScoped<BandejaCasoUso>();
        services.AddScoped<EnviarPendientesCasoUso>();

        // Observer (ADR-014): los módulos publican sin conocer a este receptor.
        services.AddScoped<ManejadorEventos>();
        AgregarReceptor<PacientePrioridadUno>(services);
        AgregarReceptor<OrdenLaboratorioEmitida>(services);
        AgregarReceptor<ResultadoLaboratorioRegistrado>(services);
        AgregarReceptor<RecetaEmitida>(services);
        AgregarReceptor<StockBajo>(services);
        AgregarReceptor<MedicamentoPorVencer>(services);
        AgregarReceptor<AlertaEpidemiologicaDetectada>(services);

        services.Configure<OpcionesWebPush>(configuracion.GetSection("WebPush"));
        services.AddHttpClient<IEnviadorPush, EnviadorWebPush>(http => http.Timeout = TimeSpan.FromSeconds(10))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
        if (configuracion.GetValue("Notificaciones:EnviarPush", true))
            services.AddHostedService<EnvioPush>();
        return services;
    }

    private static void AgregarReceptor<T>(IServiceCollection services) where T : IEventoDominio =>
        services.AddScoped(sp => (IManejadorEvento<T>)(object)sp.GetRequiredService<ManejadorEventos>());

    internal static void ConfigurarNpgsql(NpgsqlDbContextOptionsBuilder npgsql) =>
        npgsql.MigrationsHistoryTable("historial_migraciones", NotificacionesDbContext.Esquema);
}
