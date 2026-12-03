using Microsoft.Extensions.Logging.Abstractions;
using Sigh.Administracion.Dominio.Catalogos;
using Sigh.Administracion.Infraestructura.Catalogos;
using Sigh.Administracion.Infraestructura.Persistencia;
using Sigh.Administracion.Integracion.Tests.Soporte;
using Sigh.Compartido.Cache;
using Sigh.Compartido.Errores;
using StackExchange.Redis;
using Testcontainers.Redis;

namespace Sigh.Administracion.Integracion.Tests.Catalogos;

/// <summary>Catálogos con PostgreSQL y Redis reales (spec 002, FR-009, FR-011, SC-003).</summary>
[Trait("Category", "Integracion")]
public sealed class CatalogosTests(PostgresFixture bd) : IClassFixture<PostgresFixture>
{
    [Fact]
    public void La_carga_inicial_cumple_las_cantidades_de_la_spec()
    {
        var elementos = CargaInicialCatalogos.Leer();

        Assert.True(elementos.Count(e => e.Tipo == TipoCatalogo.Cie10) >= 300);
        Assert.True(elementos.Count(e => e.Tipo == TipoCatalogo.Medicamento) >= 30);
        Assert.True(elementos.Count(e => e.Tipo == TipoCatalogo.Examen) >= 25);
        Assert.Equal(elementos.Count, elementos.Select(e => (e.Tipo, e.Codigo)).Distinct().Count());
    }

    [Fact]
    public async Task Carga_solo_lo_que_falta_busca_sin_tildes_y_detecta_conflictos()
    {
        await using (var contexto = bd.CrearContexto())
            Assert.True(await new CargaInicialCatalogos(new RepositorioCatalogosEfCore(contexto)).EjecutarAsync() > 100);
        await using (var contexto = bd.CrearContexto())
            Assert.Equal(0, await new CargaInicialCatalogos(new RepositorioCatalogosEfCore(contexto)).EjecutarAsync());

        await using (var contexto = bd.CrearContexto())
        {
            var repositorio = new RepositorioCatalogosEfCore(contexto);
            var editado = (await repositorio.ObtenerAsync(TipoCatalogo.Cie10, "A90"))!;
            editado.Desactivar();
            await repositorio.ActualizarAsync(editado);
            contexto.Remove((await repositorio.ObtenerAsync(TipoCatalogo.Cie10, "W54"))!);      // como si fuera un código nuevo
            await contexto.SaveChangesAsync();
            Assert.Equal(1, await new CargaInicialCatalogos(repositorio).EjecutarAsync());
            Assert.False((await repositorio.ObtenerAsync(TipoCatalogo.Cie10, "A90"))!.Activo);
        }

        await using var a = bd.CrearContexto();
        await using var b = bd.CrearContexto();
        var (repoA, repoB) = (new RepositorioCatalogosEfCore(a), new RepositorioCatalogosEfCore(b));

        Assert.Equal(["E10.9", "E11.9"], (await repoA.BuscarAsync(TipoCatalogo.Cie10, "mencion diabetes insulinodependiente", false, 1, 20)).Elementos.Select(e => e.Codigo));
        Assert.Equal(0, (await repoA.BuscarAsync(TipoCatalogo.Cie10, "%", false, 1, 20)).Total);

        var copiaA = (await repoA.ObtenerAsync(TipoCatalogo.Cie10, "R51"))!;
        var copiaB = (await repoB.ObtenerAsync(TipoCatalogo.Cie10, "R51"))!;
        copiaA.Editar(new("Cefalea intensa"));
        await repoA.ActualizarAsync(copiaA);
        copiaB.Desactivar();
        await Assert.ThrowsAsync<ConflictoError>(() => repoB.ActualizarAsync(copiaB));
    }

    [Fact]
    public async Task La_cache_funciona_y_si_Redis_se_cae_no_lanza_errores()
    {
        var contenedor = new RedisBuilder("redis:8-alpine").Build();
        await contenedor.StartAsync();
        var opciones = ConfigurationOptions.Parse(contenedor.GetConnectionString());
        (opciones.AbortOnConnectFail, opciones.AsyncTimeout) = (false, 1000);
        await using var redis = await ConnectionMultiplexer.ConnectAsync(opciones);
        var cache = new CacheRedis(redis, NullLogger<CacheRedis>.Instance);
        var clave = ClavesCache.Catalogo("Cie10", " j18 ");

        await cache.GuardarAsync(clave, "valor", TimeSpan.FromMinutes(1));
        Assert.Equal("valor", await cache.ObtenerAsync("sigh:catalogo:v1:cie10:J18"));
        await cache.EliminarAsync(clave);
        Assert.Null(await cache.ObtenerAsync(clave));

        await contenedor.DisposeAsync();                              // caída de Redis
        Assert.Null(await cache.ObtenerAsync(clave));
        await cache.GuardarAsync(clave, "valor", TimeSpan.FromMinutes(1));
        await cache.EliminarAsync(clave);
    }
}
