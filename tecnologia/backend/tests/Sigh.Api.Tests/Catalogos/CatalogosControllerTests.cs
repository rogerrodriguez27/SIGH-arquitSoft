using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Sigh.Administracion.Dominio.Roles;
using Sigh.Administracion.Dominio.Seguridad;
using Sigh.Api.Tests.Soporte;

namespace Sigh.Api.Tests.Catalogos;

/// <summary>/api/v1/catalogos (spec 002, HU15, RF23).</summary>
public sealed class CatalogosControllerTests : IDisposable
{
    private const string Ruta = "/api/v1/catalogos";
    private readonly FabricaApiPruebas _fabrica = new();

    public void Dispose() => _fabrica.Dispose();

    private HttpClient Como(CodigoRol rol) => _fabrica.ClienteConToken(_fabrica.Tokens.ParaRoles(rol));

    private static object Neumonia(string codigo = "J18.9") => new { codigo, descripcion = "Neumonía" };

    [Fact]
    public async Task El_administrador_registra_edita_y_desactiva()
    {
        var admin = Como(CodigoRol.Administrador);

        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsJsonAsync($"{Ruta}/cie10", Neumonia())).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"{Ruta}/cie10", Neumonia("j18.9"))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await admin.PostAsJsonAsync($"{Ruta}/cie10", Neumonia("XX"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"{Ruta}/cie10/J18.9", new { descripcion = "Neumonía, no especificada" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{Ruta}/cie10/J18.9/desactivar", null)).StatusCode);

        // Solo quien gestiona catálogos ve los desactivados, aunque otro los pida (FR-006).
        Assert.Equal(1, await TotalAsync(admin));
        Assert.Equal(0, await TotalAsync(Como(CodigoRol.Medico)));
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await admin.DeleteAsync($"{Ruta}/cie10/J18.9")).StatusCode);

        static async Task<int> TotalAsync(HttpClient cliente) =>
            (await cliente.GetFromJsonAsync<JsonElement>($"{Ruta}/cie10?incluirInactivos=true&busqueda=neumonia")).GetProperty("total").GetInt32();
    }

    [Theory]
    [InlineData(CodigoRol.Medico)]
    [InlineData(CodigoRol.Farmaceutico)]
    [InlineData(CodigoRol.PersonalLaboratorio)]
    public async Task Los_demas_roles_buscan_pero_no_modifican(CodigoRol rol)
    {
        var cliente = Como(rol);

        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync($"{Ruta}/medicamentos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsJsonAsync($"{Ruta}/cie10", Neumonia())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsync($"{Ruta}/cie10/J18.9/desactivar", null)).StatusCode);
        Assert.Equal(2, _fabrica.Eventos.Eventos.Count(e => e.Tipo == TipoEventoSeguridad.AccesoDenegado));
    }

    [Fact]
    public async Task Sin_sesion_responde_401_y_un_catalogo_inexistente_404()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _fabrica.CreateClient().GetAsync($"{Ruta}/cie10")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Como(CodigoRol.Medico).GetAsync($"{Ruta}/otros")).StatusCode);
    }
}
