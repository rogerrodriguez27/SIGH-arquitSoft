using Sigh.Compartido.Cache;
using Sigh.Compartido.Errores;
using Sigh.Hce.Aplicacion.Atenciones;
using Sigh.Hce.Aplicacion.Auditoria;
using Sigh.Hce.Aplicacion.ConsultarHistoria;
using Sigh.Hce.Aplicacion.Fachada;
using Sigh.Hce.Aplicacion.RegistrarAtencion;
using Sigh.Hce.Dominio.Entidades;
using Sigh.Hce.Infraestructura.Catalogos;

namespace Sigh.Hce.Aplicacion.Tests;

public sealed class CasosUsoHceTests
{
    private static readonly ActorHce Farmaceutico = new(Guid.NewGuid(), "Farmaceutico", "Farmacia");
    private static readonly ActorHce Laboratorista = new(Guid.NewGuid(), "PersonalLaboratorio", "Laboratorio");
    private readonly EscenarioHce _e = new();

    private async Task<T> EnTransaccion<T>(Func<Task<T>> operacion)
    {
        T resultado = default!;
        await _e.Unidad.EjecutarEnTransaccionAsync(async () => resultado = await operacion());
        return resultado;
    }

    [Fact]
    public async Task Registrar_una_atencion_la_firma_y_la_audita()
    {
        var id = await _e.AtencionAsync();

        var atencion = await _e.Historias.ObtenerAtencionAsync(id);
        Assert.Equal(EstadoAtencion.Firmada, atencion!.Estado);
        Assert.Equal((AccionesHce.RegistrarAtencion, atencion.HistoriaClinicaId, "Hce", true), Assert.Single(_e.Bitacora.Entradas));
    }

    [Fact]
    public async Task Sin_historia_sin_diagnostico_o_con_codigo_invalido_no_se_audita_como_registrada()
    {
        var comando = new RegistrarAtencionComando(_e.PacienteId, EscenarioHce.Medico, "Tos", ["J18.9"], "Reposo");

        await Assert.ThrowsAsync<RecursoNoEncontradoError>(() => _e.RegistrarAtencion.EjecutarAsync(comando with { PacienteId = Guid.NewGuid() }));
        await Assert.ThrowsAsync<ReglaNegocioError>(() => _e.RegistrarAtencion.EjecutarAsync(comando with { CodigosCie10 = [] }));
        await Assert.ThrowsAsync<ReglaNegocioError>(() => _e.RegistrarAtencion.EjecutarAsync(comando with { CodigosCie10 = ["X"] }));
        Assert.Empty(_e.Bitacora.Entradas);
    }

    [Fact]
    public async Task La_consulta_devuelve_todo_de_lo_mas_reciente_a_lo_mas_antiguo_y_se_audita()
    {
        var primera = await _e.AtencionAsync();
        await Task.Delay(5);
        var segunda = await _e.AtencionAsync();
        var receta = await _e.RecetaAsync(segunda);
        var orden = await _e.OrdenAsync(segunda);
        Assert.Equal([new RecetaEmitida(receta), new OrdenLaboratorioEmitida(orden)], _e.Eventos.Publicados);
        await new AgregarNotaCorreccionCasoUso(_e.Historias, _e.Bitacora, _e.Unidad, _e.Reloj).EjecutarAsync(segunda, EscenarioHce.Medico, "Corrección");
        await new AgregarAntecedenteCasoUso(_e.Historias, _e.Bitacora, _e.Unidad, _e.Reloj).EjecutarAsync(_e.PacienteId, EscenarioHce.Medico, "Asma");

        var historia = await new ConsultarHistoriaCasoUso(_e.Historias, _e.Indicaciones, _e.Bitacora, _e.Unidad)
            .EjecutarAsync(_e.PacienteId, EscenarioHce.Medico);

        Assert.Equal([segunda, primera], historia.Atenciones.Select(a => a.Id));
        var reciente = historia.Atenciones[0];
        Assert.Equal((1, 1, 1, 1), (reciente.Notas.Count, reciente.Recetas.Count, reciente.Ordenes.Count, historia.Antecedentes.Count));
        Assert.Equal(AccionesHce.ConsultarHistoria, _e.Bitacora.Entradas[^1].Accion);
    }

    [Fact]
    public async Task Receta_y_orden_exigen_codigos_del_catalogo_y_al_autor()
    {
        var atencion = await _e.AtencionAsync();

        await Assert.ThrowsAsync<ReglaNegocioError>(() => _e.RecetaAsync(atencion, codigo: "X"));
        await Assert.ThrowsAsync<ReglaNegocioError>(() => _e.OrdenAsync(atencion, "X"));
        await Assert.ThrowsAsync<RecursoNoEncontradoError>(() => _e.RecetaAsync(Guid.NewGuid()));
        await Assert.ThrowsAsync<ReglaNegocioError>(() => _e.RecetaAsync(atencion, new Profesional(Guid.NewGuid(), "med02")));
        Assert.Equal((AccionesHce.EmitirReceta, false), (_e.Bitacora.Entradas[^1].Accion, _e.Bitacora.Entradas[^1].Permitido));
    }

    [Fact]
    public async Task La_fachada_abre_una_sola_historia_por_paciente()
    {
        var admision = new ActorHce(Guid.NewGuid(), "PersonalAdmision", "Admision");
        var paciente = Guid.NewGuid();

        var primera = await EnTransaccion(() => _e.Fachada.AbrirHistoriaAsync(paciente, admision));
        var segunda = await EnTransaccion(() => _e.Fachada.AbrirHistoriaAsync(paciente, admision));

        Assert.Equal(primera, segunda);
        Assert.Equal("Admision", Assert.Single(_e.Bitacora.Entradas).Modulo);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _e.Fachada.AbrirHistoriaAsync(paciente, admision));
    }

    [Fact]
    public async Task Farmacia_dispensa_una_sola_vez()
    {
        var receta = await _e.RecetaAsync(await _e.AtencionAsync());
        Assert.Equal(receta, Assert.Single(await _e.Fachada.ObtenerRecetasPendientesAsync()).Id);

        var consultada = await EnTransaccion(() => _e.Fachada.ObtenerRecetaAsync(receta, Farmaceutico));
        var dispensada = await EnTransaccion(() => _e.Fachada.MarcarRecetaDispensadaAsync(receta, Farmaceutico));

        Assert.Equal((false, true), (consultada.Dispensada, dispensada.Dispensada));
        Assert.Empty(await _e.Fachada.ObtenerRecetasPendientesAsync());
        await Assert.ThrowsAsync<ReglaNegocioError>(() => EnTransaccion(() => _e.Fachada.MarcarRecetaDispensadaAsync(receta, Farmaceutico)));
        Assert.Equal([AccionesHce.ConsultarReceta, AccionesHce.DispensarReceta],
            _e.Bitacora.Entradas.Where(x => x.Modulo == "Farmacia").Select(x => x.Accion));
    }

    [Fact]
    public async Task Laboratorio_vincula_los_resultados()
    {
        var orden = await _e.OrdenAsync(await _e.AtencionAsync());
        Assert.Single(await _e.Fachada.ObtenerOrdenesPendientesAsync());
        Assert.Equal("Hemoglobina", (await EnTransaccion(() => _e.Fachada.ObtenerOrdenAsync(orden, Laboratorista))).Examenes[0].Descripcion);

        var atendida = await EnTransaccion(() => _e.Fachada.VincularResultadosAsync(orden, [new("LAB-001", "13.5", null)], Laboratorista));

        Assert.True(atendida.Atendida);
        Assert.Equal("13.5", (await _e.Indicaciones.ObtenerOrdenAsync(orden))!.Resultados[0].Valor);
    }

    [Fact]
    public async Task Un_rechazo_por_permiso_queda_en_la_bitacora_solo_si_hay_historia()
    {
        var atencion = await _e.AtencionAsync();
        var rechazo = new RegistrarRechazoCasoUso(_e.Historias, _e.Bitacora);

        await rechazo.EjecutarAsync(Guid.NewGuid(), "Farmaceutico", AccionesHce.ConsultarHistoria, _e.PacienteId, null);
        await rechazo.EjecutarAsync(Guid.NewGuid(), "Farmaceutico", AccionesHce.EmitirReceta, null, atencion);
        await rechazo.EjecutarAsync(Guid.NewGuid(), "Farmaceutico", AccionesHce.ConsultarHistoria, Guid.NewGuid(), null);

        Assert.Equal(2, _e.Bitacora.Entradas.Count(x => !x.Permitido));
    }

    [Fact]
    public async Task El_decorador_usa_la_cache_y_sin_cache_consulta_el_catalogo()
    {
        var conCache = new CatalogoCie10EnCache(_e.Catalogos, new CacheEnMemoria());
        Assert.Equal(await conCache.BuscarAsync("J18.9"), await conCache.BuscarAsync("j18.9 "));
        Assert.Equal(1, _e.Catalogos.Consultas);

        var sinCache = new CatalogoCie10EnCache(_e.Catalogos, new CacheNula());
        Assert.NotNull(await sinCache.BuscarAsync("J18.9"));
        Assert.Null(await sinCache.BuscarAsync("X"));
        Assert.Null(await sinCache.BuscarAsync(" "));
        Assert.Equal(3, _e.Catalogos.Consultas);
    }
}
