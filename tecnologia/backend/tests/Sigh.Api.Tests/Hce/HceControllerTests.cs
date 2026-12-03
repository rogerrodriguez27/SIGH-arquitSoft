using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Sigh.Administracion.Dominio.Bitacora;
using Sigh.Administracion.Dominio.Roles;
using Sigh.Api.Tests.Soporte;
using Sigh.Compartido.Tiempo;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Api.Tests.Hce;

/// <summary>Historia clínica por REST (spec 003, EQ-04, EQ-05). Datos ficticios.</summary>
public sealed class HceControllerTests : IDisposable
{
    private readonly FabricaApiPruebas _fabrica = new();
    private readonly HistoriaClinica _historia = HistoriaClinica.Abrir(Guid.NewGuid(), 7, new RelojSistema());

    public void Dispose() => _fabrica.Dispose();

    private string Paciente => $"/api/v1/pacientes/{_historia.PacienteId}";

    private async Task<HttpClient> ComoAsync(CodigoRol rol)
    {
        await _fabrica.Historias.AgregarHistoriaAsync(_historia);
        var usuario = await _fabrica.CrearUsuarioAsync($"u{Guid.NewGuid():N}"[..12], "Clave2026", [rol]);
        return _fabrica.ClienteConToken(_fabrica.Tokens.ParaUsuario(usuario.Id, rol));
    }

    private async Task PrepararCatalogosAsync()
    {
        var admin = await ComoAsync(CodigoRol.Administrador);
        await admin.PostAsJsonAsync("/api/v1/catalogos/cie10", new { codigo = "J18.9", descripcion = "Neumonía" });
        await admin.PostAsJsonAsync("/api/v1/catalogos/medicamentos",
            new { codigo = "MED-001", descripcion = "Paracetamol", presentacion = "Tableta", concentracion = "500 mg" });
        await admin.PostAsJsonAsync("/api/v1/catalogos/examenes", new { codigo = "LAB-001", descripcion = "Hemoglobina", unidad = "g/dL" });
    }

    private static object Atencion(params string[] codigos) => new { evolucion = "Tos", codigosCie10 = codigos, tratamiento = "Reposo" };

    private static async Task<string> CrearAsync(HttpClient cliente, string ruta, object cuerpo)
    {
        var respuesta = await cliente.PostAsJsonAsync(ruta, cuerpo);
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
    }

    [Fact]
    public async Task El_medico_registra_la_atencion_con_receta_orden_y_nota_y_la_consulta()
    {
        await PrepararCatalogosAsync();
        var medico = await ComoAsync(CodigoRol.Medico);

        await CrearAsync(medico, $"{Paciente}/antecedentes", new { descripcion = "Asma" });
        var atencion = await CrearAsync(medico, $"{Paciente}/atenciones", Atencion("J18.9"));
        await CrearAsync(medico, $"/api/v1/atenciones/{atencion}/notas", new { texto = "Corrección" });
        await CrearAsync(medico, $"/api/v1/atenciones/{atencion}/recetas", new
        {
            items = new[] { new { codigoMedicamento = "MED-001", dosis = "1 tableta", frecuencia = "Cada 8 horas", duracionDias = 3, cantidad = 9 } },
        });
        await CrearAsync(medico, $"/api/v1/atenciones/{atencion}/ordenes", new { codigosExamen = new[] { "LAB-001" } });

        var historia = await medico.GetFromJsonAsync<JsonElement>($"{Paciente}/historia");

        Assert.Equal("HC-00000007", historia.GetProperty("numero").GetString());
        var registrada = historia.GetProperty("atenciones")[0];
        Assert.Equal("Pendiente", registrada.GetProperty("recetas")[0].GetProperty("estado").GetString());
        Assert.Equal("Paracetamol 500 mg Tableta", registrada.GetProperty("recetas")[0].GetProperty("items")[0].GetProperty("descripcion").GetString());
        Assert.Equal(6, _fabrica.Bitacora.Entradas.Count);
    }

    [Fact]
    public async Task Rechaza_codigos_invalidos_y_pacientes_sin_historia()
    {
        var medico = await ComoAsync(CodigoRol.Medico);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await medico.PostAsJsonAsync($"{Paciente}/atenciones", Atencion("X"))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await medico.PostAsJsonAsync($"{Paciente}/atenciones", Atencion())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await medico.GetAsync($"/api/v1/pacientes/{Guid.NewGuid()}/historia")).StatusCode);
    }

    [Theory]
    [InlineData(CodigoRol.Farmaceutico)]
    [InlineData(CodigoRol.Administrador)]
    [InlineData(CodigoRol.PersonalAdmision)]
    public async Task Otros_roles_reciben_403_y_el_intento_queda_en_la_bitacora(CodigoRol rol)
    {
        var cliente = await ComoAsync(rol);

        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync($"{Paciente}/historia")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsJsonAsync($"{Paciente}/atenciones", Atencion("J18.9"))).StatusCode);

        Assert.Equal([AccionBitacora.ConsultarHistoria, AccionBitacora.RegistrarAtencion], _fabrica.Bitacora.Entradas.Select(e => e.Accion));
        Assert.All(_fabrica.Bitacora.Entradas, e => Assert.Equal((ResultadoAcceso.Denegado, rol, _historia.Id), (e.Resultado, e.Rol, e.HistoriaId)));
    }

    [Fact]
    public async Task No_existen_operaciones_para_modificar_o_eliminar_y_sin_sesion_responde_401()
    {
        var medico = await ComoAsync(CodigoRol.Medico);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await medico.DeleteAsync($"{Paciente}/historia")).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await medico.PutAsJsonAsync($"{Paciente}/atenciones", Atencion("J18.9"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _fabrica.CreateClient().GetAsync($"{Paciente}/historia")).StatusCode);
    }
}
