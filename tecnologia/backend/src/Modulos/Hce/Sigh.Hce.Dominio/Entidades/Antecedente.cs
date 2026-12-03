namespace Sigh.Hce.Dominio.Entidades;

/// <summary>Antecedente del paciente. No se modifica después de registrarse (FR-004).</summary>
public sealed class Antecedente
{
    public Guid Id { get; private set; }
    public Guid HistoriaClinicaId { get; private set; }
    public Guid AutorId { get; private set; }
    public string AutorNombre { get; private set; } = string.Empty;
    public string Descripcion { get; private set; } = string.Empty;
    public DateTimeOffset RegistradoEn { get; private set; }

    private Antecedente() { }                                        // requerido por EF Core

    internal Antecedente(Guid historiaId, Profesional autor, string descripcion, DateTimeOffset ahora) =>
        (Id, HistoriaClinicaId, AutorId, AutorNombre, Descripcion, RegistradoEn) =
            (Guid.NewGuid(), historiaId, autor.Id, autor.Nombre, descripcion, ahora);
}
