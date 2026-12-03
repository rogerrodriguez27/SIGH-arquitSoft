using System.Text.RegularExpressions;
using Sigh.Compartido.Errores;

namespace Sigh.Administracion.Dominio.Catalogos;

/// <summary>Catálogos clínicos del sistema (spec 002, FR-001).</summary>
public enum TipoCatalogo
{
    Cie10,
    Medicamento,
    Examen,
}

/// <summary>Datos editables de un elemento. Los que no aplican a su catálogo deben quedar vacíos.</summary>
public sealed record DatosElemento(string Descripcion, string? Presentacion = null, string? Concentracion = null,
    string? Unidad = null, string? ValoresReferencia = null);

/// <summary>
/// Elemento de un catálogo clínico (spec 002). El código lo identifica en los registros clínicos, por eso
/// no cambia; tampoco existe la eliminación, solo la desactivación (FR-004).
/// </summary>
public sealed partial class ElementoCatalogo
{
    public TipoCatalogo Tipo { get; private set; }
    public string Codigo { get; private set; } = string.Empty;
    public string Descripcion { get; private set; } = string.Empty;
    public string? Presentacion { get; private set; }
    public string? Concentracion { get; private set; }
    public string? Unidad { get; private set; }
    public string? ValoresReferencia { get; private set; }
    public bool Activo { get; private set; }

    /// <summary>Código y descripción en minúsculas y sin tildes, para buscar.</summary>
    public string TextoBusqueda { get; private set; } = string.Empty;

    private ElementoCatalogo() { }                                   // requerido por EF Core

    public static ElementoCatalogo Crear(TipoCatalogo tipo, string codigo, DatosElemento datos)
    {
        var normalizado = NormalizarCodigo(codigo);
        if (tipo == TipoCatalogo.Cie10 && !PatronCie10().IsMatch(normalizado))
            throw new ReglaNegocioError("El código no tiene el formato CIE-10 (por ejemplo, J18 o E11.9).");
        if (tipo != TipoCatalogo.Cie10 && !PatronCodigo().IsMatch(normalizado))
            throw new ReglaNegocioError("El código debe tener entre 2 y 20 caracteres: letras, números o guiones.");

        var elemento = new ElementoCatalogo { Tipo = tipo, Codigo = normalizado, Activo = true };
        elemento.Editar(datos);
        return elemento;
    }

    public void Editar(DatosElemento datos)
    {
        var descripcion = (datos.Descripcion ?? string.Empty).Trim();
        if (descripcion.Length is < 3 or > 200)
            throw new ReglaNegocioError("La descripción debe tener entre 3 y 200 caracteres.");

        var (presentacion, concentracion) = (Limpiar(datos.Presentacion, 100), Limpiar(datos.Concentracion, 60));
        var (unidad, valores) = (Limpiar(datos.Unidad, 30), Limpiar(datos.ValoresReferencia, 200));

        if (Tipo == TipoCatalogo.Medicamento && (presentacion is null || concentracion is null))
            throw new ReglaNegocioError("Un medicamento necesita presentación y concentración.");
        if (Tipo != TipoCatalogo.Medicamento && (presentacion ?? concentracion) is not null)
            throw new ReglaNegocioError("La presentación y la concentración son solo para medicamentos.");
        if (Tipo != TipoCatalogo.Examen && (unidad ?? valores) is not null)
            throw new ReglaNegocioError("La unidad y los valores de referencia son solo para exámenes.");

        (Descripcion, Presentacion, Concentracion, Unidad, ValoresReferencia) =
            (descripcion, presentacion, concentracion, unidad, valores);
        TextoBusqueda = NormalizarTexto($"{Codigo} {descripcion}");
    }

    public void Desactivar() => Activo = false;

    public void Reactivar() => Activo = true;

    public static string NormalizarCodigo(string? codigo) => (codigo ?? string.Empty).Trim().ToUpperInvariant();

    /// <summary>
    /// Minúsculas y sin tildes: "Infección" → "infeccion". Usa un mapa propio porque la aplicación corre con
    /// InvariantGlobalization, donde Normalize() no descompone las tildes.
    /// </summary>
    public static string NormalizarTexto(string? texto) =>
        string.Concat((texto ?? string.Empty).Trim().ToLowerInvariant().Select(c =>
            ConTilde.IndexOf(c) is var i and >= 0 ? SinTilde[i] : c));

    private const string ConTilde = "áéíóúüñàèìòùâêîôû";
    private const string SinTilde = "aeiouunaeiouaeiou";

    private static string? Limpiar(string? texto, int maximo)
    {
        var limpio = texto?.Trim();
        if (string.IsNullOrEmpty(limpio))
            return null;
        return limpio.Length <= maximo
            ? limpio
            : throw new ReglaNegocioError($"Un dato del elemento supera los {maximo} caracteres.");
    }

    [GeneratedRegex(@"^[A-Z][0-9]{2}(\.[0-9A-Z]{1,2})?$")]
    private static partial Regex PatronCie10();

    [GeneratedRegex("^[A-Z0-9-]{2,20}$")]
    private static partial Regex PatronCodigo();
}
