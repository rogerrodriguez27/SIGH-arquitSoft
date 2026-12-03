using Sigh.Administracion.Dominio.Catalogos;
using Sigh.Administracion.Dominio.Contratos;

namespace Sigh.Administracion.Infraestructura.Catalogos;

/// <summary>
/// Agrega los elementos iniciales que falten, sin tocar los existentes: conserva lo que el administrador
/// editó o desactivó (spec 002, FR-011). Formato de cada línea del recurso: tipo|código|descripción|presentación o unidad|concentración o valores de referencia.
/// </summary>
public sealed class CargaInicialCatalogos(IRepositorioCatalogos catalogos)
{
    private const string Recurso = "Sigh.Administracion.Infraestructura.Catalogos.catalogos-iniciales.txt";

    /// <returns>Cantidad de elementos cargados; 0 si no faltaba ninguno.</returns>
    public async Task<int> EjecutarAsync(CancellationToken ct = default)
    {
        var existentes = await catalogos.ListarClavesAsync(ct);
        var elementos = Leer().Where(e => !existentes.Contains((e.Tipo, e.Codigo))).ToList();
        if (elementos.Count > 0)
            await catalogos.AgregarAsync(elementos, ct);
        return elementos.Count;
    }

    public static IReadOnlyList<ElementoCatalogo> Leer()
    {
        using var flujo = typeof(CargaInicialCatalogos).Assembly.GetManifestResourceStream(Recurso)
            ?? throw new InvalidOperationException($"Falta el recurso {Recurso}.");
        using var lector = new StreamReader(flujo);
        return lector.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Interpretar).ToList();
    }

    private static ElementoCatalogo Interpretar(string linea)
    {
        var c = linea.Split('|');
        var (cuarto, quinto) = (c.ElementAtOrDefault(3), c.ElementAtOrDefault(4));
        var tipo = Enum.Parse<TipoCatalogo>(c[0]);
        return ElementoCatalogo.Crear(tipo, c[1], tipo switch
        {
            TipoCatalogo.Medicamento => new DatosElemento(c[2], Presentacion: cuarto, Concentracion: quinto),
            TipoCatalogo.Examen => new DatosElemento(c[2], Unidad: cuarto, ValoresReferencia: quinto),
            _ => new DatosElemento(c[2]),
        });
    }
}
