using Sigh.Compartido.Eventos;

namespace Sigh.Admision.Aplicacion.Publico;

/// <summary>Un paciente entró a la cola con prioridad I (RF25).</summary>
public sealed record PacientePrioridadUno(Guid IngresoId) : IEventoDominio;
