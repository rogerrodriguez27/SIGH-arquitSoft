using Sigh.Compartido.Tiempo;

namespace Sigh.Notificaciones.Dominio.Entidades;

public enum TipoNotificacion
{
    PacientePrioridadUno,
    OrdenLaboratorio,
    ResultadoLaboratorio,
    RecetaEmitida,
    StockBajo,
    MedicamentoPorVencer,
    AlertaEpidemiologica,
}

/// <summary>
/// Aviso de la bandeja (RF27), dirigido a un rol o a un usuario. El texto es fijo por tipo: así no puede llevar
/// datos clínicos ni personales (principio VIII, FR-001).
/// </summary>
public sealed class Notificacion
{
    public Guid Id { get; private set; }
    public TipoNotificacion Tipo { get; private set; }
    public string? RolDestino { get; private set; }
    public Guid? UsuarioDestino { get; private set; }
    public string Enlace { get; private set; } = string.Empty;
    public DateTimeOffset CreadaEn { get; private set; }

    /// <summary>Momento en que el envío en segundo plano la tomó; null si está pendiente.</summary>
    public DateTimeOffset? PushProcesadaEn { get; private set; }

    public string Texto => Textos[Tipo];

    private static readonly Dictionary<TipoNotificacion, string> Textos = new()
    {
        [TipoNotificacion.PacientePrioridadUno] = "Hay un paciente con prioridad I en la cola de atención",
        [TipoNotificacion.OrdenLaboratorio] = "Hay una nueva orden de laboratorio",
        [TipoNotificacion.ResultadoLaboratorio] = "Se registró un resultado de laboratorio",
        [TipoNotificacion.RecetaEmitida] = "Hay una nueva receta por dispensar",
        [TipoNotificacion.StockBajo] = "Un medicamento está por debajo de su stock mínimo",
        [TipoNotificacion.MedicamentoPorVencer] = "Hay medicamentos próximos a vencer",
        [TipoNotificacion.AlertaEpidemiologica] = "Hay una nueva alerta epidemiológica",
    };

    private Notificacion() { }                                       // requerido por EF Core

    public static Notificacion ParaRol(TipoNotificacion tipo, string rol, string enlace, IReloj reloj) =>
        new() { Id = Guid.NewGuid(), Tipo = tipo, RolDestino = rol, Enlace = enlace, CreadaEn = reloj.Ahora };

    public static Notificacion ParaUsuario(TipoNotificacion tipo, Guid usuarioId, string enlace, IReloj reloj) =>
        new() { Id = Guid.NewGuid(), Tipo = tipo, UsuarioDestino = usuarioId, Enlace = enlace, CreadaEn = reloj.Ahora };

    public bool EsPara(Guid usuarioId, IEnumerable<string> roles) =>
        UsuarioDestino == usuarioId || (RolDestino is not null && roles.Contains(RolDestino));
}

/// <summary>Un usuario abrió un aviso de su bandeja.</summary>
public sealed record Lectura(Guid NotificacionId, Guid UsuarioId, DateTimeOffset LeidaEn);
