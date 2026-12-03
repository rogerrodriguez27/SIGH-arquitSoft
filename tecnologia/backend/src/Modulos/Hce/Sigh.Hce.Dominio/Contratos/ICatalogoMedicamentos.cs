namespace Sigh.Hce.Dominio.Contratos;

/// <summary>Puerto de los medicamentos. Devuelve null si el código no existe o está desactivado (FR-008).</summary>
public interface ICatalogoMedicamentos
{
    Task<MedicamentoCatalogo?> BuscarAsync(string codigo, CancellationToken ct = default);
}

/// <summary>Código normalizado y descripción con presentación y concentración.</summary>
public sealed record MedicamentoCatalogo(string Codigo, string Descripcion);
