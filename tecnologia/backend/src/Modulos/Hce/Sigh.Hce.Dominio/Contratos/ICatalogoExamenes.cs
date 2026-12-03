using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Dominio.Contratos;

/// <summary>Puerto de los exámenes. Devuelve null si el código no existe o está desactivado (FR-008).</summary>
public interface ICatalogoExamenes
{
    Task<ExamenSolicitado?> BuscarAsync(string codigo, CancellationToken ct = default);
}
