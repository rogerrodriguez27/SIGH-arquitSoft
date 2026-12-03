using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Dominio.Contratos;

/// <summary>Puerto de los diagnósticos. Devuelve null si el código no existe o está desactivado (RN-02, FR-008).</summary>
public interface ICatalogoCie10
{
    Task<Diagnostico?> BuscarAsync(string codigo, CancellationToken ct = default);
}
