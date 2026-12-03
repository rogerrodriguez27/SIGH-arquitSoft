using System.ComponentModel.DataAnnotations;
using Sigh.Admision.Dominio.Entidades;

namespace Sigh.Admision.Api.Solicitudes;

public sealed record ConsultaIdentidadSolicitud([Required, MaxLength(20)] string Dni);

public sealed record BuscarPacientesSolicitud([Required, MaxLength(100)] string Busqueda);

public sealed record RegistrarPacienteSolicitud(
    [Required] TipoDocumento? TipoDocumento,
    [MaxLength(20)] string? NumeroDocumento,
    [Required, MaxLength(80)] string Nombres,
    [MaxLength(80)] string? ApellidoPaterno,
    [MaxLength(80)] string? ApellidoMaterno,
    [Required] Sexo? Sexo,
    DateOnly? FechaNacimiento,
    [MaxLength(60)] string? Distrito,
    [MaxLength(15)] string? Telefono,
    bool RegistroManual);

public sealed record IngresoSolicitud([Required] TipoIngreso? Tipo);

public sealed record TriajeSolicitud([Required] SignosVitales Signos, [Required, MaxLength(500)] string Motivo,
    [Required] Prioridad? Prioridad);
