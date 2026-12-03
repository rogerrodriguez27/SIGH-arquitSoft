using Microsoft.Extensions.Caching.Memory;
using Sigh.Admision.Dominio.Contratos;

namespace Sigh.Admision.Infraestructura.Identidad;

/// <summary>
/// Decorator: recuerda 10 minutos una identidad encontrada, para que consultar y luego registrar al paciente
/// consuma una sola consulta del plan (plan 004, D3). Solo en el proceso: son datos personales y no van a Redis.
/// </summary>
internal sealed class IdentidadEnMemoria(IServicioIdentidad interno, IMemoryCache memoria) : IServicioIdentidad
{
    private static readonly TimeSpan Duracion = TimeSpan.FromMinutes(10);

    public async Task<RespuestaIdentidad> ValidarDniAsync(string dni, CancellationToken ct = default)
    {
        var clave = (nameof(IdentidadEnMemoria), dni);
        if (memoria.TryGetValue<RespuestaIdentidad>(clave, out var guardada))
            return guardada!;
        var respuesta = await interno.ValidarDniAsync(dni, ct);
        if (respuesta.Resultado == ResultadoIdentidad.Encontrado)
            memoria.Set(clave, respuesta, Duracion);
        return respuesta;
    }
}
