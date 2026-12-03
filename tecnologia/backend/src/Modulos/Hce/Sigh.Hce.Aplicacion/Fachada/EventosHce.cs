using Sigh.Compartido.Eventos;

namespace Sigh.Hce.Aplicacion.Fachada;

/// <summary>Eventos públicos de la HCE (RF25). Solo identifican el registro.</summary>
public sealed record RecetaEmitida(Guid RecetaId) : IEventoDominio;

public sealed record OrdenLaboratorioEmitida(Guid OrdenId) : IEventoDominio;
