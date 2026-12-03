using Sigh.Farmacia.Dominio.Entidades;

namespace Sigh.Farmacia.Dominio.Contratos;

/// <summary>Puerto de persistencia del inventario. Los conflictos de concurrencia se informan con ConflictoError.</summary>
public interface IRepositorioInventario
{
    Task<IReadOnlyList<MedicamentoInventario>> ListarAsync(CancellationToken ct = default);

    Task<IReadOnlyList<MedicamentoInventario>> ObtenerAsync(IReadOnlyCollection<string> codigos, CancellationToken ct = default);

    Task AgregarMedicamentoAsync(MedicamentoInventario medicamento, CancellationToken ct = default);

    Task AgregarDispensacionAsync(Dispensacion dispensacion, CancellationToken ct = default);

    Task GuardarAsync(CancellationToken ct = default);
}

/// <summary>Puerto del catálogo de medicamentos. Devuelve null si el código no existe o está desactivado.</summary>
public interface ICatalogoMedicamentos
{
    Task<MedicamentoCatalogo?> BuscarAsync(string codigo, CancellationToken ct = default);
}

public sealed record MedicamentoCatalogo(string Codigo, string Descripcion);
