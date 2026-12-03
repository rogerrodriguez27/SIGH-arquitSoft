using Sigh.Compartido.Errores;
using Sigh.Compartido.Tiempo;

namespace Sigh.Admision.Dominio.Entidades;

public enum TipoIngreso
{
    ConsultaExterna,
    Emergencia,
}

public enum EstadoIngreso
{
    PendienteTriaje,
    EnCola,
    Atendido,
    Retirado,
}

/// <summary>Prioridad de atención (RF06): I es la más urgente.</summary>
public enum Prioridad
{
    I = 1,
    II = 2,
    III = 3,
    IV = 4,
}

/// <summary>Ingreso de un paciente a una atención (HU02, RF04) y su avance hasta que lo atienden.</summary>
public sealed class Ingreso
{
    public Guid Id { get; private set; }
    public Guid PacienteId { get; private set; }
    public Guid HistoriaId { get; private set; }
    public TipoIngreso Tipo { get; private set; }
    public EstadoIngreso Estado { get; private set; }
    public Prioridad? Prioridad { get; private set; }
    public DateTimeOffset RegistradoEn { get; private set; }
    public Guid RegistradoPor { get; private set; }
    public DateTimeOffset? CerradoEn { get; private set; }
    public Guid? CerradoPor { get; private set; }
    public Triaje? Triaje { get; private set; }

    public bool Abierto => Estado is EstadoIngreso.PendienteTriaje or EstadoIngreso.EnCola;

    private Ingreso() { }                                            // requerido por EF Core

    public static Ingreso Registrar(Paciente paciente, TipoIngreso tipo, Guid usuarioId, IReloj reloj) => new()
    {
        Id = Guid.NewGuid(),
        PacienteId = paciente.Id,
        HistoriaId = paciente.HistoriaId,
        Tipo = tipo,
        Estado = EstadoIngreso.PendienteTriaje,
        RegistradoEn = reloj.Ahora,
        RegistradoPor = usuarioId,
    };

    public Triaje RegistrarTriaje(Guid enfermeroId, string enfermero, SignosVitales signos, string motivo, Prioridad prioridad, IReloj reloj)
    {
        if (Estado != EstadoIngreso.PendienteTriaje)
            throw new ReglaNegocioError("El ingreso ya tiene triaje o está cerrado.");
        if (!Enum.IsDefined(prioridad))
            throw new ReglaNegocioError("La prioridad debe ser I, II, III o IV.");
        Triaje = new Triaje(Id, enfermeroId, enfermero, signos, motivo, prioridad, reloj.Ahora);
        (Prioridad, Estado) = (prioridad, EstadoIngreso.EnCola);
        return Triaje;
    }

    public void Atender(Guid medicoId, IReloj reloj)
    {
        if (Estado != EstadoIngreso.EnCola)
            throw new ReglaNegocioError("El paciente no está en la cola de atención.");
        (Estado, CerradoEn, CerradoPor) = (EstadoIngreso.Atendido, reloj.Ahora, medicoId);
    }

    public void Retirar(Guid usuarioId, IReloj reloj)
    {
        if (!Abierto)
            throw new ReglaNegocioError("El ingreso ya está cerrado.");
        (Estado, CerradoEn, CerradoPor) = (EstadoIngreso.Retirado, reloj.Ahora, usuarioId);
    }
}
