using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Sigh.Administracion.Dominio.Roles;
using Sigh.Admision.Infraestructura.Identidad;
using Sigh.Api.Tests.Soporte;

namespace Sigh.Api.Tests.Admision;

/// <summary>Admisión y triaje por REST (spec 004) con la identidad simulada. Datos ficticios.</summary>
public sealed class AdmisionControllerTests : IDisposable
{
    private const string Pacientes = "/api/v1/pacientes";
    private readonly FabricaApiPruebas _fabrica = new();

    public void Dispose() => _fabrica.Dispose();

    private async Task<HttpClient> ComoAsync(CodigoRol rol)
    {
        var usuario = await _fabrica.CrearUsuarioAsync($"u{Guid.NewGuid():N}"[..12], "Clave2026", [rol]);
        return _fabrica.ClienteConToken(_fabrica.Tokens.ParaUsuario(usuario.Id, rol));
    }

    private static object Paciente(string dni, bool registroManual = false) => new
    {
        tipoDocumento = "Dni", numeroDocumento = dni, nombres = "Escrito", apellidoPaterno = "A Mano", sexo = "Femenino",
        distrito = "Ayacucho", registroManual,
    };

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage r, HttpStatusCode esperado)
    {
        Assert.Equal(esperado, r.StatusCode);
        return await r.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<string?> EstadoIdentidadAsync(HttpClient c, string dni) =>
        (await JsonAsync(await c.PostAsJsonAsync($"{Pacientes}/consulta-identidad", new { dni }), HttpStatusCode.OK)).GetProperty("estado").GetString();

    [Fact]
    public async Task Con_DNI_validado_guarda_los_nombres_oficiales_y_luego_no_consulta_el_servicio()
    {
        var admision = await ComoAsync(CodigoRol.PersonalAdmision);
        Assert.Equal("Encontrado", await EstadoIdentidadAsync(admision, AdaptadorIdentidadSimulado.DniExistente));

        var creado = await JsonAsync(await admision.PostAsJsonAsync(Pacientes, Paciente(AdaptadorIdentidadSimulado.DniExistente)), HttpStatusCode.Created);
        Assert.Equal("FICTICIA DE PRUEBA PERSONA", creado.GetProperty("nombreCompleto").GetString());
        Assert.True(creado.GetProperty("identidadVerificada").GetBoolean());
        Assert.StartsWith("HC-", creado.GetProperty("numeroHistoria").GetString());

        var consultas = _fabrica.Identidad.Consultas;
        Assert.Equal("YaRegistrado", await EstadoIdentidadAsync(admision, AdaptadorIdentidadSimulado.DniExistente));
        Assert.Equal(consultas, _fabrica.Identidad.Consultas);
        Assert.Equal(HttpStatusCode.Conflict, (await admision.PostAsJsonAsync(Pacientes, Paciente(AdaptadorIdentidadSimulado.DniExistente))).StatusCode);
    }

    /// <summary>EQ-03: con el servicio caído, todas las admisiones se completan con registro manual.</summary>
    [Fact]
    public async Task Con_el_servicio_caido_todas_las_admisiones_se_completan()
    {
        _fabrica.Identidad.Disponible = false;
        var admision = await ComoAsync(CodigoRol.PersonalAdmision);
        Assert.Equal("NoDisponible", await EstadoIdentidadAsync(admision, "00000077"));

        for (var i = 80; i < 90; i++)
        {
            var creado = await JsonAsync(await admision.PostAsJsonAsync(Pacientes, Paciente($"000000{i}", registroManual: i % 2 == 0)), HttpStatusCode.Created);
            Assert.False(creado.GetProperty("identidadVerificada").GetBoolean());
        }
    }

    [Fact]
    public async Task Recorrido_completo_admision_triaje_medico()
    {
        var (admision, enfermero, medico) = (await ComoAsync(CodigoRol.PersonalAdmision), await ComoAsync(CodigoRol.EnfermeroTriaje), await ComoAsync(CodigoRol.Medico));
        var paciente = (await JsonAsync(await admision.PostAsJsonAsync(Pacientes, Paciente("00000050", true)), HttpStatusCode.Created)).GetProperty("id").GetString();
        var ingreso = (await JsonAsync(await admision.PostAsJsonAsync($"{Pacientes}/{paciente}/ingresos", new { tipo = "Emergencia" }), HttpStatusCode.Created)).GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.Conflict, (await admision.PostAsJsonAsync($"{Pacientes}/{paciente}/ingresos", new { tipo = "Emergencia" })).StatusCode);

        Assert.Equal(1, (await enfermero.GetFromJsonAsync<JsonElement>("/api/v1/ingresos/pendientes-triaje")).GetArrayLength());
        var triaje = new { signos = new { temperatura = 38.5, frecuenciaCardiaca = 90 }, motivo = "Fiebre", prioridad = "I" };
        Assert.Equal(HttpStatusCode.Forbidden, (await admision.PostAsJsonAsync($"/api/v1/ingresos/{ingreso}/triaje", triaje)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await enfermero.PostAsJsonAsync($"/api/v1/ingresos/{ingreso}/triaje", triaje)).StatusCode);

        var cola = await medico.GetFromJsonAsync<JsonElement>("/api/v1/ingresos/cola");
        Assert.Equal("I", cola[0].GetProperty("prioridad").GetString());
        Assert.False(cola[0].TryGetProperty("motivo", out _));
        Assert.Equal(paciente, (await JsonAsync(await medico.PostAsync($"/api/v1/ingresos/{ingreso}/atender", null), HttpStatusCode.OK)).GetProperty("pacienteId").GetString());
        Assert.Equal("Fiebre", (await medico.GetFromJsonAsync<JsonElement>($"{Pacientes}/{paciente}/triajes"))[0].GetProperty("motivo").GetString());
        Assert.Equal(HttpStatusCode.OK, (await medico.GetAsync($"{Pacientes}/{paciente}/historia")).StatusCode);
    }

    [Fact]
    public async Task Los_permisos_combinados_dejan_buscar_al_medico_y_no_al_farmaceutico()
    {
        var busqueda = new { busqueda = "ficticia" };
        Assert.Equal(HttpStatusCode.OK, (await (await ComoAsync(CodigoRol.Medico)).PostAsJsonAsync($"{Pacientes}/buscar", busqueda)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await ComoAsync(CodigoRol.Farmaceutico)).PostAsJsonAsync($"{Pacientes}/buscar", busqueda)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await ComoAsync(CodigoRol.PersonalAdmision)).GetAsync("/api/v1/ingresos/cola")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await ComoAsync(CodigoRol.Medico)).PostAsJsonAsync(Pacientes, Paciente("00000051"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _fabrica.CreateClient().PostAsJsonAsync($"{Pacientes}/buscar", busqueda)).StatusCode);
    }

    /// <summary>FR-009: ningún log, ni en nivel Trace, lleva el DNI.</summary>
    [Fact]
    public async Task El_DNI_no_queda_en_los_logs()
    {
        var admision = await ComoAsync(CodigoRol.PersonalAdmision);
        await EstadoIdentidadAsync(admision, "00987654");
        await admision.PostAsJsonAsync(Pacientes, Paciente("00987654"));
        await admision.PostAsJsonAsync($"{Pacientes}/buscar", new { busqueda = "00987654" });

        Assert.DoesNotContain(_fabrica.Logs.Lineas, m => m.Contains("00987654", StringComparison.Ordinal));
    }
}
