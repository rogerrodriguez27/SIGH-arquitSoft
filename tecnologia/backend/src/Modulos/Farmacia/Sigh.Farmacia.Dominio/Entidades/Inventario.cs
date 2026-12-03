using Sigh.Compartido.Errores;
using Sigh.Compartido.Tiempo;

namespace Sigh.Farmacia.Dominio.Entidades;

/// <summary>Salida de un lote para una receta: permite saber de qué lote salió cada medicamento (FR-002).</summary>
public sealed record Salida(Guid LoteId, string CodigoMedicamento, int Cantidad);

/// <summary>Medicamento del inventario con sus lotes (HU08, RF12). El catálogo es de Administración.</summary>
public sealed class MedicamentoInventario
{
    public const int StockMinimoInicial = 20;
    public const int DiasPorVencer = 30;
    private readonly List<Lote> _lotes = [];

    public string Codigo { get; private set; } = string.Empty;
    public string Descripcion { get; private set; } = string.Empty;
    public int StockMinimo { get; private set; }
    public IReadOnlyList<Lote> Lotes => _lotes;

    private MedicamentoInventario() { }                              // requerido por EF Core

    public MedicamentoInventario(string codigo, string descripcion) =>
        (Codigo, Descripcion, StockMinimo) = (codigo, descripcion, StockMinimoInicial);

    /// <summary>Stock disponible: solo cuentan los lotes vigentes (FR-001).</summary>
    public int Stock(DateOnly hoy) => _lotes.Where(l => l.Vigente(hoy)).Sum(l => l.Disponible);

    public bool StockBajo(DateOnly hoy) => Stock(hoy) < StockMinimo;

    public Lote RegistrarLote(string numero, DateOnly vencimiento, int cantidad, Guid usuarioId, IReloj reloj)
    {
        var lote = new Lote(Codigo, numero, vencimiento, cantidad, usuarioId, reloj);
        _lotes.Add(lote);
        return lote;
    }

    public void CambiarStockMinimo(int minimo) =>
        StockMinimo = minimo is >= 0 and <= 100_000 ? minimo : throw new ReglaNegocioError("El stock mínimo debe estar entre 0 y 100000.");

    /// <summary>Descuenta primero de los lotes que vencen antes (FR-002).</summary>
    public IReadOnlyList<Salida> Descontar(int cantidad, DateOnly hoy)
    {
        var disponible = Stock(hoy);
        if (disponible < cantidad)
            throw new ReglaNegocioError($"Stock insuficiente de {Descripcion}: hay {disponible} y se necesitan {cantidad}.");

        var salidas = new List<Salida>();
        foreach (var lote in _lotes.Where(l => l.Vigente(hoy) && l.Disponible > 0).OrderBy(l => l.Vencimiento).ThenBy(l => l.RecibidoEn))
        {
            if (cantidad == 0)
                break;
            var parte = Math.Min(cantidad, lote.Disponible);
            lote.Retirar(parte);
            salidas.Add(new Salida(lote.Id, Codigo, parte));
            cantidad -= parte;
        }
        return salidas;
    }
}

/// <summary>Lote de un medicamento con su vencimiento (RF12).</summary>
public sealed class Lote
{
    public Guid Id { get; private set; }
    public string CodigoMedicamento { get; private set; } = string.Empty;
    public string Numero { get; private set; } = string.Empty;
    public DateOnly Vencimiento { get; private set; }
    public int Recibido { get; private set; }
    public int Disponible { get; private set; }
    public DateTimeOffset RecibidoEn { get; private set; }
    public Guid RecibidoPor { get; private set; }

    /// <summary>Momento del aviso de vencimiento; evita avisar más de una vez por lote (RF13).</summary>
    public DateTimeOffset? AvisadoEn { get; private set; }

    private Lote() { }                                               // requerido por EF Core

    internal Lote(string codigo, string numero, DateOnly vencimiento, int cantidad, Guid usuarioId, IReloj reloj)
    {
        var limpio = (numero ?? string.Empty).Trim().ToUpperInvariant();
        if (limpio.Length is 0 or > 40)
            throw new ReglaNegocioError("El número de lote es obligatorio y no puede superar 40 caracteres.");
        if (cantidad is < 1 or > 1_000_000)
            throw new ReglaNegocioError("La cantidad debe estar entre 1 y 1000000.");
        if (vencimiento <= DateOnly.FromDateTime(reloj.Ahora.UtcDateTime))
            throw new ReglaNegocioError("No se puede registrar un lote vencido.");
        (Id, CodigoMedicamento, Numero, Vencimiento, Recibido, Disponible, RecibidoEn, RecibidoPor) =
            (Guid.NewGuid(), codigo, limpio, vencimiento, cantidad, cantidad, reloj.Ahora, usuarioId);
    }

    public bool Vigente(DateOnly hoy) => Vencimiento > hoy;

    public bool PorVencer(DateOnly hoy) =>
        Vigente(hoy) && Disponible > 0 && Vencimiento <= hoy.AddDays(MedicamentoInventario.DiasPorVencer);

    public void MarcarAvisado(IReloj reloj) => AvisadoEn = reloj.Ahora;

    internal void Retirar(int cantidad) => Disponible -= cantidad;
}

/// <summary>Entrega de una receta (HU09, RF14). Hay como máximo una por receta y no se modifica.</summary>
public sealed class Dispensacion
{
    private readonly List<Salida> _salidas = [];

    public Guid Id { get; private set; }
    public Guid RecetaId { get; private set; }
    public Guid FarmaceuticoId { get; private set; }
    public DateTimeOffset RegistradaEn { get; private set; }
    public IReadOnlyList<Salida> Salidas => _salidas;

    private Dispensacion() { }                                       // requerido por EF Core

    public Dispensacion(Guid recetaId, Guid farmaceuticoId, IEnumerable<Salida> salidas, IReloj reloj)
    {
        (Id, RecetaId, FarmaceuticoId, RegistradaEn) = (Guid.NewGuid(), recetaId, farmaceuticoId, reloj.Ahora);
        _salidas.AddRange(salidas);
    }
}
