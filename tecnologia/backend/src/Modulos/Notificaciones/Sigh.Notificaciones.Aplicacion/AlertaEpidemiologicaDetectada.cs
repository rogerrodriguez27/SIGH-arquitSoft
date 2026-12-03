using Sigh.Compartido.Eventos;

namespace Sigh.Notificaciones.Aplicacion;

/// <summary>Lo publica el endpoint interno cuando el proceso de alerta detecta un aumento inusual (RF19).</summary>
public sealed record AlertaEpidemiologicaDetectada(Guid AlertaId) : IEventoDominio;
