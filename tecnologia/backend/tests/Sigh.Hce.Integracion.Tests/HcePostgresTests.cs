using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Sigh.Administracion.Dominio.Contratos;
using Sigh.Administracion.Dominio.Roles;
using Sigh.Administracion.Dominio.Usuarios;
using Sigh.Administracion.Infraestructura;
using Sigh.Administracion.Infraestructura.Catalogos;
using Sigh.Administracion.Infraestructura.Persistencia;
using Sigh.Compartido.Errores;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Tiempo;
using Sigh.Hce.Aplicacion.Atenciones;
using Sigh.Hce.Aplicacion.ConsultarHistoria;
using Sigh.Hce.Aplicacion.Fachada;
using Sigh.Hce.Aplicacion.Indicaciones;
using Sigh.Hce.Aplicacion.RegistrarAtencion;
using Sigh.Hce.Dominio.Entidades;
using Sigh.Hce.Infraestructura;
using Sigh.Hce.Infraestructura.Persistencia;
using Testcontainers.PostgreSql;

namespace Sigh.Hce.Integracion.Tests;

/// <summary>PostgreSQL 17 real con las migraciones de Administración y de la HCE, y el registro de la API.</summary>
public sealed class HceFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _contenedor = new PostgreSqlBuilder("postgres:17").WithDatabase("sigh_oltp").Build();

    public ServiceProvider Servicios { get; private set; } = null!;
    public string CadenaConexion => _contenedor.GetConnectionString();
    public Profesional Medico { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _contenedor.StartAsync();
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:SighOltp"] = CadenaConexion }).Build();
        Servicios = new ServiceCollection().AddLogging().AgregarModuloAdministracion(configuracion).AgregarModuloHce()
            .AddScoped<RegistrarAtencionCasoUso>().AddScoped<AgregarNotaCorreccionCasoUso>().AddScoped<AgregarAntecedenteCasoUso>()
            .AddScoped<EmitirRecetaCasoUso>().AddScoped<SolicitarExamenesCasoUso>().AddScoped<ConsultarHistoriaCasoUso>()
            .BuildServiceProvider();

        await using var ambito = Servicios.CreateAsyncScope();
        var sp = ambito.ServiceProvider;
        await sp.GetRequiredService<AdministracionDbContext>().Database.MigrateAsync();
        await sp.GetRequiredService<HceDbContext>().Database.MigrateAsync();
        await sp.GetRequiredService<CargaInicialCatalogos>().EjecutarAsync();
        var usuario = Usuario.Crear("med01", "Médico Ficticio", ContrasenaPropuesta.Crear("Clave2026"), [CodigoRol.Medico],
            sp.GetRequiredService<IHasherContrasenas>(), sp.GetRequiredService<IReloj>());
        await sp.GetRequiredService<IRepositorioUsuarios>().AgregarAsync(usuario);
        Medico = new Profesional(usuario.Id, usuario.NombreUsuario);
    }

    public async Task DisposeAsync()
    {
        await Servicios.DisposeAsync();
        await _contenedor.DisposeAsync();
    }

    /// <summary>Ejecuta la operación en un ámbito propio, como una petición HTTP.</summary>
    public async Task<T> PeticionAsync<T>(Func<IServiceProvider, Task<T>> operacion)
    {
        await using var ambito = Servicios.CreateAsyncScope();
        return await operacion(ambito.ServiceProvider);
    }

    public Task<T> FachadaAsync<T>(Func<IHceFachada, Task<T>> operacion) => PeticionAsync(async sp =>
    {
        T resultado = default!;
        await sp.GetRequiredService<IUnidadDeTrabajo>().EjecutarEnTransaccionAsync(
            async () => resultado = await operacion(sp.GetRequiredService<IHceFachada>()));
        return resultado;
    });

    public async Task<object?> SqlAsync(string sql)
    {
        await using var conexion = new NpgsqlConnection(CadenaConexion);
        await conexion.OpenAsync();
        return await new NpgsqlCommand(sql, conexion).ExecuteScalarAsync();
    }
}

[Trait("Category", "Integracion")]
public sealed class HcePostgresTests(HceFixture bd) : IClassFixture<HceFixture>
{
    private ActorHce Actor => new(bd.Medico.Id, "Medico", "Admision");

    private async Task<(Guid Paciente, Guid Atencion, Guid Receta, Guid Orden)> HistoriaCompletaAsync()
    {
        var paciente = Guid.NewGuid();
        await bd.FachadaAsync(f => f.AbrirHistoriaAsync(paciente, Actor));
        await bd.PeticionAsync(sp => sp.GetRequiredService<AgregarAntecedenteCasoUso>().EjecutarAsync(paciente, bd.Medico, "Asma"));
        var atencion = await bd.PeticionAsync(sp => sp.GetRequiredService<RegistrarAtencionCasoUso>()
            .EjecutarAsync(new(paciente, bd.Medico, "Tos y fiebre", [Codigo("Cie10")], "Reposo")));
        await bd.PeticionAsync(sp => sp.GetRequiredService<AgregarNotaCorreccionCasoUso>().EjecutarAsync(atencion, bd.Medico, "Corrección"));
        var receta = await bd.PeticionAsync(sp => sp.GetRequiredService<EmitirRecetaCasoUso>()
            .EjecutarAsync(atencion, bd.Medico, [new(Codigo("Medicamento"), "1 tableta", "Cada 8 horas", 3, 9)]));
        var orden = await bd.PeticionAsync(sp => sp.GetRequiredService<SolicitarExamenesCasoUso>()
            .EjecutarAsync(atencion, bd.Medico, [Codigo("Examen")]));
        return (paciente, atencion, receta, orden);
    }

    private string Codigo(string tipo) =>
        (string)bd.SqlAsync($"SELECT codigo FROM administracion.catalogo_elementos WHERE tipo = '{tipo}' ORDER BY codigo LIMIT 1").GetAwaiter().GetResult()!;

    [Fact]
    public async Task Guarda_y_consulta_la_historia_completa_con_su_bitacora()
    {
        var h = await HistoriaCompletaAsync();
        await bd.FachadaAsync(f => f.MarcarRecetaDispensadaAsync(h.Receta, Actor));
        await bd.FachadaAsync(f => f.VincularResultadosAsync(h.Orden, [new(Codigo("Examen"), "13.5", "Normal")], Actor));

        var historia = await bd.PeticionAsync(sp => sp.GetRequiredService<ConsultarHistoriaCasoUso>().EjecutarAsync(h.Paciente, bd.Medico));

        Assert.Matches("^HC-[0-9]{8}$", historia.Numero);
        Assert.Single(historia.Antecedentes);
        var atencion = Assert.Single(historia.Atenciones);
        Assert.Single(atencion.Diagnosticos);
        Assert.Single(atencion.Notas);
        Assert.Equal(EstadoReceta.Dispensada, Assert.Single(atencion.Recetas).Estado);
        Assert.Equal("13.5", Assert.Single(Assert.Single(atencion.Ordenes).Resultados).Valor);
        Assert.Equal(9L, await bd.SqlAsync($"SELECT count(*) FROM administracion.bitacora_accesos_hce WHERE historia_id = '{historia.Id}'"));
    }

    /// <summary>EQ-05: ningún registro firmado se modifica ni elimina, tampoco con SQL directo.</summary>
    [Theory]
    [InlineData("historias_clinicas", "numero = 'X'")]
    [InlineData("antecedentes", "descripcion = 'X'")]
    [InlineData("atenciones", "evolucion = 'X'")]
    [InlineData("atencion_diagnosticos", "descripcion = 'X'")]
    [InlineData("notas_correccion", "texto = 'X'")]
    [InlineData("receta_items", "cantidad = 1")]
    [InlineData("orden_examenes", "descripcion = 'X'")]
    [InlineData("resultados", "valor = 'X'")]
    [InlineData("recetas", "medico_nombre = 'X'")]
    [InlineData("ordenes", "medico_nombre = 'X'")]
    public async Task La_base_rechaza_modificar_eliminar_y_truncar(string tabla, string cambio)
    {
        await HistoriaCompletaAsync();
        foreach (var sql in new[] { $"UPDATE hce.{tabla} SET {cambio}", $"DELETE FROM hce.{tabla}", $"TRUNCATE hce.{tabla} CASCADE" })
        {
            var error = await Assert.ThrowsAsync<PostgresException>(() => bd.SqlAsync(sql));
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
        }
    }

    [Fact]
    public async Task Una_receta_dispensada_no_vuelve_a_pendiente_con_SQL()
    {
        var h = await HistoriaCompletaAsync();
        await bd.FachadaAsync(f => f.MarcarRecetaDispensadaAsync(h.Receta, Actor));

        await Assert.ThrowsAsync<PostgresException>(() => bd.SqlAsync($"UPDATE hce.recetas SET estado = 'Pendiente' WHERE id = '{h.Receta}'"));
    }

    [Fact]
    public async Task Si_la_bitacora_falla_la_atencion_no_se_guarda()
    {
        var paciente = Guid.NewGuid();
        await bd.FachadaAsync(f => f.AbrirHistoriaAsync(paciente, Actor));
        var inexistente = new Profesional(Guid.NewGuid(), "nadie");            // la bitácora rechaza al usuario que no existe

        await Assert.ThrowsAsync<ArgumentException>(() => bd.PeticionAsync(sp => sp.GetRequiredService<RegistrarAtencionCasoUso>()
            .EjecutarAsync(new(paciente, inexistente, "Tos", [Codigo("Cie10")], "Reposo"))));

        Assert.Equal(0L, await bd.SqlAsync($"SELECT count(*) FROM hce.atenciones WHERE medico_id = '{inexistente.Id}'"));
    }

    [Fact]
    public async Task De_varias_dispensaciones_simultaneas_solo_una_se_confirma()
    {
        var h = await HistoriaCompletaAsync();

        var resultados = await Task.WhenAll(Enumerable.Range(0, 8).Select(async _ =>
        {
            try
            {
                await bd.FachadaAsync(f => f.MarcarRecetaDispensadaAsync(h.Receta, Actor));
                return true;
            }
            catch (Exception e) when (e is ConflictoError or ReglaNegocioError)
            {
                return false;
            }
        }));

        Assert.Single(resultados, r => r);
    }

    [Fact]
    public async Task Dos_aperturas_simultaneas_dejan_una_sola_historia()
    {
        var paciente = Guid.NewGuid();
        await Task.WhenAll(Enumerable.Range(0, 5).Select(async _ =>
        {
            try { await bd.FachadaAsync(f => f.AbrirHistoriaAsync(paciente, Actor)); }
            catch (ConflictoError) { /* otra apertura ganó */ }
        }));

        Assert.Equal(1L, await bd.SqlAsync($"SELECT count(*) FROM hce.historias_clinicas WHERE paciente_id = '{paciente}'"));
    }
}
