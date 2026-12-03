using Sigh.Admision.Dominio.Entidades;

namespace Sigh.Admision.Dominio.Contratos;

/// <summary>Puerto de persistencia de pacientes. No existe la eliminación.</summary>
public interface IRepositorioPacientes
{
    Task<Paciente?> ObtenerAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<Paciente>> ObtenerVariosAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    Task<Paciente?> ObtenerPorDocumentoAsync(TipoDocumento tipo, string numero, CancellationToken ct = default);

    /// <param name="palabras">Palabras normalizadas: el paciente debe contenerlas todas (RF03).</param>
    Task<IReadOnlyList<Paciente>> BuscarAsync(IReadOnlyCollection<string> palabras, int maximo, CancellationToken ct = default);

    /// <summary>Si el documento ya existe, lanza ConflictoError (FR-004).</summary>
    Task AgregarAsync(Paciente paciente, CancellationToken ct = default);
}

/// <summary>Puerto de persistencia de ingresos y triajes.</summary>
public interface IRepositorioIngresos
{
    Task<Ingreso?> ObtenerAsync(Guid id, CancellationToken ct = default);

    /// <summary>Pendientes de triaje por orden de llegada; en cola, por prioridad y llegada (RF06).</summary>
    Task<IReadOnlyList<Ingreso>> ObtenerPorEstadoAsync(EstadoIngreso estado, CancellationToken ct = default);

    Task<IReadOnlyList<Ingreso>> ObtenerConTriajeAsync(Guid pacienteId, int maximo, CancellationToken ct = default);

    /// <summary>Si el paciente ya tiene un ingreso abierto, lanza ConflictoError.</summary>
    Task AgregarAsync(Ingreso ingreso, CancellationToken ct = default);

    /// <summary>Si otra operación cambió el ingreso, lanza ConflictoError.</summary>
    Task ActualizarAsync(Ingreso ingreso, CancellationToken ct = default);
}

/// <summary>Puerto de auditoría: los accesos quedan en la bitácora de Administración, en la misma transacción (FR-008).</summary>
public interface IBitacoraAdmision
{
    Task RegistrarAsync(Actor actor, string accion, Guid historiaId, CancellationToken ct = default);
}

/// <summary>Quién actúa; sale siempre del token.</summary>
public sealed record Actor(Guid Id, string Nombre, string Rol);
