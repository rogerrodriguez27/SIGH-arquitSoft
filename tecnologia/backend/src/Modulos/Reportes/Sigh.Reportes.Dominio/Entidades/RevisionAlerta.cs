using Sigh.Compartido.Errores;
using Sigh.Compartido.Tiempo;

namespace Sigh.Reportes.Dominio.Entidades;

/// <summary>Estado de una alerta (RF19). Pendiente es el de una alerta que nadie ha revisado.</summary>
public enum EstadoAlerta
{
    Pendiente,
    EnRevision,
    Descartada,
    Confirmada,
}

/// <summary>Revisión de una alerta por el epidemiólogo. No se modifica: cada cambio es una revisión nueva (FR-006).</summary>
public sealed class RevisionAlerta
{
    public Guid Id { get; private set; }
    public Guid AlertaId { get; private set; }
    public EstadoAlerta Estado { get; private set; }
    public string Comentario { get; private set; } = string.Empty;
    public Guid UsuarioId { get; private set; }
    public string UsuarioNombre { get; private set; } = string.Empty;
    public DateTimeOffset RegistradaEn { get; private set; }

    private RevisionAlerta() { }                                     // requerido por EF Core

    public RevisionAlerta(Guid alertaId, EstadoAlerta estado, string? comentario, Guid usuarioId, string usuario, IReloj reloj)
    {
        if (!Enum.IsDefined(estado) || estado == EstadoAlerta.Pendiente)
            throw new ReglaNegocioError("Elija en revisión, descartada o confirmada.");
        var limpio = (comentario ?? string.Empty).Trim();
        if (limpio.Length > 1000)
            throw new ReglaNegocioError("El comentario no puede superar 1000 caracteres.");
        if (estado != EstadoAlerta.EnRevision && limpio.Length == 0)
            throw new ReglaNegocioError("Explique por qué descarta o confirma la alerta.");
        (Id, AlertaId, Estado, Comentario, UsuarioId, UsuarioNombre, RegistradaEn) =
            (Guid.NewGuid(), alertaId, estado, limpio, usuarioId, usuario, reloj.Ahora);
    }
}
