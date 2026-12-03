using System.Security.Claims;
using Sigh.Admision.Dominio.Contratos;

namespace Sigh.Admision.Api;

/// <summary>Permisos y políticas combinadas del módulo (spec 004). Las combinadas no crean permisos nuevos.</summary>
public static class PermisosAdmision
{
    public const string RegistrarPacientes = "pacientes.registrar";
    public const string RegistrarTriaje = "triaje.registrar";
    public const string ConsultarHce = "hce.consultar";
    public const string RegistrarAtencion = "hce.registrar_atencion";

    /// <summary>pacientes.registrar o hce.consultar (EQ-01: el médico también busca pacientes).</summary>
    public const string PoliticaBuscar = "admision:buscar";

    /// <summary>triaje.registrar o hce.consultar.</summary>
    public const string PoliticaCola = "admision:cola";

    public static IReadOnlyDictionary<string, string[]> PoliticasCombinadas { get; } = new Dictionary<string, string[]>
    {
        [PoliticaBuscar] = [RegistrarPacientes, ConsultarHce],
        [PoliticaCola] = [RegistrarTriaje, ConsultarHce],
    };

    /// <summary>El actor sale siempre del token, con el rol que autoriza la acción si tiene varios.</summary>
    internal static Actor Actor(this ClaimsPrincipal usuario, params string[] rolesDeLaAccion) => new(
        Guid.Parse(usuario.FindFirst("sub")!.Value), usuario.FindFirst("name")?.Value ?? string.Empty,
        usuario.FindAll("role").Select(c => c.Value).OrderByDescending(rolesDeLaAccion.Contains).First());
}
