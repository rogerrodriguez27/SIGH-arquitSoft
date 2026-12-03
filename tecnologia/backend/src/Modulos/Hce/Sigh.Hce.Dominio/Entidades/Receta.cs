using Sigh.Compartido.Errores;
using Sigh.Compartido.Tiempo;

namespace Sigh.Hce.Dominio.Entidades;

public enum EstadoReceta
{
    Pendiente,
    Dispensada,
}

/// <summary>Medicamento indicado, con los datos del catálogo vigentes al emitir la receta.</summary>
public sealed record ItemReceta(string CodigoMedicamento, string Descripcion, string Dosis, string Frecuencia,
    int DuracionDias, int Cantidad);

/// <summary>Receta electrónica emitida desde una atención (HU06, RF10). Solo cambia una vez: al dispensarse.</summary>
public sealed class Receta
{
    private readonly List<ItemReceta> _items = [];

    public Guid Id { get; private set; }
    public Guid HistoriaClinicaId { get; private set; }
    public Guid AtencionId { get; private set; }
    public Guid MedicoId { get; private set; }
    public string MedicoNombre { get; private set; } = string.Empty;
    public EstadoReceta Estado { get; private set; }
    public DateTimeOffset EmitidaEn { get; private set; }
    public DateTimeOffset? DispensadaEn { get; private set; }
    public Guid? DispensadaPor { get; private set; }
    public IReadOnlyList<ItemReceta> Items => _items;

    private Receta() { }                                             // requerido por EF Core

    public static Receta Emitir(Atencion atencion, Profesional medico, IReadOnlyCollection<ItemReceta> items, IReloj reloj)
    {
        atencion.ExigirAutor(medico.Id);
        if (items.Count == 0)
            throw new ReglaNegocioError("La receta debe tener al menos un medicamento.");
        if (items.Select(i => i.CodigoMedicamento).Distinct().Count() != items.Count)
            throw new ReglaNegocioError("Hay medicamentos repetidos en la receta.");
        if (items.Any(i => i.Cantidad is < 1 or > 1000 || i.DuracionDias is < 1 or > 365))
            throw new ReglaNegocioError("La cantidad debe estar entre 1 y 1000, y la duración entre 1 y 365 días.");

        var receta = new Receta
        {
            Id = Guid.NewGuid(),
            HistoriaClinicaId = atencion.HistoriaClinicaId,
            AtencionId = atencion.Id,
            MedicoId = medico.Id,
            MedicoNombre = medico.Nombre,
            EmitidaEn = reloj.Ahora,
        };
        receta._items.AddRange(items.Select(i => i with
        {
            Dosis = Texto.Obligatorio(i.Dosis, "La dosis", 100),
            Frecuencia = Texto.Obligatorio(i.Frecuencia, "La frecuencia", 100),
        }));
        return receta;
    }

    public void MarcarDispensada(Guid farmaceuticoId, IReloj reloj)
    {
        if (Estado == EstadoReceta.Dispensada)
            throw new ReglaNegocioError("La receta ya fue dispensada.");
        (Estado, DispensadaEn, DispensadaPor) = (EstadoReceta.Dispensada, reloj.Ahora, farmaceuticoId);
    }
}
