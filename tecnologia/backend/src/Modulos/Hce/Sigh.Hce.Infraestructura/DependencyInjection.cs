using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using Sigh.Compartido.Cache;
using Sigh.Compartido.Persistencia;
using Sigh.Hce.Aplicacion.Fachada;
using Sigh.Hce.Dominio.Contratos;
using Sigh.Hce.Infraestructura.Auditoria;
using Sigh.Hce.Infraestructura.Catalogos;
using Sigh.Hce.Infraestructura.Persistencia;

namespace Sigh.Hce.Infraestructura;

/// <summary>
/// Registro de los adaptadores del módulo HCE (docs §6.5). La conexión, la unidad de trabajo, el reloj y
/// la caché son compartidos y los registra el módulo Administración.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AgregarModuloHce(this IServiceCollection services)
    {
        services.AddDbContext<HceDbContext>((sp, opciones) =>
            opciones.UseNpgsql(sp.GetRequiredService<ConexionOltp>().Conexion, ConfigurarNpgsql));
        services.AddScoped<IRepositorioHistorias, RepositorioHistoriasEfCore>();
        services.AddScoped<IRepositorioIndicaciones, RepositorioIndicacionesEfCore>();
        services.AddScoped<IBitacoraAuditoria, BitacoraAuditoriaAdministracion>();

        services.AddScoped<CatalogoCie10Administracion>();
        services.AddScoped<CatalogoMedicamentosAdministracion>();
        services.AddScoped<CatalogoExamenesAdministracion>();
        services.AddScoped<ICatalogoCie10>(sp => new CatalogoCie10EnCache(
            sp.GetRequiredService<CatalogoCie10Administracion>(), sp.GetRequiredService<ICacheCompartida>()));
        services.AddScoped<ICatalogoMedicamentos>(sp => new CatalogoMedicamentosEnCache(
            sp.GetRequiredService<CatalogoMedicamentosAdministracion>(), sp.GetRequiredService<ICacheCompartida>()));
        services.AddScoped<ICatalogoExamenes>(sp => new CatalogoExamenesEnCache(
            sp.GetRequiredService<CatalogoExamenesAdministracion>(), sp.GetRequiredService<ICacheCompartida>()));

        services.AddScoped<IHceFachada, HceFachada>();               // contrato para los demás módulos
        return services;
    }

    internal static void ConfigurarNpgsql(NpgsqlDbContextOptionsBuilder npgsql) =>
        npgsql.MigrationsHistoryTable("historial_migraciones", HceDbContext.Esquema);
}
