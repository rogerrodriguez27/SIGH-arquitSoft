using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Npgsql;
using Sigh.Administracion.Aplicacion.Bitacora;
using Sigh.Administracion.Aplicacion.Catalogos;
using Sigh.Administracion.Aplicacion.Publico;
using Sigh.Administracion.Aplicacion.Usuarios;
using Sigh.Administracion.Dominio.Contratos;
using Sigh.Administracion.Infraestructura.Catalogos;
using Sigh.Administracion.Infraestructura.Persistencia;
using Sigh.Administracion.Infraestructura.Seguridad;
using Sigh.Compartido.Cache;
using Sigh.Compartido.Eventos;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Tiempo;
using StackExchange.Redis;

namespace Sigh.Administracion.Infraestructura;

/// <summary>Registro de los adaptadores del módulo Administración (docs §6.5, principio I).</summary>
public static class DependencyInjection
{
    public const string NombreCadenaConexion = "SighOltp";

    public static IServiceCollection AgregarModuloAdministracion(this IServiceCollection services,
        IConfiguration configuracion)
    {
        // Piezas compartidas por todos los módulos (research D3). TryAdd: otro módulo puede registrarlas antes.
        services.TryAddSingleton(_ => NpgsqlDataSource.Create(LimitarConexiones(
            configuracion.GetConnectionString(NombreCadenaConexion)
            ?? throw new InvalidOperationException(
                "Falta la variable de entorno ConnectionStrings__SighOltp."))));
        services.TryAddScoped<ConexionOltp>();
        services.TryAddScoped<IUnidadDeTrabajo, UnidadDeTrabajoNpgsql>();
        services.TryAddScoped<IPublicadorEventos, PublicadorEventosEnMemoria>();
        services.TryAddSingleton<IReloj, RelojSistema>();
        AgregarCache(services, configuracion);

        services.AddDbContext<AdministracionDbContext>((sp, opciones) =>
            opciones.UseNpgsql(sp.GetRequiredService<ConexionOltp>().Conexion, ConfigurarNpgsql));
        services.AddSingleton<FabricaContextoAdministracion>();

        services.AddScoped<IRepositorioEventosSeguridad, RepositorioEventosSeguridadEfCore>();
        services.AddScoped<IRepositorioUsuarios, RepositorioUsuariosEfCore>();
        services.AddScoped<IRepositorioBitacora, RepositorioBitacoraEfCore>();

        // Contrato público para los demás módulos (FR-018, contracts/servicio-bitacora.md)
        services.AddScoped<IServicioBitacora, ServicioBitacora>();
        services.AddScoped<IServicioUsuarios, ServicioUsuarios>();

        // Catálogos clínicos y su contrato público (spec 002)
        services.AddScoped<IRepositorioCatalogos, RepositorioCatalogosEfCore>();
        services.AddScoped<IServicioCatalogos, ServicioCatalogos>();
        services.AddScoped<CargaInicialCatalogos>();

        // Seguridad: hash de contraseñas y emisión de JWT (research D2, D4)
        services.AddSingleton<IHasherContrasenas, HasherContrasenasIdentity>();
        services.AddSingleton<IEmisorTokens, EmisorTokensJwt>();

        return services;
    }

    /// <summary>
    /// PostgreSQL acepta 100 conexiones y Npgsql abre hasta 100: con carga, la API no dejaba entrar al ETL, a las
    /// copias ni al administrador (spec 008). Si la cadena define otro máximo, se respeta.
    /// </summary>
    internal static string LimitarConexiones(string cadena)
    {
        var opciones = new NpgsqlConnectionStringBuilder(cadena);
        if (opciones.MaxPoolSize == 100)
            opciones.MaxPoolSize = 60;
        return opciones.ConnectionString;
    }

    /// <summary>Redis es opcional y nunca detiene el arranque ni una operación (ADR-006, principio IV).</summary>
    private static void AgregarCache(IServiceCollection services, IConfiguration configuracion)
    {
        services.TryAddSingleton<ICacheCompartida>(sp =>
        {
            var cadena = configuracion.GetConnectionString("Redis");
            if (string.IsNullOrWhiteSpace(cadena))
                return new CacheNula();
            var opciones = ConfigurationOptions.Parse(cadena);
            (opciones.AbortOnConnectFail, opciones.ConnectTimeout, opciones.AsyncTimeout) = (false, 2000, 1000);
            return new CacheRedis(ConnectionMultiplexer.Connect(opciones), sp.GetRequiredService<ILogger<CacheRedis>>());
        });
    }

    /// <summary>La tabla de historial de migraciones también vive en el esquema del módulo.</summary>
    internal static void ConfigurarNpgsql(NpgsqlDbContextOptionsBuilder npgsql) =>
        npgsql.MigrationsHistoryTable("historial_migraciones", AdministracionDbContext.Esquema);
}
