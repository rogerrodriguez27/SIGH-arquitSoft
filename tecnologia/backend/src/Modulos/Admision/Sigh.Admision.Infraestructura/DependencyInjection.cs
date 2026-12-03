using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using Sigh.Admision.Aplicacion.Ingresos;
using Sigh.Admision.Aplicacion.Pacientes;
using Sigh.Admision.Aplicacion.Publico;
using Sigh.Admision.Dominio.Contratos;
using Sigh.Admision.Infraestructura.Auditoria;
using Sigh.Admision.Infraestructura.Identidad;
using Sigh.Admision.Infraestructura.Persistencia;
using Sigh.Compartido.Persistencia;

namespace Sigh.Admision.Infraestructura;

/// <summary>Registro del módulo Admisión y Triaje (docs §6.5 y §6.6).</summary>
public static class DependencyInjection
{
    public static IServiceCollection AgregarModuloAdmision(this IServiceCollection services, IConfiguration configuracion)
    {
        services.AddDbContext<AdmisionDbContext>((sp, opciones) =>
            opciones.UseNpgsql(sp.GetRequiredService<ConexionOltp>().Conexion, ConfigurarNpgsql));
        services.AddScoped<IRepositorioPacientes, RepositorioPacientesEfCore>();
        services.AddScoped<IRepositorioIngresos, RepositorioIngresosEfCore>();
        services.AddScoped<IBitacoraAdmision, BitacoraAdmision>();
        services.AddScoped<IPacientesFachada, PacientesFachada>();

        services.AddScoped<ConsultarIdentidadCasoUso>();
        services.AddScoped<RegistrarPacienteCasoUso>();
        services.AddScoped<BuscarPacientesCasoUso>();
        services.AddScoped<GestionarIngresosCasoUso>();
        services.AddScoped<TriajeCasoUso>();

        services.Configure<OpcionesApiPeru>(configuracion.GetSection("ApiPeru"));
        services.AddMemoryCache();
        services.AddHttpClient<AdaptadorApiPeru>().AddStandardResilienceHandler(ConfigurarResiliencia);
        services.AddScoped<IServicioIdentidad>(sp => new IdentidadEnMemoria(
            sp.GetRequiredService<AdaptadorApiPeru>(), sp.GetRequiredService<IMemoryCache>()));
        return services;
    }

    /// <summary>
    /// Principio VII y EQ-03: intento de 2 s, un solo reintento y 5 s en total. Tras fallar la mitad de al
    /// menos 3 intentos en 30 s, el circuito se abre 30 s y la admisión pasa directo al registro manual.
    /// </summary>
    internal static void ConfigurarResiliencia(HttpStandardResilienceOptions o)
    {
        o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(2);
        o.Retry.MaxRetryAttempts = 1;
        o.Retry.Delay = TimeSpan.FromMilliseconds(200);
        o.Retry.ShouldRetryAfterHeader = false;
        o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(5);
        o.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
        o.CircuitBreaker.MinimumThroughput = 3;
        o.CircuitBreaker.FailureRatio = 0.5;
        o.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(30);
    }

    internal static void ConfigurarNpgsql(NpgsqlDbContextOptionsBuilder npgsql) =>
        npgsql.MigrationsHistoryTable("historial_migraciones", AdmisionDbContext.Esquema);
}
