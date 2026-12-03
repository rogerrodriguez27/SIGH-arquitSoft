using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Aplicacion.RegistrarAtencion;

public sealed record RegistrarAtencionComando(Guid PacienteId, Profesional Medico, string Evolucion,
    IReadOnlyList<string> CodigosCie10, string Tratamiento);
