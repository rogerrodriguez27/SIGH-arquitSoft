using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sigh.Administracion.Infraestructura;
using Sigh.Compartido.Eventos;
using Sigh.Compartido.Persistencia;
using Sigh.Farmacia.Aplicacion.Publico;
using Sigh.Notificaciones.Aplicacion;
using Sigh.Notificaciones.Dominio.Contratos;
using Sigh.Notificaciones.Infraestructura;
using Sigh.Notificaciones.Infraestructura.Persistencia;
using Testcontainers.PostgreSql;

namespace Sigh.Notificaciones.Tests;

/// <summary>Bandeja y cola de envío con PostgreSQL real.</summary>
[Trait("Category", "Integracion")]
public sealed class NotificacionesPostgresTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _contenedor = new PostgreSqlBuilder("postgres:17").WithDatabase("sigh_oltp").Build();
    private ServiceProvider _servicios = null!;

    public async Task InitializeAsync()
    {
        await _contenedor.StartAsync();
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:SighOltp"] = _contenedor.GetConnectionString() }).Build();
        _servicios = new ServiceCollection().AddLogging().AgregarModuloAdministracion(configuracion).AgregarModuloNotificaciones(configuracion).BuildServiceProvider();
        await EnAmbitoAsync(async sp => { await sp.GetRequiredService<NotificacionesDbContext>().Database.MigrateAsync(); return 0; });
    }

    public async Task DisposeAsync()
    {
        await _servicios.DisposeAsync();
        await _contenedor.DisposeAsync();
    }

    private async Task<T> EnAmbitoAsync<T>(Func<IServiceProvider, Task<T>> operacion)
    {
        await using var ambito = _servicios.CreateAsyncScope();
        return await operacion(ambito.ServiceProvider);
    }

    private Task PublicarAsync(bool fallar = false) => EnAmbitoAsync(async sp =>
    {
        await sp.GetRequiredService<IUnidadDeTrabajo>().EjecutarEnTransaccionAsync(async () =>
        {
            await sp.GetRequiredService<IPublicadorEventos>().PublicarAsync(new StockBajo("MED-001"));
            if (fallar)
                throw new InvalidOperationException("la operación clínica se revierte");
        });
        return 0;
    });

    private Task<IReadOnlyList<NotificacionDto>> BandejaAsync(Guid usuario) =>
        EnAmbitoAsync(sp => sp.GetRequiredService<BandejaCasoUso>().ListarAsync(usuario, ["Farmaceutico"]));

    [Fact]
    public async Task El_aviso_se_confirma_o_revierte_con_la_operacion_y_se_toma_una_sola_vez()
    {
        var usuario = Guid.NewGuid();
        await Assert.ThrowsAsync<InvalidOperationException>(() => PublicarAsync(fallar: true));
        Assert.Empty(await BandejaAsync(usuario));

        for (var i = 0; i < 30; i++)
            await PublicarAsync();
        var bandeja = await BandejaAsync(usuario);
        Assert.Equal(30, bandeja.Count);

        for (var i = 0; i < 2; i++)                                  // marcar dos veces no falla
            await EnAmbitoAsync(async sp => { await sp.GetRequiredService<BandejaCasoUso>().MarcarLeidaAsync(bandeja[0].Id, usuario, ["Farmaceutico"]); return 0; });
        Assert.Single(await BandejaAsync(usuario), n => n.Leida);

        var tomadas = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => EnAmbitoAsync(sp =>
            sp.GetRequiredService<IRepositorioNotificaciones>().TomarPendientesAsync(10, DateTimeOffset.UtcNow))));
        var resto = await EnAmbitoAsync(sp => sp.GetRequiredService<IRepositorioNotificaciones>().TomarPendientesAsync(100, DateTimeOffset.UtcNow));
        var ids = tomadas.SelectMany(t => t).Concat(resto).Select(n => n.Id).ToList();
        Assert.Equal((30, 30), (ids.Count, ids.Distinct().Count()));
    }

    [Fact]
    public async Task Un_navegador_pertenece_al_ultimo_usuario_que_lo_suscribio()
    {
        const string navegador = "https://updates.push.services.mozilla.com/wpush/ficticio";
        var (primero, segundo) = (Guid.NewGuid(), Guid.NewGuid());
        foreach (var usuario in new[] { primero, segundo })
            await EnAmbitoAsync(async sp => { await sp.GetRequiredService<BandejaCasoUso>().SuscribirAsync(usuario, navegador, "p", "a"); return 0; });

        await EnAmbitoAsync(async sp => { await sp.GetRequiredService<BandejaCasoUso>().DarDeBajaAsync(primero, navegador); return 0; });
        Assert.Equal(segundo, Assert.Single(await EnAmbitoAsync(sp => sp.GetRequiredService<IRepositorioSuscripciones>().ObtenerDeUsuariosAsync([primero, segundo]))).UsuarioId);
    }
}
