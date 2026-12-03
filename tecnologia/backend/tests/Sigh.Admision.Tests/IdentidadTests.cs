using System.Diagnostics;
using System.Net;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sigh.Admision.Dominio.Contratos;
using Sigh.Admision.Infraestructura;
using Sigh.Admision.Infraestructura.Identidad;

namespace Sigh.Admision.Tests;

/// <summary>AdaptadorApiPeru con su resiliencia real y un servidor falso en memoria: nunca sale a la red (principio VII).</summary>
public sealed class IdentidadTests
{
    private const string Encontrado = """
        {"success":true,"code":"found","data":{"numero":"00000001","nombres":"PERSONA","apellido_paterno":"FICTICIA","apellido_materno":"PRUEBA"}}
        """;

    private sealed class ServidorFalso(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        public int Llamadas;
        public HttpRequestMessage? Ultima;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Interlocked.Increment(ref Llamadas);
            Ultima = request;
            return responder(request, ct);
        }
    }

    private static ServidorFalso Responde(HttpStatusCode estado, string json = "{}") => new((_, _) =>
        Task.FromResult(new HttpResponseMessage(estado) { Content = new StringContent(json, Encoding.UTF8, "application/json") }));

    private static IServicioIdentidad Servicio(ServidorFalso servidor, string token = "token-ficticio")
    {
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ApiPeru:BaseUrl"] = "https://identidad.invalid/api",
            ["ApiPeru:Token"] = token,
        }).Build();
        var services = new ServiceCollection().AddLogging().AgregarModuloAdmision(configuracion);
        services.AddHttpClient<AdaptadorApiPeru>().ConfigurePrimaryHttpMessageHandler(() => servidor);
        return services.BuildServiceProvider().CreateScope().ServiceProvider.GetRequiredService<IServicioIdentidad>();
    }

    [Fact]
    public async Task Traduce_la_respuesta_y_la_consulta_siguiente_no_gasta_el_plan()
    {
        var servidor = Responde(HttpStatusCode.OK, Encontrado);
        var servicio = Servicio(servidor);

        var respuesta = await servicio.ValidarDniAsync("00000001");
        await servicio.ValidarDniAsync("00000001");

        Assert.Equal(new RespuestaIdentidad(ResultadoIdentidad.Encontrado, new IdentidadPersona("PERSONA", "FICTICIA", "PRUEBA")), respuesta);
        Assert.Equal(1, servidor.Llamadas);
        Assert.Equal("https://identidad.invalid/api/dni", servidor.Ultima!.RequestUri!.ToString());
        Assert.Equal("Bearer token-ficticio", servidor.Ultima.Headers.Authorization!.ToString());
    }

    [Fact]
    public async Task Un_DNI_inexistente_no_es_una_falla() =>
        Assert.Equal(ResultadoIdentidad.NoEncontrado, (await Servicio(Responde(HttpStatusCode.NotFound,
            """{"success":false,"code":"document_not_found"}""")).ValidarDniAsync("00000009")).Resultado);

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "{}")]
    [InlineData(HttpStatusCode.PaymentRequired, "{}")]
    [InlineData(HttpStatusCode.TooManyRequests, "{}")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "{}")]
    [InlineData(HttpStatusCode.OK, "<html>")]
    [InlineData(HttpStatusCode.OK, """{"success":true,"data":null}""")]
    [InlineData(HttpStatusCode.NotFound, "{}")]
    public async Task Cualquier_falla_o_formato_inesperado_es_no_disponible(HttpStatusCode estado, string json) =>
        Assert.Equal(ResultadoIdentidad.NoDisponible, (await Servicio(Responde(estado, json)).ValidarDniAsync("00000001")).Resultado);

    [Fact]
    public async Task Sin_token_no_llama_al_servicio()
    {
        var servidor = Responde(HttpStatusCode.OK, Encontrado);

        Assert.Equal(ResultadoIdentidad.NoDisponible, (await Servicio(servidor, token: "").ValidarDniAsync("00000001")).Resultado);
        Assert.Equal(0, servidor.Llamadas);
    }

    /// <summary>EQ-03: si no responde, cada consulta termina en 5 s o menos y luego el circuito evita la espera.</summary>
    [Fact]
    public async Task Si_no_responde_termina_en_5_segundos_y_el_circuito_se_abre()
    {
        var servidor = new ServidorFalso(async (_, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            throw new InvalidOperationException();
        });
        var servicio = Servicio(servidor);

        for (var i = 0; i < 2; i++)
        {
            var reloj = Stopwatch.StartNew();
            Assert.Equal(ResultadoIdentidad.NoDisponible, (await servicio.ValidarDniAsync("00000001")).Resultado);
            Assert.True(reloj.Elapsed <= TimeSpan.FromSeconds(5.2), $"Tardó {reloj.Elapsed.TotalSeconds:F1} s");
        }

        var llamadas = servidor.Llamadas;
        var conCircuitoAbierto = Stopwatch.StartNew();
        Assert.Equal(ResultadoIdentidad.NoDisponible, (await servicio.ValidarDniAsync("00000001")).Resultado);
        Assert.True(conCircuitoAbierto.Elapsed < TimeSpan.FromSeconds(1));
        Assert.Equal(llamadas, servidor.Llamadas);
    }
}
