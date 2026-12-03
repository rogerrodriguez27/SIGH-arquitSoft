using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Sigh.Administracion.Dominio.Contratos;
using Sigh.Administracion.Dominio.Roles;
using Sigh.Administracion.Dominio.Usuarios;
using Sigh.Administracion.Infraestructura;
using Sigh.Administracion.Infraestructura.Persistencia;
using Sigh.Admision.Aplicacion.Ingresos;
using Sigh.Admision.Aplicacion.Pacientes;
using Sigh.Admision.Aplicacion.Publico;
using Sigh.Admision.Dominio.Contratos;
using Sigh.Admision.Dominio.Entidades;
using Sigh.Admision.Infraestructura;
using Sigh.Admision.Infraestructura.Identidad;
using Sigh.Admision.Infraestructura.Persistencia;
using Sigh.Compartido.Errores;
using Sigh.Compartido.Tiempo;
using Sigh.Hce.Infraestructura;
using Sigh.Hce.Infraestructura.Persistencia;
using Testcontainers.PostgreSql;

namespace Sigh.Admision.Integracion.Tests;

/// <summary>PostgreSQL 17 real con los módulos Administración, HCE y Admisión, e identidad simulada.</summary>
public sealed class AdmisionFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _contenedor = new PostgreSqlBuilder("postgres:17").WithDatabase("sigh_oltp").Build();

    public ServiceProvider Servicios { get; private set; } = null!;
    public AdaptadorIdentidadSimulado Identidad { get; } = new();
    public Actor Actor { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _contenedor.StartAsync();
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:SighOltp"] = _contenedor.GetConnectionString() }).Build();
        var services = new ServiceCollection().AddLogging().AgregarModuloAdministracion(configuracion).AgregarModuloHce().AgregarModuloAdmision(configuracion);
        services.RemoveAll<IServicioIdentidad>();
        services.AddSingleton<IServicioIdentidad>(Identidad);
        Servicios = services.BuildServiceProvider();

        await using var ambito = Servicios.CreateAsyncScope();
        var sp = ambito.ServiceProvider;
        await sp.GetRequiredService<AdministracionDbContext>().Database.MigrateAsync();
        await sp.GetRequiredService<HceDbContext>().Database.MigrateAsync();
        await sp.GetRequiredService<AdmisionDbContext>().Database.MigrateAsync();
        var usuario = Usuario.Crear("adm01", "Usuario Ficticio", ContrasenaPropuesta.Crear("Clave2026"), [CodigoRol.EnfermeroTriaje],
            sp.GetRequiredService<IHasherContrasenas>(), sp.GetRequiredService<IReloj>());
        await sp.GetRequiredService<IRepositorioUsuarios>().AgregarAsync(usuario);
        Actor = new Actor(usuario.Id, usuario.NombreUsuario, "EnfermeroTriaje");
    }

    public async Task DisposeAsync()
    {
        await Servicios.DisposeAsync();
        await _contenedor.DisposeAsync();
    }

    public async Task<T> PeticionAsync<TServicio, T>(Func<TServicio, Task<T>> operacion) where TServicio : notnull
    {
        await using var ambito = Servicios.CreateAsyncScope();
        return await operacion(ambito.ServiceProvider.GetRequiredService<TServicio>());
    }

    public async Task<object?> SqlAsync(string sql)
    {
        await using var conexion = new NpgsqlConnection(_contenedor.GetConnectionString());
        await conexion.OpenAsync();
        return await new NpgsqlCommand(sql, conexion).ExecuteScalarAsync();
    }
}

[Trait("Category", "Integracion")]
public sealed class AdmisionPostgresTests(AdmisionFixture bd) : IClassFixture<AdmisionFixture>
{
    private static int _dni = 10;
    private static string NuevoDni() => $"{Interlocked.Increment(ref _dni):00000000}";

    private Task<PacienteDto> RegistrarAsync(string dni, bool manual = true, string nombres = "Ana") =>
        bd.PeticionAsync<RegistrarPacienteCasoUso, PacienteDto>(c => c.EjecutarAsync(new(
            new DatosPaciente(TipoDocumento.Dni, dni, nombres, "Ficticia", "Prueba", Sexo.Femenino, null, "Ayacucho", null), manual, bd.Actor)));

    private Task<IngresoDto> IngresarAsync(Guid paciente) =>
        bd.PeticionAsync<GestionarIngresosCasoUso, IngresoDto>(c => c.RegistrarAsync(paciente, TipoIngreso.Emergencia, bd.Actor));

    private Task<int> TriajeAsync(Guid ingreso, Prioridad prioridad) => bd.PeticionAsync<TriajeCasoUso, int>(async c =>
    {
        await c.RegistrarAsync(ingreso, new SignosVitales(38.5m, 90, 20, 120, 80, 97, null, null), "Fiebre", prioridad, bd.Actor);
        return 0;
    });

    [Fact]
    public async Task Registra_busca_ingresa_hace_triaje_y_ordena_la_cola()
    {
        var primero = await RegistrarAsync(NuevoDni(), nombres: "Beatriz");
        var segundo = await RegistrarAsync(NuevoDni());
        Assert.Equal(primero.Id, Assert.Single(await bd.PeticionAsync<BuscarPacientesCasoUso, IReadOnlyList<PacienteDto>>(c => c.EjecutarAsync("ficticia beatríz"))).Id);
        Assert.Single(await bd.PeticionAsync<BuscarPacientesCasoUso, IReadOnlyList<PacienteDto>>(c => c.EjecutarAsync(segundo.NumeroHistoria)));

        var leve = await IngresarAsync(primero.Id);
        var grave = await IngresarAsync(segundo.Id);
        await TriajeAsync(leve.Id, Prioridad.IV);
        await TriajeAsync(grave.Id, Prioridad.I);

        var cola = await bd.PeticionAsync<GestionarIngresosCasoUso, IReadOnlyList<IngresoDto>>(c => c.ListarAsync(EstadoIngreso.EnCola));
        Assert.Equal([grave.Id, leve.Id], cola.Select(i => i.Id).Where(id => id == grave.Id || id == leve.Id));
        var triaje = Assert.Single(await bd.PeticionAsync<TriajeCasoUso, IReadOnlyList<TriajeDto>>(c => c.ConsultarAsync(segundo.Id, bd.Actor)));
        Assert.Equal((38.5m, "Fiebre"), (triaje.Signos.Temperatura, triaje.Motivo));
        Assert.Equal(segundo.NumeroHistoria, (await bd.PeticionAsync<IPacientesFachada, IReadOnlyDictionary<Guid, PacientePublico>>(
            f => f.ObtenerAsync([segundo.Id])))[segundo.Id].NumeroHistoria);
        Assert.Equal(4L, await bd.SqlAsync($"SELECT count(*) FROM administracion.bitacora_accesos_hce b JOIN admision.pacientes p ON p.historia_id = b.historia_id WHERE p.id = '{segundo.Id}'"));
    }

    [Fact]
    public async Task De_varios_registros_simultaneos_del_mismo_DNI_queda_uno_y_una_sola_historia()
    {
        var dni = NuevoDni();
        var antes = (long)(await bd.SqlAsync("SELECT count(*) FROM hce.historias_clinicas"))!;

        var exitos = await Task.WhenAll(Enumerable.Range(0, 6).Select(async _ =>
        {
            try { await RegistrarAsync(dni); return 1; }
            catch (ConflictoError) { return 0; }
        }));

        Assert.Equal(1, exitos.Sum());
        Assert.Equal(1L, await bd.SqlAsync($"SELECT count(*) FROM admision.pacientes WHERE numero_documento = '{dni}'"));
        Assert.Equal(0L, await bd.SqlAsync("SELECT count(*) FROM hce.historias_clinicas h WHERE NOT EXISTS (SELECT 1 FROM admision.pacientes p WHERE p.id = h.paciente_id)"));
        Assert.True((long)(await bd.SqlAsync("SELECT count(*) FROM hce.historias_clinicas"))! > antes);
    }

    [Fact]
    public async Task Un_paciente_tiene_un_solo_ingreso_abierto_y_un_solo_medico_lo_atiende()
    {
        var ingreso = await IngresarAsync((await RegistrarAsync(NuevoDni())).Id);
        await Assert.ThrowsAsync<ConflictoError>(() => IngresarAsync(ingreso.PacienteId));
        await TriajeAsync(ingreso.Id, Prioridad.III);

        var exitos = await Task.WhenAll(Enumerable.Range(0, 6).Select(async _ =>
        {
            try { await bd.PeticionAsync<GestionarIngresosCasoUso, Guid>(c => c.AtenderAsync(ingreso.Id, bd.Actor)); return 1; }
            catch (Exception e) when (e is ConflictoError or ReglaNegocioError) { return 0; }
        }));

        Assert.Equal(1, exitos.Sum());
        Assert.NotEqual(ingreso.Id, (await IngresarAsync(ingreso.PacienteId)).Id);          // cerrado: puede volver a ingresar
    }

    [Fact]
    public async Task El_triaje_no_se_modifica_con_SQL()
    {
        await TriajeAsync((await IngresarAsync((await RegistrarAsync(NuevoDni())).Id)).Id, Prioridad.II);

        foreach (var sql in new[] { "UPDATE admision.triajes SET motivo = 'X'", "DELETE FROM admision.triajes", "DELETE FROM admision.pacientes" })
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, (await Assert.ThrowsAsync<PostgresException>(() => bd.SqlAsync(sql))).SqlState);
    }
}
