using Sigh.Compartido.Eventos;

namespace Sigh.Farmacia.Aplicacion.Publico;

/// <summary>El stock de un medicamento bajó del mínimo (RF13, RF25).</summary>
public sealed record StockBajo(string CodigoMedicamento) : IEventoDominio;

/// <summary>Un lote con existencias vence en 30 días o menos (RF13, RF25).</summary>
public sealed record MedicamentoPorVencer(string CodigoMedicamento) : IEventoDominio;
