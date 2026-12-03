using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Aplicacion.ConsultarHistoria;

/// <summary>Historia completa para el médico, de lo más reciente a lo más antiguo (HU04, RF07).</summary>
public sealed record HistoriaDto(Guid Id, Guid PacienteId, string Numero, DateTimeOffset AbiertaEn,
    IReadOnlyList<AntecedenteDto> Antecedentes, IReadOnlyList<AtencionDto> Atenciones);

public sealed record AntecedenteDto(Guid Id, string Descripcion, string Autor, DateTimeOffset RegistradoEn);

public sealed record AtencionDto(Guid Id, Guid MedicoId, string Medico, DateTimeOffset? FechaFirma, string Evolucion,
    string Tratamiento, IReadOnlyList<Diagnostico> Diagnosticos, IReadOnlyList<NotaDto> Notas,
    IReadOnlyList<RecetaDto> Recetas, IReadOnlyList<OrdenDto> Ordenes);

public sealed record NotaDto(Guid Id, string Texto, string Autor, DateTimeOffset RegistradaEn);

public sealed record RecetaDto(Guid Id, EstadoReceta Estado, DateTimeOffset EmitidaEn, DateTimeOffset? DispensadaEn,
    IReadOnlyList<ItemReceta> Items);

public sealed record OrdenDto(Guid Id, EstadoOrden Estado, DateTimeOffset EmitidaEn, DateTimeOffset? AtendidaEn,
    IReadOnlyList<ExamenSolicitado> Examenes, IReadOnlyList<ResultadoExamen> Resultados);
