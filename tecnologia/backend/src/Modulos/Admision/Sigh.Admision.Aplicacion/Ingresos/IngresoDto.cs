using Sigh.Admision.Dominio.Entidades;

namespace Sigh.Admision.Aplicacion.Ingresos;

/// <summary>Fila de las listas de trabajo: sin signos vitales ni motivo de consulta (mínimo privilegio, RC15).</summary>
public sealed record IngresoDto(Guid Id, Guid PacienteId, string Paciente, string NumeroHistoria, TipoIngreso Tipo,
    EstadoIngreso Estado, Prioridad? Prioridad, DateTimeOffset RegistradoEn)
{
    public static IngresoDto Desde(Ingreso i, Paciente p) =>
        new(i.Id, i.PacienteId, p.NombreCompleto, p.NumeroHistoria, i.Tipo, i.Estado, i.Prioridad, i.RegistradoEn);
}

public sealed record TriajeDto(Guid IngresoId, TipoIngreso Tipo, Prioridad Prioridad, string Motivo, SignosVitales Signos,
    string Enfermero, DateTimeOffset RegistradoEn);
