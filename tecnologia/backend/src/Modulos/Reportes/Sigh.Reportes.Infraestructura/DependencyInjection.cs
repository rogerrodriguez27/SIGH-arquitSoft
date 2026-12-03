using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using Sigh.Compartido.Persistencia;
using Sigh.Reportes.Aplicacion;
using Sigh.Reportes.Dominio.Contratos;
using Sigh.Reportes.Infraestructura.Datamart;
using Sigh.Reportes.Infraestructura.Persistencia;

namespace Sigh.Reportes.Infraestructura;

/// <summary>Registro del módulo Reportes y Alertas. Es el único que consulta el datamart (C4 nivel 3).</summary>
public static class DependencyInjection
{
    public static IServiceCollection AgregarModuloReportes(this IServiceCollection services)
    {
        services.AddDbContext<ReportesDbContext>((sp, opciones) =>
            opciones.UseNpgsql(sp.GetRequiredService<ConexionOltp>().Conexion, ConfigurarNpgsql));
        services.AddScoped<IRepositorioRevisiones, RepositorioRevisionesEfCore>();
        services.AddSingleton<IConsultasDatamart, ConsultasDatamartPostgres>();
        services.AddScoped<ReportesCasoUso>();
        services.AddScoped<AlertasCasoUso>();
        return services;
    }

    internal static void ConfigurarNpgsql(NpgsqlDbContextOptionsBuilder npgsql) =>
        npgsql.MigrationsHistoryTable("historial_migraciones", ReportesDbContext.Esquema);
}
