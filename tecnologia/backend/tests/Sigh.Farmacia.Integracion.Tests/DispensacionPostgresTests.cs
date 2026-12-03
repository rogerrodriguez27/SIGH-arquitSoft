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
using Sigh.Admision.Infraestructura;
using Sigh.Admision.Infraestructura.Persistencia;
using Sigh.Compartido.Errores;
using Sigh.Compartido.Eventos;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Tiempo;
using Sigh.Farmacia.Aplicacion.Dispensacion;
using Sigh.Farmacia.Aplicacion.Inventario;
using Sigh.Farmacia.Aplicacion.Publico;
using Sigh.Farmacia.Infraestructura;
using Sigh.Farmacia.Infraestructura.Persistencia;
using Sigh.Hce.Aplicacion.Fachada;
using Sigh.Hce.Aplicacion.Indicaciones;
using Sigh.Hce.Aplicacion.RegistrarAtencion;
using Sigh.Hce.Dominio.Entidades;
using Sigh.Hce.Infraestructura;
using Sigh.Hce.Infraestructura.Persistencia;
using Testcontainers.PostgreSql;

namespace Sigh.Farmacia.Integracion.Tests;

public sealed class FarmaciaFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _contenedor = new PostgreSqlBuilder("postgres:17").WithDatabase("sigh_oltp").Build();

    public ServiceProvider Servicios { get; private set; } = null!;
    public Profesional Usuario { get; private set; } = null!;
    public ReceptorStockBajo Receptor { get; } = new();

    public async Task InitializeAsync()
    {
        await _contenedor.StartAsync();
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:SighOltp"] = _contenedor.GetConnectionString() }).Build();
        Servicios = new ServiceCollection().AddLogging().AgregarModuloAdministracion(configuracion).AgregarModuloHce()
            .AgregarModuloAdmision(configuracion).AgregarModuloFarmacia(configuracion)
            .AddScoped<RegistrarAtencionCasoUso>().AddScoped<EmitirRecetaCasoUso>()
            .AddSingleton<IManejadorEvento<StockBajo>>(Receptor).BuildServiceProvider();

        await using var ambito = Servicios.CreateAsyncScope();
        var sp = ambito.ServiceProvider;
        DbContext[] contextos = [sp.GetRequiredService<AdministracionDbContext>(), sp.GetRequiredService<HceDbContext>(),
            sp.GetRequiredService<AdmisionDbContext>(), sp.GetRequiredService<FarmaciaDbContext>()];
        foreach (var contexto in contextos)
            await contexto.Database.MigrateAsync();
        await sp.GetRequiredService<CargaInicialCatalogos>().EjecutarAsync();
        var usuario = Sigh.Administracion.Dominio.Usuarios.Usuario.Crear("far01", "Usuario Ficticio", ContrasenaPropuesta.Crear("Clave2026"),
            [CodigoRol.Farmaceutico, CodigoRol.Medico], sp.GetRequiredService<IHasherContrasenas>(), sp.GetRequiredService<IReloj>());
        await sp.GetRequiredService<IRepositorioUsuarios>().AgregarAsync(usuario);
        Usuario = new Profesional(usuario.Id, usuario.NombreUsuario);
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

public sealed class ReceptorStockBajo : IManejadorEvento<StockBajo>
{
    public System.Collections.Concurrent.ConcurrentQueue<string> Codigos { get; } = new();

    public Task ManejarAsync(StockBajo evento, CancellationToken ct = default)
    {
        Codigos.Enqueue(evento.CodigoMedicamento);
        return Task.CompletedTask;
    }
}

/// <summary>Dispensación con PostgreSQL real: transacción entre HCE y Farmacia y concurrencia (SC-001).</summary>
[Trait("Category", "Integracion")]
public sealed class DispensacionPostgresTests(FarmaciaFixture bd) : IClassFixture<FarmaciaFixture>
{
    private static readonly DateOnly Vence = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(200);

    private string Medicamento(int posicion) =>
        (string)bd.SqlAsync($"SELECT codigo FROM administracion.catalogo_elementos WHERE tipo = 'Medicamento' ORDER BY codigo OFFSET {posicion} LIMIT 1").GetAwaiter().GetResult()!;

    private async Task<Guid> RecetaAsync(string medicamento, int cantidad)
    {
        var paciente = Guid.NewGuid();
        await using (var ambito = bd.Servicios.CreateAsyncScope())
        {
            await ambito.ServiceProvider.GetRequiredService<IUnidadDeTrabajo>().EjecutarEnTransaccionAsync(() =>
                ambito.ServiceProvider.GetRequiredService<IHceFachada>().AbrirHistoriaAsync(paciente, new ActorHce(bd.Usuario.Id, "Medico", "Admision")));
        }
        var atencion = await bd.PeticionAsync<RegistrarAtencionCasoUso, Guid>(c => c.EjecutarAsync(new(paciente, bd.Usuario, "Tos", ["J18.9"], "Reposo")));
        return await bd.PeticionAsync<EmitirRecetaCasoUso, Guid>(c => c.EjecutarAsync(atencion, bd.Usuario, [new(medicamento, "1", "Cada 8 horas", 3, cantidad)]));
    }

    private Task<MedicamentoDto> LoteAsync(string medicamento, int cantidad) => bd.PeticionAsync<InventarioCasoUso, MedicamentoDto>(
        c => c.RegistrarLoteAsync(medicamento, $"L{Guid.NewGuid():N}"[..8], Vence, cantidad, bd.Usuario.Id));

    private async Task<bool> DispensarAsync(Guid receta)
    {
        try
        {
            return await bd.PeticionAsync<RecetasCasoUso, bool>(async c => { await c.DispensarAsync(receta, bd.Usuario.Id); return true; });
        }
        catch (Exception e) when (e is ConflictoError or ReglaNegocioError)
        {
            return false;
        }
    }

    private async Task<int> StockAsync(string medicamento) =>
        Convert.ToInt32(await bd.SqlAsync($"SELECT sum(disponible) FROM farmacia.lotes WHERE codigo_medicamento = '{medicamento}'"));

    [Fact]
    public async Task Dispensa_descuenta_y_avisa_del_stock_bajo_al_cruzar_el_minimo()
    {
        var medicamento = Medicamento(0);
        await LoteAsync(medicamento, 25);

        Assert.True(await DispensarAsync(await RecetaAsync(medicamento, 10)));
        Assert.True(await DispensarAsync(await RecetaAsync(medicamento, 10)));

        Assert.Equal(5, await StockAsync(medicamento));
        Assert.Single(bd.Receptor.Codigos, c => c == medicamento);
        Assert.Equal(20L, await bd.SqlAsync($"SELECT sum(cantidad) FROM farmacia.dispensacion_salidas WHERE codigo_medicamento = '{medicamento}'"));
    }

    [Fact]
    public async Task Sin_stock_suficiente_la_receta_sigue_pendiente()
    {
        var medicamento = Medicamento(1);
        await LoteAsync(medicamento, 5);
        var receta = await RecetaAsync(medicamento, 6);

        Assert.False(await DispensarAsync(receta));

        Assert.Equal("Pendiente", await bd.SqlAsync($"SELECT estado FROM hce.recetas WHERE id = '{receta}'"));
        Assert.Equal(5, await StockAsync(medicamento));
        Assert.Equal(0L, await bd.SqlAsync($"SELECT count(*) FROM administracion.bitacora_accesos_hce b JOIN hce.recetas r ON r.historia_clinica_id = b.historia_id WHERE r.id = '{receta}' AND accion = 'DISPENSAR_RECETA'"));
    }

    [Fact]
    public async Task La_misma_receta_a_la_vez_se_dispensa_una_vez()
    {
        var medicamento = Medicamento(2);
        await LoteAsync(medicamento, 100);
        var receta = await RecetaAsync(medicamento, 10);

        Assert.Single(await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => DispensarAsync(receta))), r => r);
        Assert.Equal(90, await StockAsync(medicamento));
    }

    [Fact]
    public async Task Recetas_distintas_a_la_vez_nunca_dejan_stock_negativo()
    {
        var medicamento = Medicamento(3);
        await LoteAsync(medicamento, 25);
        var recetas = new List<Guid>();
        for (var i = 0; i < 6; i++)
            recetas.Add(await RecetaAsync(medicamento, 10));

        var exitos = (await Task.WhenAll(recetas.Select(DispensarAsync))).Count(r => r);

        Assert.InRange(exitos, 1, 2);
        Assert.Equal(25 - (10 * exitos), await StockAsync(medicamento));
        Assert.Equal((long)exitos, await bd.SqlAsync($"SELECT count(*) FROM hce.recetas WHERE estado = 'Dispensada' AND id IN ('{string.Join("','", recetas)}')"));
    }
}
