using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization.Policy;
using Sigh.Administracion.Aplicacion.Seguridad.RegistrarAccesoDenegado;
using Sigh.Api.Configuracion;
using Sigh.Hce.Api;
using Sigh.Hce.Aplicacion.Auditoria;

namespace Sigh.Api.Autorizacion;

/// <summary>
/// Cada 403 de la API queda registrado como ACCESO_DENEGADO con el usuario, la ruta y el permiso que
/// faltó (EQ-04). La respuesta sigue siendo la estándar, sin información adicional.
/// </summary>
public sealed class ManejadorResultadoAutorizacion : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _predeterminado = new();

    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden && context.User.Identity?.IsAuthenticated == true)
        {
            var casoUso = context.RequestServices.GetRequiredService<RegistrarAccesoDenegadoCasoUso>();
            var actor = Guid.TryParse(context.User.FindFirst("sub")?.Value, out var id) ? id : (Guid?)null;
            await casoUso.EjecutarAsync(new RegistrarAccesoDenegadoComando(actor, context.Request.Method,
                context.Request.Path, Motivo(authorizeResult)), context.RequestAborted);
            if (actor is { } usuario)
                await RegistrarRechazoHceAsync(context, usuario);
        }

        await _predeterminado.HandleAsync(next, context, policy, authorizeResult);
    }

    /// <summary>Los rechazos de los endpoints de la HCE quedan además en la bitácora (RN-06, spec 003 D4).</summary>
    private static async Task RegistrarRechazoHceAsync(HttpContext context, Guid usuario)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<AccesoHistoriaAttribute>() is not { } acceso
            || context.User.FindFirst("role")?.Value is not { } rol)
            return;
        await context.RequestServices.GetRequiredService<RegistrarRechazoCasoUso>().EjecutarAsync(usuario, rol,
            acceso.Accion, IdDeRuta(context, "pacienteId"), IdDeRuta(context, "atencionId"), context.RequestAborted);
    }

    private static Guid? IdDeRuta(HttpContext context, string nombre) =>
        Guid.TryParse(context.GetRouteValue(nombre)?.ToString(), out var id) ? id : null;

    private static string Motivo(PolicyAuthorizationResult resultado)
    {
        var fallidos = resultado.AuthorizationFailure?.FailedRequirements.ToList() ?? [];

        var permisos = fallidos.OfType<ClaimsAuthorizationRequirement>()
            .Where(r => r.ClaimType == ConfiguracionJwt.ClaimPermiso)
            .SelectMany(r => r.AllowedValues ?? [])
            .ToList();
        if (permisos.Count > 0)
            return $"permiso requerido: {string.Join(", ", permisos)}";

        return fallidos.OfType<RequisitoSinCambioPendiente>().Any()
            ? "cambio de contraseña pendiente"
            : "sin autorización";
    }
}
