namespace Sigh.Admision.Infraestructura.Identidad;

/// <summary>Sección ApiPeru. El token llega solo por la variable de entorno ApiPeru__Token (ADR-012).</summary>
public sealed class OpcionesApiPeru
{
    public string BaseUrl { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
}
