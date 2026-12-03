using Sigh.Compartido.Eventos;

namespace Sigh.Laboratorio.Aplicacion.Publico;

/// <summary>Los resultados de una orden ya están en la historia (RF25). El destinatario es el médico tratante.</summary>
public sealed record ResultadoLaboratorioRegistrado(Guid OrdenId, Guid MedicoId, Guid PacienteId) : IEventoDominio;
