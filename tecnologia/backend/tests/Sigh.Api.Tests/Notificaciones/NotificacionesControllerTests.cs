using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Sigh.Administracion.Dominio.Roles;
using Sigh.Api.Tests.Soporte;

namespace Sigh.Api.Tests.Notificaciones;

/// <summary>Bandeja, suscripción y endpoint interno (spec 006).</summary>
public sealed class NotificacionesControllerTests : IDisposable
{
    private const string Ruta = "/api/v1/notificaciones";
    private const string Interno = "/interno/v1/alertas-epidemiologicas";
    private readonly FabricaApiPruebas _fabrica = new();

    public void Dispose() => _fabrica.Dispose();

    private HttpClient Como(CodigoRol rol) => _fabrica.ClienteConToken(_fabrica.Tokens.ParaRoles(rol));

    [Fact]
    public async Task La_alerta_interna_con_token_llega_solo_al_epidemiologo()
    {
        var proceso = _fabrica.CreateClient();
        var alerta = new { alertaId = Guid.NewGuid() };
        Assert.Equal(HttpStatusCode.Unauthorized, (await proceso.PostAsJsonAsync(Interno, alerta)).StatusCode);
        proceso.DefaultRequestHeaders.Add("X-Token-Interno", "incorrecto");
        Assert.Equal(HttpStatusCode.Unauthorized, (await proceso.PostAsJsonAsync(Interno, alerta)).StatusCode);
        proceso.DefaultRequestHeaders.Remove("X-Token-Interno");
        proceso.DefaultRequestHeaders.Add("X-Token-Interno", _fabrica.TokenInterno);
        Assert.Equal(HttpStatusCode.NoContent, (await proceso.PostAsJsonAsync(Interno, alerta)).StatusCode);

        var epidemiologo = Como(CodigoRol.Epidemiologo);
        var aviso = (await epidemiologo.GetFromJsonAsync<JsonElement>(Ruta))[0];
        Assert.Equal(("/alertas", false), (aviso.GetProperty("enlace").GetString(), aviso.GetProperty("leida").GetBoolean()));
        Assert.Equal(0, (await Como(CodigoRol.Medico).GetFromJsonAsync<JsonElement>(Ruta)).GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await Como(CodigoRol.Medico).PostAsync($"{Ruta}/{aviso.GetProperty("id").GetString()}/leer", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await epidemiologo.PostAsync($"{Ruta}/{aviso.GetProperty("id").GetString()}/leer", null)).StatusCode);
    }

    [Fact]
    public async Task Suscribe_y_da_de_baja_el_navegador()
    {
        var cliente = Como(CodigoRol.Directivo);
        static object Navegador(string endpoint) => new { endpoint, keys = new { p256dh = "p", auth = "a" } };

        Assert.Equal(HttpStatusCode.NoContent, (await cliente.PostAsJsonAsync($"{Ruta}/suscripciones", Navegador("https://fcm.googleapis.com/x"))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await cliente.PostAsJsonAsync($"{Ruta}/suscripciones", Navegador("https://redis:6379/"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await cliente.PostAsJsonAsync($"{Ruta}/suscripciones/baja", new { endpoint = "https://fcm.googleapis.com/x" })).StatusCode);
        Assert.Equal(JsonValueKind.Null, (await cliente.GetFromJsonAsync<JsonElement>($"{Ruta}/clave-publica")).GetProperty("clavePublica").ValueKind);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _fabrica.CreateClient().GetAsync(Ruta)).StatusCode);
    }
}
