using Sigh.Admision.Dominio.Entidades;
using Sigh.Compartido.Errores;
using Sigh.Compartido.Tiempo;

namespace Sigh.Admision.Tests;

/// <summary>Reglas de pacientes, ingresos y triaje (spec 004). Datos ficticios.</summary>
public sealed class DominioTests
{
    internal static readonly RelojSistema Reloj = new();
    internal static readonly DatosPaciente Datos = new(TipoDocumento.Dni, "00000002", "Ana", "Ficticia", "Prueba",
        Sexo.Femenino, new DateOnly(1990, 5, 1), "Jesús Nazareno", "900000000");
    internal static readonly SignosVitales Signos = new(38.5m, 90, 20, 120, 80, 97, 60, 165);

    private static Paciente Nuevo(DatosPaciente? datos = null)
    {
        var paciente = Paciente.Registrar(datos ?? Datos, identidadVerificada: true, Reloj);
        paciente.VincularHistoria(Guid.NewGuid(), "HC-00000001");
        return paciente;
    }

    [Fact]
    public void Registra_normalizado_y_buscable()
    {
        var paciente = Nuevo();

        Assert.Equal(("FICTICIA PRUEBA ANA", "JESUS NAZARENO", true), (paciente.NombreCompleto, paciente.Distrito, paciente.IdentidadVerificada));
        Assert.All(["ana", "00000002", "hc-00000001"], t => Assert.Contains(t, paciente.TextoBusqueda));
    }

    [Fact]
    public void Un_paciente_no_identificado_no_exige_documento_ni_apellidos_y_nunca_queda_verificado()
    {
        var paciente = Nuevo(new(TipoDocumento.SinDocumento, null, "NN", null, null, Sexo.NoEspecificado, null, null, null));

        Assert.Equal((false, Paciente.SinDistrito, "NN"), (paciente.IdentidadVerificada, paciente.Distrito, paciente.NombreCompleto));
    }

    [Fact]
    public void Rechaza_datos_invalidos()
    {
        DatosPaciente[] invalidos =
        [
            Datos with { NumeroDocumento = "123" }, Datos with { NumeroDocumento = null }, Datos with { Nombres = " " },
            Datos with { ApellidoPaterno = null }, Datos with { FechaNacimiento = new DateOnly(2999, 1, 1) }, Datos with { Telefono = "abc" },
            Datos with { TipoDocumento = TipoDocumento.SinDocumento }, Datos with { TipoDocumento = TipoDocumento.Pasaporte, NumeroDocumento = "X" },
        ];

        Assert.All(invalidos, d => Assert.Throws<ReglaNegocioError>(() => Paciente.Registrar(d, false, Reloj)));
    }

    [Fact]
    public void El_ingreso_pasa_de_triaje_a_cola_y_se_atiende_una_vez()
    {
        var ingreso = Ingreso.Registrar(Nuevo(), TipoIngreso.Emergencia, Guid.NewGuid(), Reloj);
        Assert.Throws<ReglaNegocioError>(() => ingreso.Atender(Guid.NewGuid(), Reloj));

        ingreso.RegistrarTriaje(Guid.NewGuid(), "enf01", Signos, "Fiebre", Prioridad.II, Reloj);
        Assert.Equal((EstadoIngreso.EnCola, Prioridad.II), (ingreso.Estado, ingreso.Prioridad));
        Assert.Throws<ReglaNegocioError>(() => ingreso.RegistrarTriaje(Guid.NewGuid(), "enf01", Signos, "Fiebre", Prioridad.I, Reloj));

        ingreso.Atender(Guid.NewGuid(), Reloj);
        Assert.Throws<ReglaNegocioError>(() => ingreso.Atender(Guid.NewGuid(), Reloj));
        Assert.Throws<ReglaNegocioError>(() => ingreso.Retirar(Guid.NewGuid(), Reloj));
    }

    [Fact]
    public void El_triaje_exige_motivo_prioridad_y_signos_posibles()
    {
        SignosVitales[] invalidos =
        [
            new(null, null, null, null, null, null, 60, 165), Signos with { Temperatura = 385 }, Signos with { SaturacionOxigeno = 101 },
            Signos with { PresionDiastolica = null }, Signos with { PresionDiastolica = 130 },
        ];
        Ingreso Pendiente() => Ingreso.Registrar(Nuevo(), TipoIngreso.ConsultaExterna, Guid.NewGuid(), Reloj);

        Assert.All(invalidos, s => Assert.Throws<ReglaNegocioError>(() => Pendiente().RegistrarTriaje(Guid.NewGuid(), "e", s, "Fiebre", Prioridad.I, Reloj)));
        Assert.Throws<ReglaNegocioError>(() => Pendiente().RegistrarTriaje(Guid.NewGuid(), "e", Signos, " ", Prioridad.I, Reloj));
        Assert.Throws<ReglaNegocioError>(() => Pendiente().RegistrarTriaje(Guid.NewGuid(), "e", Signos, "Fiebre", (Prioridad)9, Reloj));
    }

    [Fact]
    public void El_dominio_solo_referencia_la_biblioteca_base_y_Sigh_Compartido() =>
        Assert.DoesNotContain(typeof(Paciente).Assembly.GetReferencedAssemblies(),
            a => !a.Name!.StartsWith("System", StringComparison.Ordinal) && a.Name is not ("Sigh.Compartido" or "netstandard"));
}
