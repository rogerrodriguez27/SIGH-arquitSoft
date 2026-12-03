namespace Sigh.Hce.Aplicacion.Fachada;

/// <summary>
/// Única puerta de los demás módulos a la HCE (principio II, patrón Facade). Entrega solo lo que cada uno
/// necesita: Farmacia y Laboratorio no reciben la evolución ni los diagnósticos (FR-009). Las operaciones
/// que reciben un actor exigen una transacción activa y quedan en la bitácora (RN-06).
/// </summary>
public interface IHceFachada
{
    /// <summary>Abre la historia del paciente o devuelve la que ya tiene (FR-001).</summary>
    Task<HistoriaAbierta> AbrirHistoriaAsync(Guid pacienteId, ActorHce actor, CancellationToken ct = default);

    /// <summary>Historia del paciente, sin contenido clínico; null si no tiene.</summary>
    Task<HistoriaAbierta?> ObtenerHistoriaAsync(Guid pacienteId, CancellationToken ct = default);

    /// <summary>Lista de trabajo de Farmacia, sin contenido clínico.</summary>
    Task<IReadOnlyList<IndicacionPendiente>> ObtenerRecetasPendientesAsync(CancellationToken ct = default);

    Task<RecetaParaFarmacia> ObtenerRecetaAsync(Guid recetaId, ActorHce actor, CancellationToken ct = default);

    Task<RecetaParaFarmacia> MarcarRecetaDispensadaAsync(Guid recetaId, ActorHce actor, CancellationToken ct = default);

    /// <summary>Lista de trabajo de Laboratorio, sin contenido clínico.</summary>
    Task<IReadOnlyList<IndicacionPendiente>> ObtenerOrdenesPendientesAsync(CancellationToken ct = default);

    Task<OrdenParaLaboratorio> ObtenerOrdenAsync(Guid ordenId, ActorHce actor, CancellationToken ct = default);

    Task<OrdenParaLaboratorio> VincularResultadosAsync(Guid ordenId, IReadOnlyCollection<ResultadoParaHce> resultados,
        ActorHce actor, CancellationToken ct = default);
}

/// <param name="Modulo">Módulo de origen en la bitácora: Admision, Farmacia o Laboratorio.</param>
public sealed record ActorHce(Guid UsuarioId, string Rol, string Modulo);

public sealed record HistoriaAbierta(Guid HistoriaId, string Numero);

public sealed record IndicacionPendiente(Guid Id, Guid PacienteId, string NumeroHistoria, string Medico, DateTimeOffset EmitidaEn);

public sealed record RecetaParaFarmacia(Guid Id, Guid PacienteId, string NumeroHistoria, Guid MedicoId, string Medico,
    DateTimeOffset EmitidaEn, bool Dispensada, IReadOnlyList<ItemParaFarmacia> Items);

public sealed record ItemParaFarmacia(string CodigoMedicamento, string Descripcion, string Dosis, string Frecuencia,
    int DuracionDias, int Cantidad);

public sealed record OrdenParaLaboratorio(Guid Id, Guid PacienteId, string NumeroHistoria, Guid MedicoId, string Medico,
    DateTimeOffset EmitidaEn, bool Atendida, IReadOnlyList<ExamenParaLaboratorio> Examenes);

public sealed record ExamenParaLaboratorio(string CodigoExamen, string Descripcion, string? Unidad, string? ValoresReferencia);

public sealed record ResultadoParaHce(string CodigoExamen, string Valor, string? Observacion);
