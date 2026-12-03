namespace Sigh.Administracion.Aplicacion.Publico;

/// <summary>
/// Única puerta por la que la HCE, Farmacia y Laboratorio consultan los catálogos clínicos (spec 002,
/// FR-008). Cada módulo la envuelve con su decorador de caché (ADR-006).
/// </summary>
public interface IServicioCatalogos
{
    /// <summary>Devuelve el elemento si existe y está activo; si no, null.</summary>
    Task<ElementoCatalogoPublico?> ObtenerActivoAsync(TipoCatalogoPublico tipo, string codigo, CancellationToken ct = default);
}

/// <summary>Los nombres coinciden con los del dominio: forman parte de las claves de la caché (ClavesCache).</summary>
public enum TipoCatalogoPublico
{
    Cie10,
    Medicamento,
    Examen,
}

public sealed record ElementoCatalogoPublico(string Codigo, string Descripcion, string? Presentacion,
    string? Concentracion, string? Unidad, string? ValoresReferencia);
