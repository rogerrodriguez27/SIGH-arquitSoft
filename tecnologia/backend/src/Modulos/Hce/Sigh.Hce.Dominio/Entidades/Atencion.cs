using Sigh.Compartido.Errores;
using Sigh.Compartido.Tiempo;

namespace Sigh.Hce.Dominio.Entidades;

public enum EstadoAtencion
{
    Borrador,
    Firmada,
}

/// <summary>Atención médica. Una vez firmada no se modifica ni se elimina (RN-04, ADR-008).</summary>
public sealed class Atencion
{
    private readonly List<Diagnostico> _diagnosticos = [];
    private readonly List<NotaCorreccion> _notas = [];

    public Guid Id { get; private set; }
    public Guid HistoriaClinicaId { get; private set; }
    public Guid MedicoId { get; private set; }
    public string MedicoNombre { get; private set; } = string.Empty;
    public string Evolucion { get; private set; } = string.Empty;
    public string Tratamiento { get; private set; } = string.Empty;
    public EstadoAtencion Estado { get; private set; }
    public DateTimeOffset RegistradaEn { get; private set; }
    public DateTimeOffset? FechaFirma { get; private set; }
    public IReadOnlyList<Diagnostico> Diagnosticos => _diagnosticos;
    public IReadOnlyList<NotaCorreccion> Notas => _notas;

    private Atencion() { }                                           // requerido por EF Core

    internal static Atencion Crear(Guid historiaId, Profesional medico, string evolucion,
        IReadOnlyCollection<Diagnostico> diagnosticos, string tratamiento, IReloj reloj)
    {
        if (diagnosticos.Select(d => d.CodigoCie10).Distinct().Count() != diagnosticos.Count)
            throw new ReglaNegocioError("Hay diagnósticos repetidos.");

        var atencion = new Atencion
        {
            Id = Guid.NewGuid(),
            HistoriaClinicaId = historiaId,
            MedicoId = medico.Id,
            MedicoNombre = medico.Nombre,
            Evolucion = Texto.Obligatorio(evolucion, "La evolución", 8000),
            Tratamiento = Texto.Obligatorio(tratamiento, "El tratamiento", 4000),
            Estado = EstadoAtencion.Borrador,
            RegistradaEn = reloj.Ahora,
        };
        atencion._diagnosticos.AddRange(diagnosticos);
        return atencion;
    }

    public void Firmar(Guid medicoId, IReloj reloj)
    {
        if (Estado == EstadoAtencion.Firmada)
            throw new ReglaNegocioError("RN-04: la atención ya fue firmada y no puede modificarse.");
        if (medicoId != MedicoId)
            throw new ReglaNegocioError("RN-03: solo el médico que registró la atención puede firmarla.");
        if (_diagnosticos.Count == 0)
            throw new ReglaNegocioError("RN-02: la atención debe tener al menos un diagnóstico CIE-10.");

        Estado = EstadoAtencion.Firmada;
        FechaFirma = reloj.Ahora;
    }

    public NotaCorreccion AgregarNotaCorreccion(Profesional autor, string texto, IReloj reloj)
    {
        if (Estado != EstadoAtencion.Firmada)
            throw new ReglaNegocioError("RN-05: las notas de corrección solo se agregan a atenciones firmadas.");

        var nota = new NotaCorreccion(Id, autor, Entidades.Texto.Obligatorio(texto, "La nota de corrección", 4000), reloj.Ahora);
        _notas.Add(nota);                                            // el registro original no cambia
        return nota;
    }

    /// <summary>Las recetas y órdenes las emite el médico autor, sobre una atención firmada (FR-007).</summary>
    internal void ExigirAutor(Guid medicoId)
    {
        if (Estado != EstadoAtencion.Firmada)
            throw new ReglaNegocioError("La atención todavía no está firmada.");
        if (medicoId != MedicoId)
            throw new ReglaNegocioError("Solo el médico que registró la atención puede emitir recetas u órdenes desde ella.");
    }
}
