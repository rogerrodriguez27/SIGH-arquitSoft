using Sigh.Administracion.Aplicacion.Catalogos;
using Sigh.Administracion.Aplicacion.Catalogos.BuscarCatalogo;
using Sigh.Administracion.Aplicacion.Catalogos.GestionarCatalogos;
using Sigh.Administracion.Aplicacion.Publico;
using Sigh.Administracion.Aplicacion.Tests.Dobles;
using Sigh.Administracion.Dominio.Catalogos;
using Sigh.Administracion.Dominio.Seguridad;
using Sigh.Administracion.Infraestructura.Persistencia;
using Sigh.Compartido.Cache;
using Sigh.Compartido.Errores;

namespace Sigh.Administracion.Aplicacion.Tests.Catalogos;

/// <summary>Casos de uso de los catálogos (spec 002, historias 1 a 3).</summary>
public sealed class CatalogosCasosUsoTests
{
    private sealed class CacheFalsa : ICacheCompartida
    {
        public Dictionary<string, string> Datos { get; } = [];
        public Task<string?> ObtenerAsync(string clave) => Task.FromResult(Datos.GetValueOrDefault(clave));
        public Task GuardarAsync(string clave, string valor, TimeSpan duracion) { Datos[clave] = valor; return Task.CompletedTask; }
        public Task EliminarAsync(string clave) { Datos.Remove(clave); return Task.CompletedTask; }
    }

    private readonly RepositorioCatalogosEnMemoria _catalogos = new();
    private readonly RepositorioEventosSeguridadEnMemoria _eventos = new();
    private readonly CacheFalsa _cache = new();
    private readonly Guid _admin = Guid.NewGuid();

    private GestionarCatalogosCasoUso Gestion() => new(_catalogos, _eventos, _cache, RelojFijo.Nuevo());

    [Fact]
    public async Task Registrar_guarda_el_elemento_y_el_evento()
    {
        var creado = await Gestion().RegistrarAsync(_admin, TipoCatalogo.Cie10, "j18.9", new("Neumonía"));

        Assert.Equal("J18.9", creado.Codigo);
        var evento = Assert.Single(_eventos.Eventos);
        Assert.Equal(TipoEventoSeguridad.CatalogoModificado, evento.Tipo);
        Assert.Equal(_admin, evento.ActorId);
        Assert.Equal("Cie10 J18.9 registrado", evento.Detalle);
    }

    [Fact]
    public async Task Registrar_rechaza_un_codigo_repetido_solo_dentro_del_mismo_catalogo()
    {
        await Gestion().RegistrarAsync(_admin, TipoCatalogo.Examen, "X-01", new("Glucosa"));

        await Assert.ThrowsAsync<ConflictoError>(() => Gestion().RegistrarAsync(_admin, TipoCatalogo.Examen, " x-01", new("Otro")));
        await Gestion().RegistrarAsync(_admin, TipoCatalogo.Medicamento, "X-01", new("Paracetamol", "Tableta", "500 mg"));
    }

    [Fact]
    public async Task Cada_cambio_borra_la_clave_de_la_cache()
    {
        await Gestion().RegistrarAsync(_admin, TipoCatalogo.Cie10, "J18", new("Neumonía"));
        var clave = ClavesCache.Catalogo(nameof(TipoCatalogoPublico.Cie10), "j18");

        _cache.Datos[clave] = "viejo";
        await Gestion().EditarAsync(_admin, TipoCatalogo.Cie10, "J18", new("Neumonía adquirida"));
        Assert.DoesNotContain(clave, _cache.Datos.Keys);

        _cache.Datos[clave] = "viejo";
        await Gestion().CambiarEstadoAsync(_admin, TipoCatalogo.Cie10, "J18", activo: false);
        Assert.DoesNotContain(clave, _cache.Datos.Keys);
    }

    [Fact]
    public async Task Un_elemento_inexistente_responde_no_encontrado() =>
        await Assert.ThrowsAsync<RecursoNoEncontradoError>(() =>
            Gestion().EditarAsync(_admin, TipoCatalogo.Cie10, "Z99", new("Nada")));

    [Fact]
    public async Task Buscar_ignora_tildes_y_mayusculas_y_oculta_los_desactivados()
    {
        await Gestion().RegistrarAsync(_admin, TipoCatalogo.Cie10, "J18", new("Neumonía"));
        await Gestion().RegistrarAsync(_admin, TipoCatalogo.Cie10, "J15", new("Neumonía bacteriana"));
        await Gestion().CambiarEstadoAsync(_admin, TipoCatalogo.Cie10, "J15", activo: false);
        var buscar = new BuscarCatalogoCasoUso(_catalogos);

        Assert.Equal("J18", Assert.Single((await buscar.EjecutarAsync(TipoCatalogo.Cie10, "NEUMONIA", false, 1, 20)).Elementos).Codigo);
        Assert.Equal(2, (await buscar.EjecutarAsync(TipoCatalogo.Cie10, "neumonía", true, 1, 20)).Total);
        await Assert.ThrowsAsync<ReglaNegocioError>(() => buscar.EjecutarAsync(TipoCatalogo.Cie10, null, false, 1, 101));
    }

    [Fact]
    public async Task El_servicio_publico_solo_devuelve_elementos_activos()
    {
        await Gestion().RegistrarAsync(_admin, TipoCatalogo.Cie10, "J18", new("Neumonía"));
        IServicioCatalogos servicio = new ServicioCatalogos(_catalogos);

        Assert.Equal("Neumonía", (await servicio.ObtenerActivoAsync(TipoCatalogoPublico.Cie10, " j18 "))?.Descripcion);
        Assert.Null(await servicio.ObtenerActivoAsync(TipoCatalogoPublico.Cie10, "Z99"));

        await Gestion().CambiarEstadoAsync(_admin, TipoCatalogo.Cie10, "J18", activo: false);
        Assert.Null(await servicio.ObtenerActivoAsync(TipoCatalogoPublico.Cie10, "J18"));
    }

    [Fact]
    public void Los_tipos_publicos_coinciden_con_los_del_dominio() =>
        Assert.Equal(Enum.GetNames<TipoCatalogo>(), Enum.GetNames<TipoCatalogoPublico>());
}
