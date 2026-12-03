using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Sigh.Administracion.Dominio.Bitacora;
using Sigh.Administracion.Dominio.Roles;
using Sigh.Api.Tests.Soporte;

namespace Sigh.Api.Tests.Farmacia;

/// <summary>Flujo integrado por REST: admisión → médico → farmacia y laboratorio → historia (spec 005).</summary>
public sealed class FarmaciaLaboratorioTests : IDisposable
{
    private readonly FabricaApiPruebas _fabrica = new();

    public void Dispose() => _fabrica.Dispose();

    private async Task<HttpClient> ComoAsync(CodigoRol rol)
    {
        var usuario = await _fabrica.CrearUsuarioAsync($"u{Guid.NewGuid():N}"[..12], "Clave2026", [rol]);
        return _fabrica.ClienteConToken(_fabrica.Tokens.ParaUsuario(usuario.Id, rol));
    }

    private static async Task<string> CrearAsync(HttpClient cliente, string ruta, object cuerpo)
    {
        var respuesta = await cliente.PostAsJsonAsync($"/api/v1/{ruta}", cuerpo);
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        return json.TryGetProperty("id", out var id) ? id.GetString()! : string.Empty;
    }

    [Fact]
    public async Task Recorrido_completo_hasta_la_dispensacion_y_los_resultados()
    {
        var admin = await ComoAsync(CodigoRol.Administrador);
        await CrearAsync(admin, "catalogos/cie10", new { codigo = "J18.9", descripcion = "Neumonía" });
        await CrearAsync(admin, "catalogos/medicamentos", new { codigo = "MED-001", descripcion = "Paracetamol", presentacion = "Tableta", concentracion = "500 mg" });
        await CrearAsync(admin, "catalogos/examenes", new { codigo = "LAB-001", descripcion = "Hemoglobina", unidad = "g/dL" });
        var paciente = await CrearAsync(await ComoAsync(CodigoRol.PersonalAdmision), "pacientes", new
        {
            tipoDocumento = "Dni", numeroDocumento = "00000060", nombres = "Ana", apellidoPaterno = "Ficticia", sexo = "Femenino", registroManual = true,
        });
        var medico = await ComoAsync(CodigoRol.Medico);
        var atencion = await CrearAsync(medico, $"pacientes/{paciente}/atenciones", new { evolucion = "Tos", codigosCie10 = new[] { "J18.9" }, tratamiento = "Reposo" });
        var receta = await CrearAsync(medico, $"atenciones/{atencion}/recetas", new
        {
            items = new[] { new { codigoMedicamento = "MED-001", dosis = "1 tableta", frecuencia = "Cada 8 horas", duracionDias = 3, cantidad = 9 } },
        });
        var orden = await CrearAsync(medico, $"atenciones/{atencion}/ordenes", new { codigosExamen = new[] { "LAB-001" } });

        var farmacia = await ComoAsync(CodigoRol.Farmaceutico);
        await CrearAsync(farmacia, "farmacia/inventario/lotes", new { codigoMedicamento = "MED-001", numero = "L1", vencimiento = DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-dd"), cantidad = 100 });
        Assert.Equal("FICTICIA ANA", (await farmacia.GetFromJsonAsync<JsonElement>("/api/v1/farmacia/recetas"))[0].GetProperty("paciente").GetString());
        var detalle = await farmacia.GetFromJsonAsync<JsonElement>($"/api/v1/farmacia/recetas/{receta}");
        Assert.Equal(100, detalle.GetProperty("items")[0].GetProperty("stock").GetInt32());
        Assert.DoesNotContain("Tos", detalle.GetRawText());
        Assert.Equal(HttpStatusCode.NoContent, (await farmacia.PostAsync($"/api/v1/farmacia/recetas/{receta}/dispensar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await farmacia.PostAsync($"/api/v1/farmacia/recetas/{receta}/dispensar", null)).StatusCode);
        Assert.Equal(91, (await farmacia.GetFromJsonAsync<JsonElement>("/api/v1/farmacia/inventario"))[0].GetProperty("stock").GetInt32());

        var laboratorio = await ComoAsync(CodigoRol.PersonalLaboratorio);
        Assert.Equal(1, (await laboratorio.GetFromJsonAsync<JsonElement>("/api/v1/laboratorio/ordenes")).GetArrayLength());
        Assert.Equal("Hemoglobina", (await laboratorio.GetFromJsonAsync<JsonElement>($"/api/v1/laboratorio/ordenes/{orden}")).GetProperty("examenes")[0].GetProperty("descripcion").GetString());
        var resultados = new { resultados = new[] { new { codigoExamen = "LAB-001", valor = "13.5" } } };
        Assert.Equal(HttpStatusCode.NoContent, (await laboratorio.PostAsJsonAsync($"/api/v1/laboratorio/ordenes/{orden}/resultados", resultados)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await laboratorio.PostAsJsonAsync($"/api/v1/laboratorio/ordenes/{orden}/resultados", resultados)).StatusCode);

        var registrada = (await medico.GetFromJsonAsync<JsonElement>($"/api/v1/pacientes/{paciente}/historia")).GetProperty("atenciones")[0];
        Assert.Equal("Dispensada", registrada.GetProperty("recetas")[0].GetProperty("estado").GetString());
        Assert.Equal("13.5", registrada.GetProperty("ordenes")[0].GetProperty("resultados")[0].GetProperty("valor").GetString());
        Assert.Equal([AccionBitacora.ConsultarReceta, AccionBitacora.DispensarReceta], _fabrica.Bitacora.Entradas.Where(e => e.ModuloOrigen == "Farmacia").Select(e => e.Accion));
        Assert.Equal([AccionBitacora.ConsultarOrden, AccionBitacora.RegistrarResultado], _fabrica.Bitacora.Entradas.Where(e => e.ModuloOrigen == "Laboratorio").Select(e => e.Accion));
    }

    [Theory]
    [InlineData("farmacia/recetas", CodigoRol.Farmaceutico)]
    [InlineData("farmacia/inventario", CodigoRol.Farmaceutico)]
    [InlineData("laboratorio/ordenes", CodigoRol.PersonalLaboratorio)]
    public async Task Solo_el_rol_de_cada_modulo_accede(string ruta, CodigoRol permitido)
    {
        foreach (var rol in Enum.GetValues<CodigoRol>())
            Assert.Equal(rol == permitido ? HttpStatusCode.OK : HttpStatusCode.Forbidden, (await (await ComoAsync(rol)).GetAsync($"/api/v1/{ruta}")).StatusCode);
    }
}
