using System.Text.RegularExpressions;
using Sigh.Compartido.Errores;
using Sigh.Compartido.Textos;
using Sigh.Compartido.Tiempo;

namespace Sigh.Admision.Dominio.Entidades;

public enum TipoDocumento
{
    Dni,
    CarneExtranjeria,
    Pasaporte,
    SinDocumento,
}

public enum Sexo
{
    Masculino,
    Femenino,
    NoEspecificado,
}

/// <summary>Datos que se registran en la admisión. Con DNI validado, los nombres son los oficiales.</summary>
public sealed record DatosPaciente(TipoDocumento TipoDocumento, string? NumeroDocumento, string Nombres,
    string? ApellidoPaterno, string? ApellidoMaterno, Sexo Sexo, DateOnly? FechaNacimiento, string? Distrito, string? Telefono);

/// <summary>Paciente del hospital (HU01, RF01, RF02). Su contenido clínico pertenece a la HCE.</summary>
public sealed partial class Paciente
{
    public const string SinDistrito = "SIN DATO";

    public Guid Id { get; private set; }
    public TipoDocumento TipoDocumento { get; private set; }
    public string? NumeroDocumento { get; private set; }
    public string Nombres { get; private set; } = string.Empty;
    public string ApellidoPaterno { get; private set; } = string.Empty;
    public string ApellidoMaterno { get; private set; } = string.Empty;
    public Sexo Sexo { get; private set; }
    public DateOnly? FechaNacimiento { get; private set; }

    /// <summary>Zona geográfica de los reportes epidemiológicos (RF16): mayúsculas y sin tildes, para agrupar.</summary>
    public string Distrito { get; private set; } = SinDistrito;
    public string? Telefono { get; private set; }
    public bool IdentidadVerificada { get; private set; }
    public string NumeroHistoria { get; private set; } = string.Empty;
    public Guid HistoriaId { get; private set; }
    public DateTimeOffset RegistradoEn { get; private set; }

    /// <summary>Documento, nombres, apellidos y número de historia, en minúsculas y sin tildes (RF03).</summary>
    public string TextoBusqueda { get; private set; } = string.Empty;

    public string NombreCompleto => string.Join(' ', new[] { ApellidoPaterno, ApellidoMaterno, Nombres }.Where(t => t.Length > 0));

    private Paciente() { }                                           // requerido por EF Core

    /// <param name="identidadVerificada">Lo decide el servidor con la respuesta del servicio de identidad (FR-002).</param>
    public static Paciente Registrar(DatosPaciente datos, bool identidadVerificada, IReloj reloj)
    {
        var documento = NormalizarDocumento(datos.TipoDocumento, datos.NumeroDocumento);
        if (datos.FechaNacimiento is { } nacimiento
            && (nacimiento > DateOnly.FromDateTime(reloj.Ahora.UtcDateTime) || nacimiento.Year < 1900))
            throw new ReglaNegocioError("La fecha de nacimiento no es válida.");
        var paterno = Nombre(datos.ApellidoPaterno, "El apellido paterno", obligatorio: datos.TipoDocumento != TipoDocumento.SinDocumento);
        var distrito = TextoNormalizado.De(datos.Distrito).ToUpperInvariant();
        if (distrito.Length > 60)
            throw new ReglaNegocioError("El distrito no puede superar 60 caracteres.");
        var telefono = string.IsNullOrWhiteSpace(datos.Telefono) ? null : datos.Telefono.Trim();
        if (telefono is not null && !PatronTelefono().IsMatch(telefono))
            throw new ReglaNegocioError("El teléfono debe tener entre 6 y 15 dígitos.");

        return new Paciente
        {
            Id = Guid.NewGuid(),
            TipoDocumento = datos.TipoDocumento,
            NumeroDocumento = documento,
            Nombres = Nombre(datos.Nombres, "Los nombres", obligatorio: true),
            ApellidoPaterno = paterno,
            ApellidoMaterno = Nombre(datos.ApellidoMaterno, "El apellido materno", obligatorio: false),
            Sexo = datos.Sexo,
            FechaNacimiento = datos.FechaNacimiento,
            Distrito = distrito.Length == 0 ? SinDistrito : distrito,
            Telefono = telefono,
            IdentidadVerificada = identidadVerificada && datos.TipoDocumento == TipoDocumento.Dni,
            RegistradoEn = reloj.Ahora,
        };
    }

    /// <summary>Vincula la historia que abrió la HCE para este paciente (FR-005).</summary>
    public void VincularHistoria(Guid historiaId, string numero)
    {
        (HistoriaId, NumeroHistoria) = (historiaId, numero);
        TextoBusqueda = TextoNormalizado.De($"{NombreCompleto} {Nombres} {ApellidoPaterno} {ApellidoMaterno} {NumeroDocumento} {numero}");
    }

    public static string? NormalizarDocumento(TipoDocumento tipo, string? numero)
    {
        var limpio = (numero ?? string.Empty).Trim().ToUpperInvariant();
        return tipo switch
        {
            TipoDocumento.SinDocumento when limpio.Length == 0 => null,
            TipoDocumento.SinDocumento => throw new ReglaNegocioError("Un paciente sin documento no lleva número."),
            TipoDocumento.Dni when PatronDni().IsMatch(limpio) => limpio,
            TipoDocumento.Dni => throw new ReglaNegocioError("El DNI debe tener 8 dígitos."),
            _ when PatronDocumento().IsMatch(limpio) => limpio,
            _ => throw new ReglaNegocioError("El documento debe tener entre 6 y 15 letras o dígitos."),
        };
    }

    private static string Nombre(string? texto, string campo, bool obligatorio)
    {
        var limpio = (texto ?? string.Empty).Trim().ToUpperInvariant();
        if (limpio.Length == 0 && obligatorio)
            throw new ReglaNegocioError($"{campo} es obligatorio.");
        return limpio.Length <= 80 ? limpio : throw new ReglaNegocioError($"{campo} no puede superar 80 caracteres.");
    }

    [GeneratedRegex("^[0-9]{8}$")]
    private static partial Regex PatronDni();

    [GeneratedRegex("^[A-Z0-9]{6,15}$")]
    private static partial Regex PatronDocumento();

    [GeneratedRegex("^[0-9+ ]{6,15}$")]
    private static partial Regex PatronTelefono();
}
