using Sigh.Compartido.Errores;

namespace Sigh.Admision.Dominio.Entidades;

/// <summary>Signos vitales del triaje (RF05). Los que no se midieron quedan vacíos.</summary>
public sealed record SignosVitales(decimal? Temperatura, int? FrecuenciaCardiaca, int? FrecuenciaRespiratoria,
    int? PresionSistolica, int? PresionDiastolica, int? SaturacionOxigeno, decimal? Peso, decimal? Talla)
{
    /// <summary>Al menos un signo y todos dentro de rangos posibles: detecta errores de digitación (FR-007).</summary>
    public void Validar()
    {
        if (Temperatura is null && FrecuenciaCardiaca is null && FrecuenciaRespiratoria is null && PresionSistolica is null
            && SaturacionOxigeno is null)
            throw new ReglaNegocioError("Registre al menos un signo vital.");
        Rango(Temperatura, 25, 45, "La temperatura (°C)");
        Rango(FrecuenciaCardiaca, 0, 300, "La frecuencia cardiaca");
        Rango(FrecuenciaRespiratoria, 0, 100, "La frecuencia respiratoria");
        Rango(PresionSistolica, 0, 300, "La presión sistólica");
        Rango(PresionDiastolica, 0, 200, "La presión diastólica");
        Rango(SaturacionOxigeno, 0, 100, "La saturación de oxígeno");
        Rango(Peso, 0.3m, 400, "El peso (kg)");
        Rango(Talla, 20, 250, "La talla (cm)");
        if (PresionSistolica.HasValue != PresionDiastolica.HasValue || PresionDiastolica > PresionSistolica)
            throw new ReglaNegocioError("Registre la presión sistólica y la diastólica; la diastólica no puede ser mayor.");
    }

    private static void Rango(decimal? valor, decimal minimo, decimal maximo, string campo)
    {
        if (valor < minimo || valor > maximo)
            throw new ReglaNegocioError($"{campo} debe estar entre {minimo} y {maximo}.");
    }
}

/// <summary>Triaje de un ingreso (HU03). No se modifica después de registrarse.</summary>
public sealed class Triaje
{
    public Guid IngresoId { get; private set; }
    public Guid EnfermeroId { get; private set; }
    public string EnfermeroNombre { get; private set; } = string.Empty;
    public SignosVitales Signos { get; private set; } = null!;
    public string Motivo { get; private set; } = string.Empty;
    public Prioridad Prioridad { get; private set; }
    public DateTimeOffset RegistradoEn { get; private set; }

    private Triaje() { }                                             // requerido por EF Core

    internal Triaje(Guid ingresoId, Guid enfermeroId, string enfermero, SignosVitales signos, string motivo,
        Prioridad prioridad, DateTimeOffset ahora)
    {
        signos.Validar();
        var limpio = (motivo ?? string.Empty).Trim();
        if (limpio.Length is < 3 or > 500)
            throw new ReglaNegocioError("El motivo de consulta debe tener entre 3 y 500 caracteres.");
        (IngresoId, EnfermeroId, EnfermeroNombre, Signos, Motivo, Prioridad, RegistradoEn) =
            (ingresoId, enfermeroId, enfermero, signos, limpio, prioridad, ahora);
    }
}
