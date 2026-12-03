using System.Net;
using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sigh.Admision.Aplicacion.Publico;
using Sigh.Compartido.Errores;
using Sigh.Compartido.Eventos;
using Sigh.Compartido.Tiempo;
using Sigh.Farmacia.Aplicacion.Publico;
using Sigh.Hce.Aplicacion.Fachada;
using Sigh.Laboratorio.Aplicacion.Publico;
using Sigh.Notificaciones.Aplicacion;
using Sigh.Notificaciones.Dominio.Contratos;
using Sigh.Notificaciones.Dominio.Entidades;
using Sigh.Notificaciones.Infraestructura;
using Sigh.Notificaciones.Infraestructura.Persistencia;

namespace Sigh.Notificaciones.Tests;

/// <summary>Avisos, bandeja y envío (spec 006, EQ-10). Ninguna prueba llama a un servicio push real.</summary>
public sealed class NotificacionesTests
{
    private const string Navegador = "https://fcm.googleapis.com/fcm/send/ficticio";
    private static readonly RelojSistema Reloj = new();
    private readonly RepositorioNotificacionesEnMemoria _repositorio = new();
    private readonly Directorio _directorio = new();
    private readonly EnviadorFalso _enviador = new();

    private sealed class Directorio : IDirectorioUsuarios
    {
        public Dictionary<Guid, string> Activos { get; } = [];
        public Task<IReadOnlyCollection<Guid>> ObtenerActivosPorRolAsync(string rol, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyCollection<Guid>>([.. Activos.Where(a => a.Value == rol).Select(a => a.Key)]);
        public Task<bool> EstaActivoAsync(Guid usuarioId, CancellationToken ct = default) => Task.FromResult(Activos.ContainsKey(usuarioId));
    }

    private sealed class EnviadorFalso : IEnviadorPush
    {
        public string? ClavePublica { get; set; } = "clave";
        public ResultadoPush Resultado { get; set; }
        public List<(string Endpoint, string Contenido)> Envios { get; } = [];
        public Task<ResultadoPush> EnviarAsync(Suscripcion suscripcion, string contenido, CancellationToken ct = default)
        {
            Envios.Add((suscripcion.Endpoint, contenido));
            return Task.FromResult(Resultado);
        }
    }

    private BandejaCasoUso Bandeja => new(_repositorio, _repositorio, Reloj);
    private EnviarPendientesCasoUso Envio => new(_repositorio, _repositorio, _directorio, _enviador, Reloj);

    private async Task<Guid> UsuarioSuscritoAsync(string rol, string endpoint = Navegador)
    {
        var id = Guid.NewGuid();
        _directorio.Activos[id] = rol;
        await Bandeja.SuscribirAsync(id, endpoint, "p256dh", "auth");
        return id;
    }

    [Fact]
    public async Task Cada_evento_avisa_a_quien_corresponde_sin_datos_clinicos()
    {
        var (medico, paciente, registro) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var manejador = new ManejadorEventos(_repositorio, Reloj);
        await manejador.ManejarAsync(new PacientePrioridadUno(registro));
        await manejador.ManejarAsync(new OrdenLaboratorioEmitida(registro));
        await manejador.ManejarAsync(new ResultadoLaboratorioRegistrado(registro, medico, paciente));
        await manejador.ManejarAsync(new RecetaEmitida(registro));
        await manejador.ManejarAsync(new StockBajo("MED-001"));
        await manejador.ManejarAsync(new MedicamentoPorVencer("MED-001"));
        await manejador.ManejarAsync(new AlertaEpidemiologicaDetectada(registro));

        Assert.Equal(["Medico", "PersonalLaboratorio", null, "Farmaceutico", "Farmaceutico", "Farmaceutico", "Epidemiologo"],
            _repositorio.Notificaciones.Select(n => n.RolDestino));
        Assert.Equal(medico, _repositorio.Notificaciones.Single(n => n.RolDestino is null).UsuarioDestino);
        Assert.All(_repositorio.Notificaciones, n => Assert.DoesNotContain("MED-001", n.Texto + n.Enlace));
        Assert.All(Enum.GetValues<TipoNotificacion>(), t => Assert.NotEmpty(Notificacion.ParaRol(t, "Medico", "/", Reloj).Texto));
    }

    [Fact]
    public async Task Envia_solo_a_los_usuarios_activos_del_rol_y_una_vez()
    {
        await UsuarioSuscritoAsync("Farmaceutico");
        await UsuarioSuscritoAsync("Medico", Navegador + "2");
        _directorio.Activos.Remove(await UsuarioSuscritoAsync("Farmaceutico", Navegador + "3"));
        await new ManejadorEventos(_repositorio, Reloj).ManejarAsync(new RecetaEmitida(Guid.NewGuid()));

        Assert.Equal((1, 0), (await Envio.EjecutarAsync(), await Envio.EjecutarAsync()));

        var envio = Assert.Single(_enviador.Envios);
        Assert.Equal(Navegador, envio.Endpoint);
        Assert.Contains("\"enlace\":\"/recetas\"", envio.Contenido);
    }

    [Fact]
    public async Task Si_el_push_falla_el_aviso_queda_en_la_bandeja_y_la_suscripcion_vencida_se_elimina()
    {
        var usuario = await UsuarioSuscritoAsync("Farmaceutico");
        await new ManejadorEventos(_repositorio, Reloj).ManejarAsync(new StockBajo("X"));
        _enviador.Resultado = ResultadoPush.SuscripcionVencida;

        await Envio.EjecutarAsync();

        Assert.Empty(await _repositorio.ObtenerDeUsuariosAsync([usuario]));
        Assert.Single(await Bandeja.ListarAsync(usuario, ["Farmaceutico"]));
    }

    [Fact]
    public async Task Sin_claves_VAPID_no_envia_y_la_bandeja_funciona()
    {
        _enviador.ClavePublica = null;
        await new ManejadorEventos(_repositorio, Reloj).ManejarAsync(new StockBajo("X"));

        Assert.Equal(0, await Envio.EjecutarAsync());
        Assert.Single(await Bandeja.ListarAsync(Guid.NewGuid(), ["Farmaceutico"]));
    }

    [Fact]
    public async Task Solo_el_destinatario_ve_y_lee_sus_avisos()
    {
        var usuario = Guid.NewGuid();
        await new ManejadorEventos(_repositorio, Reloj).ManejarAsync(new StockBajo("X"));
        var id = _repositorio.Notificaciones.Single().Id;

        Assert.Empty(await Bandeja.ListarAsync(usuario, ["Medico"]));
        await Assert.ThrowsAsync<RecursoNoEncontradoError>(() => Bandeja.MarcarLeidaAsync(id, usuario, ["Medico"]));
        await Bandeja.MarcarLeidaAsync(id, usuario, ["Farmaceutico"]);
        Assert.True((await Bandeja.ListarAsync(usuario, ["Farmaceutico"])).Single().Leida);
        Assert.False((await Bandeja.ListarAsync(Guid.NewGuid(), ["Farmaceutico"])).Single().Leida);
    }

    [Theory]
    [InlineData("http://fcm.googleapis.com/x")]
    [InlineData("https://localhost/x")]
    [InlineData("https://postgres:5432/x")]
    [InlineData("https://fcm.googleapis.com.malo.example/x")]
    [InlineData("https://fcm.googleapis.com@malo.example/x")]
    [InlineData("https://fcm.googleapis.com:8443/x")]
    [InlineData("https://malopush.apple.com/x")]
    [InlineData("no es una url")]
    public async Task Rechaza_direcciones_que_no_son_de_un_servicio_push(string endpoint) =>
        await Assert.ThrowsAsync<ReglaNegocioError>(() => Bandeja.SuscribirAsync(Guid.NewGuid(), endpoint, "p", "a"));

    private sealed class ServicioPushFalso(HttpStatusCode estado) : HttpMessageHandler
    {
        public HttpRequestMessage? Peticion;
        public byte[] Cuerpo = [];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            (Peticion, Cuerpo) = (request, await request.Content!.ReadAsByteArrayAsync(ct));
            return new HttpResponseMessage(estado);
        }
    }

    /// <summary>El adaptador real cifra el contenido y firma con VAPID (ADR-013); las claves se generan en la prueba.</summary>
    [Theory]
    [InlineData(HttpStatusCode.Created, ResultadoPush.Entregado)]
    [InlineData(HttpStatusCode.Gone, ResultadoPush.SuscripcionVencida)]
    [InlineData(HttpStatusCode.InternalServerError, ResultadoPush.Fallido)]
    public async Task El_adaptador_cifra_firma_y_traduce_la_respuesta(HttpStatusCode estado, ResultadoPush esperado)
    {
        static string B64(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        static (string Publica, string Privada) Claves()
        {
            var p = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256).ExportParameters(true);
            return (B64([4, .. p.Q.X!, .. p.Q.Y!]), B64(p.D!));
        }
        var (publica, privada) = Claves();
        var servicio = new ServicioPushFalso(estado);
        var services = new ServiceCollection().AddLogging().AgregarModuloNotificaciones(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["WebPush:PublicKey"] = publica, ["WebPush:PrivateKey"] = privada, ["WebPush:Subject"] = "mailto:pruebas@example.invalid" }).Build());
        services.AddHttpClient(nameof(IEnviadorPush)).ConfigurePrimaryHttpMessageHandler(() => servicio);
        var enviador = services.BuildServiceProvider().GetRequiredService<IEnviadorPush>();

        var resultado = await enviador.EnviarAsync(new Suscripcion(Guid.NewGuid(), Navegador, Claves().Publica, B64(RandomNumberGenerator.GetBytes(16)), Reloj), "{\"cuerpo\":\"visible\"}");

        Assert.Equal(esperado, resultado);
        Assert.Equal("aes128gcm", Assert.Single(servicio.Peticion!.Content!.Headers.ContentEncoding));
        Assert.DoesNotContain("visible", System.Text.Encoding.Latin1.GetString(servicio.Cuerpo));
        Assert.NotNull(servicio.Peticion.Headers.Authorization);
    }
}
