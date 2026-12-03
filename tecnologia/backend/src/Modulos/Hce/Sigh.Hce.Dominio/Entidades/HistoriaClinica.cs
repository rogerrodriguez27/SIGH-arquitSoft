using Sigh.Compartido.Errores;
using Sigh.Compartido.Tiempo;

namespace Sigh.Hce.Dominio.Entidades;

/// <summary>
/// Raíz: agrupa los antecedentes y las atenciones de un paciente, y es el único punto para crear una
/// atención (RN-01). El paciente es de Admisión: aquí solo se guarda su identificador (principio II).
/// </summary>
public sealed class HistoriaClinica
{
    private readonly List<Atencion> _atenciones = [];
    private readonly List<Antecedente> _antecedentes = [];

    public Guid Id { get; private set; }
    public Guid PacienteId { get; private set; }
    public string Numero { get; private set; } = string.Empty;
    public DateTimeOffset AbiertaEn { get; private set; }
    public IReadOnlyList<Atencion> Atenciones => _atenciones;
    public IReadOnlyList<Antecedente> Antecedentes => _antecedentes;

    private HistoriaClinica() { }                                    // requerido por EF Core

    /// <param name="correlativo">Número único que entrega la base de datos (spec 003, FR-001).</param>
    public static HistoriaClinica Abrir(Guid pacienteId, long correlativo, IReloj reloj)
    {
        if (pacienteId == Guid.Empty)
            throw new ReglaNegocioError("El paciente es obligatorio para abrir una historia clínica.");
        return new HistoriaClinica
        {
            Id = Guid.NewGuid(),
            PacienteId = pacienteId,
            Numero = $"HC-{correlativo:00000000}",
            AbiertaEn = reloj.Ahora,
        };
    }

    public Atencion RegistrarAtencion(Profesional medico, string evolucion, IReadOnlyCollection<Diagnostico> diagnosticos,
        string tratamiento, IReloj reloj)
    {
        var atencion = Atencion.Crear(Id, medico, evolucion, diagnosticos, tratamiento, reloj);      // RN-01
        _atenciones.Add(atencion);
        return atencion;
    }

    public Antecedente AgregarAntecedente(Profesional autor, string descripcion, IReloj reloj)
    {
        var antecedente = new Antecedente(Id, autor, Texto.Obligatorio(descripcion, "El antecedente", 1000), reloj.Ahora);
        _antecedentes.Add(antecedente);
        return antecedente;
    }
}
