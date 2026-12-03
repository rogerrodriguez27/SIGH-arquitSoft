namespace Sigh.Hce.Api;

/// <summary>
/// Acción de la bitácora de un endpoint de la HCE. Si la autorización lo rechaza, el manejador de la API
/// registra el intento como denegado (RN-06, EQ-04).
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AccesoHistoriaAttribute(string accion) : Attribute
{
    public string Accion { get; } = accion;
}
