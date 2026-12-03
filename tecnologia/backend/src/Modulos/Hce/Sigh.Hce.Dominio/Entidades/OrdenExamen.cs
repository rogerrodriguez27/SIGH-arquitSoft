using Sigh.Compartido.Errores;
using Sigh.Compartido.Tiempo;

namespace Sigh.Hce.Dominio.Entidades;

public enum EstadoOrden
{
    Pendiente,
    Atendida,
}

/// <summary>Examen solicitado, con los datos del catálogo vigentes al emitir la orden.</summary>
public sealed record ExamenSolicitado(string CodigoExamen, string Descripcion, string? Unidad, string? ValoresReferencia);

/// <summary>Resultado de un examen de la orden. No se modifica después de registrarse (FR-004).</summary>
public sealed record ResultadoExamen(string CodigoExamen, string Valor, string? Observacion);

/// <summary>Orden de exámenes emitida desde una atención (HU07, RF11). Solo cambia una vez: al vincular los resultados.</summary>
public sealed class OrdenExamen
{
    private readonly List<ExamenSolicitado> _examenes = [];
    private readonly List<ResultadoExamen> _resultados = [];

    public Guid Id { get; private set; }
    public Guid HistoriaClinicaId { get; private set; }
    public Guid AtencionId { get; private set; }
    public Guid MedicoId { get; private set; }
    public string MedicoNombre { get; private set; } = string.Empty;
    public EstadoOrden Estado { get; private set; }
    public DateTimeOffset EmitidaEn { get; private set; }
    public DateTimeOffset? AtendidaEn { get; private set; }
    public Guid? AtendidaPor { get; private set; }
    public IReadOnlyList<ExamenSolicitado> Examenes => _examenes;
    public IReadOnlyList<ResultadoExamen> Resultados => _resultados;

    private OrdenExamen() { }                                        // requerido por EF Core

    public static OrdenExamen Solicitar(Atencion atencion, Profesional medico, IReadOnlyCollection<ExamenSolicitado> examenes, IReloj reloj)
    {
        atencion.ExigirAutor(medico.Id);
        if (examenes.Count == 0)
            throw new ReglaNegocioError("La orden debe tener al menos un examen.");
        if (examenes.Select(e => e.CodigoExamen).Distinct().Count() != examenes.Count)
            throw new ReglaNegocioError("Hay exámenes repetidos en la orden.");

        var orden = new OrdenExamen
        {
            Id = Guid.NewGuid(),
            HistoriaClinicaId = atencion.HistoriaClinicaId,
            AtencionId = atencion.Id,
            MedicoId = medico.Id,
            MedicoNombre = medico.Nombre,
            EmitidaEn = reloj.Ahora,
        };
        orden._examenes.AddRange(examenes);
        return orden;
    }

    /// <summary>Exige un resultado por cada examen solicitado, ni más ni menos (RF15).</summary>
    public void VincularResultados(Guid laboratoristaId, IReadOnlyCollection<ResultadoExamen> resultados, IReloj reloj)
    {
        if (Estado == EstadoOrden.Atendida)
            throw new ReglaNegocioError("La orden ya tiene sus resultados.");
        if (!resultados.Select(r => r.CodigoExamen).Order().SequenceEqual(_examenes.Select(e => e.CodigoExamen).Order()))
            throw new ReglaNegocioError("Debe registrar un resultado para cada examen de la orden.");

        _resultados.AddRange(resultados.Select(r => r with
        {
            Valor = Texto.Obligatorio(r.Valor, "El resultado", 500),
            Observacion = string.IsNullOrWhiteSpace(r.Observacion) ? null : Texto.Obligatorio(r.Observacion, "La observación", 1000),
        }));
        (Estado, AtendidaEn, AtendidaPor) = (EstadoOrden.Atendida, reloj.Ahora, laboratoristaId);
    }
}
