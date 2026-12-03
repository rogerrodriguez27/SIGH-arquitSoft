using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Dominio.Contratos;

/// <summary>Puerto de persistencia de la HCE. No existen operaciones de eliminación (RN-04).</summary>
public interface IRepositorioHistorias
{
    Task<long> SiguienteCorrelativoAsync(CancellationToken ct = default);

    /// <summary>Solo los datos de la historia, para registrar en ella.</summary>
    Task<HistoriaClinica?> ObtenerPorPacienteAsync(Guid pacienteId, CancellationToken ct = default);

    /// <summary>Historia con antecedentes, atenciones, diagnósticos y notas, solo para lectura.</summary>
    Task<HistoriaClinica?> ObtenerCompletaAsync(Guid pacienteId, CancellationToken ct = default);

    /// <summary>Datos básicos de varias historias, para las listas de los demás módulos.</summary>
    Task<IReadOnlyList<HistoriaClinica>> ObtenerVariasAsync(IReadOnlyCollection<Guid> historiaIds, CancellationToken ct = default);

    Task<Atencion?> ObtenerAtencionAsync(Guid atencionId, CancellationToken ct = default);

    Task AgregarHistoriaAsync(HistoriaClinica historia, CancellationToken ct = default);

    Task GuardarAtencionAsync(Atencion atencion, CancellationToken ct = default);

    Task GuardarAntecedenteAsync(Antecedente antecedente, CancellationToken ct = default);

    Task GuardarNotaAsync(NotaCorreccion nota, CancellationToken ct = default);
}
