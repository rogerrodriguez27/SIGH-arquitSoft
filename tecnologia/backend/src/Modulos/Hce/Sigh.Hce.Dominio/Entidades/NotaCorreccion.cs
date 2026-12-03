namespace Sigh.Hce.Dominio.Entidades;

/// <summary>Corrección vinculada a una atención firmada, con autor y fecha (RN-05).</summary>
public sealed class NotaCorreccion
{
    public Guid Id { get; private set; }
    public Guid AtencionId { get; private set; }
    public Guid AutorId { get; private set; }
    public string AutorNombre { get; private set; } = string.Empty;
    public string Texto { get; private set; } = string.Empty;
    public DateTimeOffset RegistradaEn { get; private set; }

    private NotaCorreccion() { }                                     // requerido por EF Core

    internal NotaCorreccion(Guid atencionId, Profesional autor, string texto, DateTimeOffset ahora) =>
        (Id, AtencionId, AutorId, AutorNombre, Texto, RegistradaEn) =
            (Guid.NewGuid(), atencionId, autor.Id, autor.Nombre, texto, ahora);
}
