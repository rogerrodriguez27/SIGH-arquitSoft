using Sigh.Compartido.Errores;
using Sigh.Compartido.Tiempo;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Dominio.Tests;

/// <summary>Reglas clínicas RN-01 a RN-05 y reglas de recetas y órdenes (spec 003). Datos ficticios.</summary>
public sealed class ReglasClinicasTests
{
    private sealed class RelojFijo : IReloj
    {
        public DateTimeOffset Ahora { get; } = new(2026, 12, 2, 8, 0, 0, TimeSpan.Zero);
    }

    private static readonly RelojFijo Reloj = new();
    private static readonly Profesional Medico = new(Guid.NewGuid(), "med01");
    private static readonly Profesional Otro = new(Guid.NewGuid(), "med02");
    private static readonly Diagnostico Neumonia = new("J18.9", "Neumonía, no especificada");
    private static readonly ItemReceta Item = new("MED-001", "Paracetamol", "1 tableta", "Cada 8 horas", 3, 9);
    private static readonly ExamenSolicitado Examen = new("LAB-001", "Hemoglobina", "g/dL", null);

    private readonly HistoriaClinica _historia = HistoriaClinica.Abrir(Guid.NewGuid(), 42, Reloj);

    private Atencion Firmada()
    {
        var atencion = _historia.RegistrarAtencion(Medico, "Tos y fiebre", [Neumonia], "Reposo", Reloj);
        atencion.Firmar(Medico.Id, Reloj);
        return atencion;
    }

    [Fact]
    public void RN01_la_atencion_pertenece_a_su_historia()
    {
        var atencion = Firmada();

        Assert.Equal("HC-00000042", _historia.Numero);
        Assert.Equal(_historia.Id, atencion.HistoriaClinicaId);
        Assert.Same(atencion, Assert.Single(_historia.Atenciones));
        Assert.Equal(Reloj.Ahora, atencion.FechaFirma);
    }

    [Fact]
    public void RN02_no_se_firma_sin_diagnostico()
    {
        var atencion = _historia.RegistrarAtencion(Medico, "Control", [], "Ninguno", Reloj);

        Assert.Throws<ReglaNegocioError>(() => atencion.Firmar(Medico.Id, Reloj));
        Assert.Equal(EstadoAtencion.Borrador, atencion.Estado);
    }

    [Fact]
    public void RN03_solo_firma_el_medico_que_la_registro()
    {
        var atencion = _historia.RegistrarAtencion(Medico, "Tos", [Neumonia], "Reposo", Reloj);

        Assert.Throws<ReglaNegocioError>(() => atencion.Firmar(Otro.Id, Reloj));
    }

    [Fact]
    public void RN04_una_atencion_firmada_no_vuelve_a_firmarse_ni_expone_modificaciones()
    {
        Assert.Throws<ReglaNegocioError>(() => Firmada().Firmar(Medico.Id, Reloj));
        Assert.DoesNotContain(typeof(Atencion).GetProperties(), p => p.SetMethod?.IsPublic == true);
    }

    [Fact]
    public void RN05_la_correccion_es_una_nota_y_el_original_no_cambia()
    {
        var atencion = Firmada();

        var nota = atencion.AgregarNotaCorreccion(Otro, "La fiebre inició hace 3 días", Reloj);

        Assert.Equal((atencion.Id, Otro.Id, Reloj.Ahora), (nota.AtencionId, nota.AutorId, nota.RegistradaEn));
        Assert.Equal("Tos y fiebre", atencion.Evolucion);
        var borrador = _historia.RegistrarAtencion(Medico, "Tos", [Neumonia], "Reposo", Reloj);
        Assert.Throws<ReglaNegocioError>(() => borrador.AgregarNotaCorreccion(Medico, "Nota", Reloj));
    }

    [Fact]
    public void Rechaza_textos_vacios_y_diagnosticos_repetidos()
    {
        Assert.Throws<ReglaNegocioError>(() => _historia.RegistrarAtencion(Medico, " ", [Neumonia], "Reposo", Reloj));
        Assert.Throws<ReglaNegocioError>(() => _historia.RegistrarAtencion(Medico, "Tos", [Neumonia, Neumonia], "Reposo", Reloj));
        Assert.Throws<ReglaNegocioError>(() => _historia.AgregarAntecedente(Medico, "", Reloj));
    }

    [Fact]
    public void La_receta_la_emite_el_autor_y_se_dispensa_una_sola_vez()
    {
        var atencion = Firmada();
        Assert.Throws<ReglaNegocioError>(() => Receta.Emitir(atencion, Otro, [Item], Reloj));
        Assert.Throws<ReglaNegocioError>(() => Receta.Emitir(atencion, Medico, [], Reloj));
        Assert.Throws<ReglaNegocioError>(() => Receta.Emitir(atencion, Medico, [Item, Item], Reloj));
        Assert.Throws<ReglaNegocioError>(() => Receta.Emitir(atencion, Medico, [Item with { Cantidad = 0 }], Reloj));

        var receta = Receta.Emitir(atencion, Medico, [Item], Reloj);
        receta.MarcarDispensada(Otro.Id, Reloj);

        Assert.Equal(EstadoReceta.Dispensada, receta.Estado);
        Assert.Throws<ReglaNegocioError>(() => receta.MarcarDispensada(Otro.Id, Reloj));
    }

    [Fact]
    public void La_orden_exige_un_resultado_por_examen_y_se_atiende_una_sola_vez()
    {
        var orden = OrdenExamen.Solicitar(Firmada(), Medico, [Examen, Examen with { CodigoExamen = "LAB-002" }], Reloj);
        Assert.Throws<ReglaNegocioError>(() => orden.VincularResultados(Otro.Id, [new("LAB-001", "13", null)], Reloj));
        Assert.Throws<ReglaNegocioError>(() => orden.VincularResultados(Otro.Id, [new("LAB-001", "13", null), new("LAB-999", "1", null)], Reloj));

        ResultadoExamen[] completos = [new("LAB-002", "40", " "), new("LAB-001", "13", null)];
        orden.VincularResultados(Otro.Id, completos, Reloj);

        Assert.Equal(EstadoOrden.Atendida, orden.Estado);
        Assert.Equal(2, orden.Resultados.Count);
        Assert.Throws<ReglaNegocioError>(() => orden.VincularResultados(Otro.Id, completos, Reloj));
    }

    [Fact]
    public void El_dominio_solo_referencia_la_biblioteca_base_y_Sigh_Compartido() =>
        Assert.DoesNotContain(typeof(HistoriaClinica).Assembly.GetReferencedAssemblies(),
            a => !a.Name!.StartsWith("System", StringComparison.Ordinal) && a.Name is not ("Sigh.Compartido" or "netstandard"));
}
