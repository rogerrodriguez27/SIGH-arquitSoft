namespace Sigh.Admision.Dominio.Contratos;

public enum ResultadoIdentidad
{
    Encontrado,
    NoEncontrado,
    NoDisponible,
}

public sealed record IdentidadPersona(string Nombres, string ApellidoPaterno, string ApellidoMaterno);

public sealed record RespuestaIdentidad(ResultadoIdentidad Resultado, IdentidadPersona? Identidad = null);

/// <summary>Puerto del servicio de identidad (ADR-009, principio VII). Nunca lanza un error por una falla del servicio.</summary>
public interface IServicioIdentidad
{
    Task<RespuestaIdentidad> ValidarDniAsync(string dni, CancellationToken ct = default);
}
