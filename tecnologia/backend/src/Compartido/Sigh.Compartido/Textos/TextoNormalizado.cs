namespace Sigh.Compartido.Textos;

/// <summary>Texto para búsquedas: minúsculas y sin tildes ("Infección" → "infeccion").</summary>
public static class TextoNormalizado
{
    private const string ConTilde = "áéíóúüñàèìòùâêîôû";
    private const string SinTilde = "aeiouunaeiouaeiou";

    /// <summary>Usa un mapa propio porque la aplicación corre con InvariantGlobalization, donde Normalize() no descompone las tildes.</summary>
    public static string De(string? texto) =>
        string.Concat((texto ?? string.Empty).Trim().ToLowerInvariant().Select(c =>
            ConTilde.IndexOf(c) is var i and >= 0 ? SinTilde[i] : c));
}
