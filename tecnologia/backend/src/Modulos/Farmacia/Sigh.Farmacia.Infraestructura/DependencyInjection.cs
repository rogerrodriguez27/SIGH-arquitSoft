using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using Sigh.Compartido.Cache;
using Sigh.Compartido.Persistencia;
using Sigh.Farmacia.Aplicacion.Dispensacion;
using Sigh.Farmacia.Aplicacion.Inventario;
using Sigh.Farmacia.Dominio.Contratos;
using Sigh.Farmacia.Infraestructura.Catalogos;
using Sigh.Farmacia.Infraestructura.Persistencia;

namespace Sigh.Farmacia.Infraestructura;

/// <summary>Registro del módulo Farmacia (docs §6.5).</summary>
public static class DependencyInjection
{
    public static IServiceCollection AgregarModuloFarmacia(this IServiceCollection services, IConfiguration configuracion)
    {
        services.AddDbContext<FarmaciaDbContext>((sp, opciones) =>
            opciones.UseNpgsql(sp.GetRequiredService<ConexionOltp>().Conexion, ConfigurarNpgsql));
        services.AddScoped<IRepositorioInventario, RepositorioInventarioEfCore>();
        services.AddScoped<CatalogoMedicamentosAdministracion>();
        services.AddScoped<ICatalogoMedicamentos>(sp => new CatalogoMedicamentosEnCache(
            sp.GetRequiredService<CatalogoMedicamentosAdministracion>(), sp.GetRequiredService<ICacheCompartida>()));
        services.AddScoped<InventarioCasoUso>();
        services.AddScoped<RecetasCasoUso>();
        if (configuracion.GetValue("Farmacia:RevisarVencimientos", true))
            services.AddHostedService<RevisionVencimientos>();
        return services;
    }

    internal static void ConfigurarNpgsql(NpgsqlDbContextOptionsBuilder npgsql) =>
        npgsql.MigrationsHistoryTable("historial_migraciones", FarmaciaDbContext.Esquema);
}
