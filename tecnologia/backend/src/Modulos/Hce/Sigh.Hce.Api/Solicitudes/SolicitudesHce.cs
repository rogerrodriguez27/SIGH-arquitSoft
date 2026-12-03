using System.ComponentModel.DataAnnotations;

namespace Sigh.Hce.Api.Solicitudes;

public sealed record RegistrarAtencionSolicitud(
    [Required, MaxLength(8000)] string Evolucion,
    [Required, MaxLength(20)] List<string> CodigosCie10,
    [Required, MaxLength(4000)] string Tratamiento);

public sealed record AntecedenteSolicitud([Required, MaxLength(1000)] string Descripcion);

public sealed record NotaCorreccionSolicitud([Required, MaxLength(4000)] string Texto);

public sealed record ItemRecetaSolicitud(
    [Required, MaxLength(20)] string CodigoMedicamento,
    [Required, MaxLength(100)] string Dosis,
    [Required, MaxLength(100)] string Frecuencia,
    [Range(1, 365)] int DuracionDias,
    [Range(1, 1000)] int Cantidad);

public sealed record RecetaSolicitud([Required, MinLength(1), MaxLength(20)] List<ItemRecetaSolicitud> Items);

public sealed record OrdenSolicitud([Required, MinLength(1), MaxLength(20)] List<string> CodigosExamen);

public sealed record RegistroCreado(Guid Id);
