using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Sigh.Administracion.Dominio.Roles;
using Sigh.Api.Tests.Soporte;

namespace Sigh.Api.Tests.Reportes;

/// <summary>Reportes y alertas por REST (spec 007).</summary>
public sealed class ReportesControllerTests : IDisposable
{
    private const string Filtro = "desde=2026-12-01&hasta=2026-12-07";
    private readonly FabricaApiPruebas _fabrica = new();

    public void Dispose() => _fabrica.Dispose();

    private HttpClient Como(CodigoRol rol) => _fabrica.ClienteConToken(_fabrica.Tokens.ParaRoles(rol));

    [Fact]
    public async Task El_epidemiologo_consulta_exporta_y_revisa()
    {
        _fabrica.Reportes.Casos.Add(new(new(2026, 12, 1), "A90", "Dengue", "AYACUCHO", 9));
        var alerta = Guid.NewGuid();
        _fabrica.Reportes.Alertas.Add(new(alerta, "A90", "Dengue", "AYACUCHO", new(2026, 11, 30), 9, 1, 4, DateTimeOffset.UtcNow));
        var epidemiologo = Como(CodigoRol.Epidemiologo);

        Assert.Equal(9, (await epidemiologo.GetFromJsonAsync<JsonElement>($"/api/v1/reportes/casos?{Filtro}&periodo=Semana")).GetProperty("totalCasos").GetInt32());
        var csv = await epidemiologo.GetAsync($"/api/v1/reportes/casos/exportar?{Filtro}");
        Assert.Equal(("text/csv", "casos.csv"), (csv.Content.Headers.ContentType!.MediaType, csv.Content.Headers.ContentDisposition!.FileName));
        Assert.Equal(HttpStatusCode.BadRequest, (await epidemiologo.GetAsync("/api/v1/reportes/casos")).StatusCode);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await epidemiologo.PostAsJsonAsync($"/api/v1/alertas/{alerta}/revisiones", new { estado = "Confirmada" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await epidemiologo.PostAsJsonAsync($"/api/v1/alertas/{alerta}/revisiones", new { estado = "EnRevision" })).StatusCode);
        Assert.Equal("EnRevision", (await epidemiologo.GetFromJsonAsync<JsonElement>("/api/v1/alertas"))[0].GetProperty("estado").GetString());
    }

    [Theory]
    [InlineData(CodigoRol.Medico)]
    [InlineData(CodigoRol.Directivo)]
    [InlineData(CodigoRol.Administrador)]
    public async Task Los_demas_roles_no_acceden(CodigoRol rol)
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await Como(rol).GetAsync($"/api/v1/reportes/casos?{Filtro}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como(rol).GetAsync("/api/v1/alertas")).StatusCode);
    }
}
