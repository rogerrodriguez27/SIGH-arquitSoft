using Sigh.Admision.Dominio.Contratos;

namespace Sigh.Admision.Aplicacion.Publico;

/// <summary>
/// Única puerta de Farmacia y Laboratorio a Admisión (principio II): la identificación del paciente para
/// entregarle sus medicamentos o rotular sus muestras.
/// </summary>
public interface IPacientesFachada
{
    Task<IReadOnlyDictionary<Guid, PacientePublico>> ObtenerAsync(IReadOnlyCollection<Guid> pacienteIds, CancellationToken ct = default);
}

public sealed record PacientePublico(Guid Id, string NombreCompleto, string? NumeroDocumento, string NumeroHistoria);

internal sealed class PacientesFachada(IRepositorioPacientes pacientes) : IPacientesFachada
{
    public async Task<IReadOnlyDictionary<Guid, PacientePublico>> ObtenerAsync(IReadOnlyCollection<Guid> pacienteIds,
        CancellationToken ct = default) =>
        (await pacientes.ObtenerVariosAsync(pacienteIds, ct))
            .ToDictionary(p => p.Id, p => new PacientePublico(p.Id, p.NombreCompleto, p.NumeroDocumento, p.NumeroHistoria));
}
