using Sigh.Administracion.Aplicacion.Publico;
using Sigh.Hce.Dominio.Contratos;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Infraestructura.Catalogos;

/// <summary>Adapters: traducen los catálogos de Administración a los puertos de la HCE.</summary>
internal sealed class CatalogoCie10Administracion(IServicioCatalogos catalogos) : ICatalogoCie10
{
    public async Task<Diagnostico?> BuscarAsync(string codigo, CancellationToken ct = default) =>
        await catalogos.ObtenerActivoAsync(TipoCatalogoPublico.Cie10, codigo, ct) is { } e
            ? new Diagnostico(e.Codigo, e.Descripcion) : null;
}

internal sealed class CatalogoMedicamentosAdministracion(IServicioCatalogos catalogos) : ICatalogoMedicamentos
{
    public async Task<MedicamentoCatalogo?> BuscarAsync(string codigo, CancellationToken ct = default) =>
        await catalogos.ObtenerActivoAsync(TipoCatalogoPublico.Medicamento, codigo, ct) is { } e
            ? new MedicamentoCatalogo(e.Codigo, string.Join(' ', new[] { e.Descripcion, e.Concentracion, e.Presentacion }
                .Where(t => !string.IsNullOrWhiteSpace(t))))
            : null;
}

internal sealed class CatalogoExamenesAdministracion(IServicioCatalogos catalogos) : ICatalogoExamenes
{
    public async Task<ExamenSolicitado?> BuscarAsync(string codigo, CancellationToken ct = default) =>
        await catalogos.ObtenerActivoAsync(TipoCatalogoPublico.Examen, codigo, ct) is { } e
            ? new ExamenSolicitado(e.Codigo, e.Descripcion, e.Unidad, e.ValoresReferencia) : null;
}
