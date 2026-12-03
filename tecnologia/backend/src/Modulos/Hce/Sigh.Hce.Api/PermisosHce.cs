using System.Security.Claims;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Api;

/// <summary>Permisos de la HCE (matriz de la spec 001). El dominio de Administración no se referencia (principio II).</summary>
internal static class PermisosHce
{
    public const string Consultar = "hce.consultar";
    public const string RegistrarAtencion = "hce.registrar_atencion";
    public const string RecetasExamenes = "hce.recetas_examenes";

    /// <summary>El médico sale siempre del token, nunca del cuerpo de la petición.</summary>
    public static Profesional Medico(this ClaimsPrincipal usuario) =>
        new(Guid.Parse(usuario.FindFirst("sub")!.Value), usuario.FindFirst("name")?.Value ?? string.Empty);
}
