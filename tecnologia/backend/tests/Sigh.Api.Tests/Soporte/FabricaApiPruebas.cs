using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Sigh.Admision.Dominio.Contratos;
using Sigh.Admision.Infraestructura.Identidad;
using Sigh.Admision.Infraestructura.Persistencia;
using Sigh.Administracion.Dominio.Contratos;
using Sigh.Administracion.Dominio.Roles;
using Sigh.Administracion.Dominio.Usuarios;
using Sigh.Administracion.Infraestructura.Persistencia;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Tiempo;
using Sigh.Farmacia.Dominio.Contratos;
using Sigh.Farmacia.Infraestructura.Persistencia;
using Sigh.Hce.Dominio.Contratos;
using Sigh.Hce.Infraestructura.Persistencia;
using Sigh.Notificaciones.Dominio.Contratos;
using Sigh.Notificaciones.Infraestructura.Persistencia;
using Sigh.Reportes.Dominio.Contratos;
using Sigh.Reportes.Infraestructura.Persistencia;

namespace Sigh.Api.Tests.Soporte;

/// <summary>
/// Host de la API con los repositorios reemplazados por dobles en memoria (research D10). La clave JWT
/// se genera en cada ejecución: no hay secretos en el código (principio VI).
/// </summary>
public sealed class FabricaApiPruebas : WebApplicationFactory<Program>
{
    public const string Emisor = "sigh-api";
    public const string Audiencia = "sigh-web";

    public string ClaveFirma { get; } = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    public RepositorioUsuariosEnMemoria Usuarios { get; } = new();
    public RepositorioEventosSeguridadEnMemoria Eventos { get; } = new();
    public RepositorioBitacoraEnMemoria Bitacora { get; } = new();
    public RepositorioCatalogosEnMemoria Catalogos { get; } = new();
    public RepositorioHistoriasEnMemoria Historias { get; } = new();
    public RepositorioIndicacionesEnMemoria Indicaciones { get; } = new();
    public RepositorioPacientesEnMemoria Pacientes { get; } = new();
    public RepositorioIngresosEnMemoria Ingresos { get; } = new();
    public AdaptadorIdentidadSimulado Identidad { get; } = new();
    public RepositorioInventarioEnMemoria Inventario { get; } = new();
    public RepositorioNotificacionesEnMemoria Notificaciones { get; } = new();
    public string TokenInterno { get; } = Guid.NewGuid().ToString("N");
    public ReportesEnMemoria Reportes { get; } = new();
    public RegistroLogsPrueba Logs { get; } = new();
    public TokensPrueba Tokens => new(ClaveFirma, Emisor, Audiencia);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Pruebas");
        builder.ConfigureAppConfiguration(configuracion => configuracion.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Jwt:ClaveFirma"] = ClaveFirma,
                ["Jwt:Emisor"] = Emisor,
                ["Jwt:Audiencia"] = Audiencia,
                ["ConnectionStrings:SighOltp"] = "Host=localhost;Database=sin_uso_en_pruebas",
                ["BaseDatos:AplicarMigraciones"] = "false",
                ["Catalogos:CargaInicial"] = "false",
                ["Notificaciones:EnviarPush"] = "false",
                ["Interno:Token"] = TokenInterno,
                ["Farmacia:RevisarVencimientos"] = "false",
                ["ConnectionStrings:Redis"] = null,
                ["AdminInicial:Usuario"] = null,
                ["AdminInicial:NombreCompleto"] = null,
                ["AdminInicial:Contrasena"] = null,
            }));

        // Todos los niveles, también Debug y Trace, para comprobar que ningún log expone secretos (SC-008).
        builder.ConfigureLogging(logs => logs.AddProvider(Logs).SetMinimumLevel(LogLevel.Trace));

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IRepositorioUsuarios>();
            services.RemoveAll<IRepositorioEventosSeguridad>();
            services.AddSingleton<IRepositorioUsuarios>(Usuarios);
            services.AddSingleton<IRepositorioEventosSeguridad>(Eventos);
            services.RemoveAll<IRepositorioBitacora>();
            services.AddSingleton<IRepositorioBitacora>(Bitacora);
            services.RemoveAll<IRepositorioCatalogos>();
            services.AddSingleton<IRepositorioCatalogos>(Catalogos);
            services.RemoveAll<IRepositorioHistorias>();
            services.AddSingleton<IRepositorioHistorias>(Historias);
            services.RemoveAll<IRepositorioIndicaciones>();
            services.AddSingleton<IRepositorioIndicaciones>(Indicaciones);
            services.RemoveAll<IUnidadDeTrabajo>();
            services.AddScoped<IUnidadDeTrabajo, UnidadDeTrabajoPrueba>();
            services.RemoveAll<IRepositorioPacientes>();
            services.AddSingleton<IRepositorioPacientes>(Pacientes);
            services.RemoveAll<IRepositorioIngresos>();
            services.AddSingleton<IRepositorioIngresos>(Ingresos);
            services.RemoveAll<IServicioIdentidad>();
            services.AddSingleton<IServicioIdentidad>(Identidad);
            services.RemoveAll<IRepositorioInventario>();
            services.AddSingleton<IRepositorioInventario>(Inventario);
            services.RemoveAll<IRepositorioNotificaciones>();
            services.AddSingleton<IRepositorioNotificaciones>(Notificaciones);
            services.RemoveAll<IRepositorioSuscripciones>();
            services.AddSingleton<IRepositorioSuscripciones>(Notificaciones);
            services.RemoveAll<IConsultasDatamart>();
            services.AddSingleton<IConsultasDatamart>(Reportes);
            services.RemoveAll<IRepositorioRevisiones>();
            services.AddSingleton<IRepositorioRevisiones>(Reportes);
            services.AddControllers().AddApplicationPart(typeof(FabricaApiPruebas).Assembly);
        });
    }

    /// <summary>Crea un usuario ficticio. Por defecto, sin cambio de contraseña pendiente.</summary>
    public async Task<Usuario> CrearUsuarioAsync(string nombreUsuario, string contrasena,
        CodigoRol[] roles, bool cambioPendiente = false)
    {
        var hasher = Services.GetRequiredService<IHasherContrasenas>();
        var reloj = Services.GetRequiredService<IReloj>();
        var inicial = cambioPendiente ? contrasena : "Temporal2026x";

        var usuario = Usuario.Crear(nombreUsuario, "Usuario Ficticio", ContrasenaPropuesta.Crear(inicial),
            roles, hasher, reloj);
        if (!cambioPendiente)
            usuario.CambiarContrasena(inicial, ContrasenaPropuesta.Crear(contrasena), hasher);

        await Usuarios.AgregarAsync(usuario);
        return usuario;
    }

    public HttpClient ClienteConToken(string token)
    {
        var cliente = CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }
}

/// <summary>Unidad de trabajo sin base de datos: solo indica si hay una transacción activa.</summary>
internal sealed class UnidadDeTrabajoPrueba : IUnidadDeTrabajo
{
    public bool TransaccionActiva { get; private set; }

    public async Task EjecutarEnTransaccionAsync(Func<Task> operacion, CancellationToken ct = default)
    {
        TransaccionActiva = true;
        try { await operacion(); }
        finally { TransaccionActiva = false; }
    }
}
