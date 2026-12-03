using Sigh.Compartido.Errores;

namespace Sigh.Hce.Dominio.Entidades;

/// <summary>Validación de textos obligatorios del módulo.</summary>
internal static class Texto
{
    public static string Obligatorio(string? texto, string campo, int maximo)
    {
        var limpio = (texto ?? string.Empty).Trim();
        if (limpio.Length == 0)
            throw new ReglaNegocioError($"{campo} es obligatorio.");
        return limpio.Length <= maximo
            ? limpio
            : throw new ReglaNegocioError($"{campo} no puede superar {maximo} caracteres.");
    }
}
