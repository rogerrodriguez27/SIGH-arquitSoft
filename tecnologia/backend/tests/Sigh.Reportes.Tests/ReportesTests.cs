using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Sigh.Administracion.Infraestructura;
using Sigh.Compartido.Errores;
using Sigh.Compartido.Tiempo;
using Sigh.Reportes.Aplicacion;
using Sigh.Reportes.Dominio.Contratos;
using Sigh.Reportes.Dominio.Entidades;
using Sigh.Reportes.Infraestructura;
using Sigh.Reportes.Infraestructura.Persistencia;
using Testcontainers.PostgreSql;

namespace Sigh.Reportes.Tests;

/// <summary>Reportes y revisión de alertas (spec 007). Datos ficticios.</summary>
public sealed class ReportesTests
{
    private static readonly RelojSistema Reloj = new();
    private static readonly DateOnly Dia = new(2026, 12, 1);
    private static readonly FiltroCasos Filtro = new(Dia, Dia.AddDays(6), Periodo.Semana);

    [Fact]
    public async Task Exporta_un_CSV_que_Excel_abre_y_que_no_ejecuta_formulas()
    {
        var datos = new ReportesEnMemoria { Casos = { new(Dia, "A90", "Dengue; \"clásico\"", "=SUMA(1)", 9) } };

        var bytes = await new ReportesCasoUso(datos).ExportarAsync(Filtro);

        Assert.Equal(Encoding.UTF8.GetPreamble(), bytes[..3]);
        Assert.Contains("2026-12-01;\"A90\";\"Dengue; \"\"clásico\"\"\";\"'=SUMA(1)\";9", Encoding.UTF8.GetString(bytes));
    }

    [Fact]
    public async Task Rechaza_periodos_invertidos_o_excesivos()
    {
        var reportes = new ReportesCasoUso(new ReportesEnMemoria());
        await Assert.ThrowsAsync<ReglaNegocioError>(() => reportes.ConsultarAsync(Filtro with { Desde = Dia.AddDays(9) }));
        await Assert.ThrowsAsync<ReglaNegocioError>(() => reportes.ConsultarAsync(Filtro with { Desde = Dia.AddYears(-9) }));
    }

    [Fact]
    public async Task La_alerta_toma_el_estado_de_su_ultima_revision_y_conserva_el_historial()
    {
        var alerta = new AlertaDetectada(Guid.NewGuid(), "A90", "Dengue", "AYACUCHO", Dia, 9, 1, 4, DateTimeOffset.UtcNow);
        var datos = new ReportesEnMemoria { Alertas = { alerta } };
        var casoUso = new AlertasCasoUso(datos, datos, Reloj);
        Assert.Equal(EstadoAlerta.Pendiente, (await casoUso.ListarAsync())[0].Estado);

        await casoUso.RevisarAsync(alerta.Id, EstadoAlerta.EnRevision, null, Guid.NewGuid(), "epi01");
        await Task.Delay(5);
        await casoUso.RevisarAsync(alerta.Id, EstadoAlerta.Confirmada, "Brote confirmado", Guid.NewGuid(), "epi01");

        var revisada = (await casoUso.ListarAsync())[0];
        Assert.Equal((EstadoAlerta.Confirmada, 2), (revisada.Estado, revisada.Revisiones.Count));
        await Assert.ThrowsAsync<RecursoNoEncontradoError>(() => casoUso.RevisarAsync(Guid.NewGuid(), EstadoAlerta.EnRevision, null, Guid.NewGuid(), "e"));
        await Assert.ThrowsAsync<ReglaNegocioError>(() => casoUso.RevisarAsync(alerta.Id, EstadoAlerta.Pendiente, null, Guid.NewGuid(), "e"));
        await Assert.ThrowsAsync<ReglaNegocioError>(() => casoUso.RevisarAsync(alerta.Id, EstadoAlerta.Descartada, " ", Guid.NewGuid(), "e"));
    }
}

/// <summary>Consultas reales al datamart y revisiones inmutables, con PostgreSQL.</summary>
[Trait("Category", "Integracion")]
public sealed class ReportesPostgresTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _contenedor = new PostgreSqlBuilder("postgres:17").Build();
    private ServiceProvider _servicios = null!;

    public async Task InitializeAsync()
    {
        await _contenedor.StartAsync();
        _servicios = Servicios(_contenedor.GetConnectionString());
        await using var ambito = _servicios.CreateAsyncScope();
        await ambito.ServiceProvider.GetRequiredService<ReportesDbContext>().Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await _servicios.DisposeAsync();
        await _contenedor.DisposeAsync();
    }

    private ServiceProvider Servicios(string? olap)
    {
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:SighOltp"] = _contenedor.GetConnectionString(),
            ["ConnectionStrings:SighOlap"] = olap,
        }).Build();
        return new ServiceCollection().AddSingleton<IConfiguration>(configuracion).AddLogging().AgregarModuloAdministracion(configuracion).AgregarModuloReportes().BuildServiceProvider();
    }

    private async Task SqlAsync(string sql)
    {
        await using var conexion = new NpgsqlConnection(_contenedor.GetConnectionString());
        await conexion.OpenAsync();
        await new NpgsqlCommand(sql, conexion).ExecuteNonQueryAsync();
    }

    /// <summary>El mismo archivo que usa el despliegue (tecnologia/analitica/sql/datamart.sql).</summary>
    private async Task CrearDatamartAsync()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(carpeta.FullName, "analitica")))
            carpeta = carpeta.Parent!;
        await SqlAsync("CREATE ROLE sigh_alerta; CREATE ROLE sigh_lectura;");
        await SqlAsync(await File.ReadAllTextAsync(Path.Combine(carpeta.FullName, "analitica", "sql", "datamart.sql")));
        await SqlAsync("""
            INSERT INTO dw.dim_tiempo SELECT f, 2026, 4, 12, f FROM unnest(ARRAY['2026-12-01','2026-12-03','2026-11-02']::date[]) f;
            INSERT INTO dw.dim_diagnostico VALUES ('A90', 'Dengue', 'A90'), ('J18.9', 'Neumonía', 'J18');
            INSERT INTO dw.dim_zona VALUES ('AYACUCHO');
            INSERT INTO dw.hecho_diagnostico VALUES ('2026-12-01','A90','AYACUCHO','Femenino','18-29',3), ('2026-12-03','A90','AYACUCHO','Masculino','18-29',4),
                ('2026-12-03','J18.9','AYACUCHO','Masculino','60+',1), ('2026-11-02','A90','AYACUCHO','Masculino','60+',2);
            INSERT INTO dw.alertas (codigo_cie10, distrito, semana_inicio, casos, promedio, umbral) VALUES ('A90','AYACUCHO','2026-11-30',7,0.25,3.25);
            INSERT INTO dw.control_etl (desde, inicio, filas) VALUES ('2026-01-01', now(), 4);
            """);
    }

    [Fact]
    public async Task Agrupa_filtra_y_lee_las_alertas()
    {
        await CrearDatamartAsync();
        var datamart = _servicios.GetRequiredService<IConsultasDatamart>();
        var filtro = new FiltroCasos(new(2026, 11, 1), new(2026, 12, 31), Periodo.Semana);

        Assert.Equal([(new DateOnly(2026, 11, 30), "A90", 7), (new DateOnly(2026, 11, 30), "J18.9", 1), (new DateOnly(2026, 11, 2), "A90", 2)],
            (await datamart.ConsultarCasosAsync(filtro, 10)).Select(c => (c.Periodo, c.CodigoCie10, c.Casos)));
        Assert.Equal(1, Assert.Single(await datamart.ConsultarCasosAsync(filtro with { Codigo = "j18", Distrito = "ayacucho" }, 10)).Casos);
        Assert.Empty(await datamart.ConsultarCasosAsync(filtro with { Codigo = "%" }, 10));
        Assert.Equal(3, (await datamart.ConsultarCasosAsync(filtro with { Periodo = Periodo.Mes }, 10)).Count);
        Assert.Equal(2, (await datamart.ConsultarCasosAsync(filtro with { Periodo = Periodo.Dia }, 2)).Count);
        Assert.NotNull(await datamart.UltimaCargaAsync());

        var alerta = Assert.Single(await datamart.ConsultarAlertasAsync(10));
        Assert.True(await datamart.ExisteAlertaAsync(alerta.Id));
        await using var ambito = _servicios.CreateAsyncScope();
        var alertas = ambito.ServiceProvider.GetRequiredService<AlertasCasoUso>();
        await alertas.RevisarAsync(alerta.Id, EstadoAlerta.Descartada, "Error de registro", Guid.NewGuid(), "epi01");
        Assert.Equal(EstadoAlerta.Descartada, (await alertas.ListarAsync())[0].Estado);
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege,
            (await Assert.ThrowsAsync<PostgresException>(() => SqlAsync("UPDATE reportes.revisiones_alerta SET comentario = 'X'"))).SqlState);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x;Timeout=2")]
    public async Task Sin_datamart_el_error_es_controlado(string? olap)
    {
        await using var servicios = Servicios(olap);
        await Assert.ThrowsAsync<ConflictoError>(() => servicios.GetRequiredService<IConsultasDatamart>().UltimaCargaAsync());
    }

    [Fact]
    public async Task Antes_de_la_primera_preparacion_el_error_es_controlado() =>
        await Assert.ThrowsAsync<ConflictoError>(() => _servicios.GetRequiredService<IConsultasDatamart>().ConsultarAlertasAsync(1));
}
