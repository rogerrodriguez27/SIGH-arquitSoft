using Sigh.Admision.Dominio.Contratos;
using Sigh.Admision.Dominio.Entidades;

namespace Sigh.Admision.Aplicacion.Pacientes;

public enum EstadoConsultaIdentidad
{
    YaRegistrado,
    Encontrado,
    NoEncontrado,
    NoDisponible,
}

public sealed record ConsultaIdentidadDto(EstadoConsultaIdentidad Estado, PacienteDto? Paciente = null, IdentidadPersona? Identidad = null);

/// <summary>Busca primero en el sistema y solo después en el servicio de identidad (RF01, RF03, FR-001).</summary>
public sealed class ConsultarIdentidadCasoUso(IRepositorioPacientes pacientes, IServicioIdentidad identidad)
{
    public async Task<ConsultaIdentidadDto> EjecutarAsync(string dni, CancellationToken ct = default)
    {
        var numero = Paciente.NormalizarDocumento(TipoDocumento.Dni, dni)!;
        if (await pacientes.ObtenerPorDocumentoAsync(TipoDocumento.Dni, numero, ct) is { } existente)
            return new(EstadoConsultaIdentidad.YaRegistrado, PacienteDto.Desde(existente));

        var respuesta = await identidad.ValidarDniAsync(numero, ct);
        return respuesta.Resultado switch
        {
            ResultadoIdentidad.Encontrado => new(EstadoConsultaIdentidad.Encontrado, Identidad: respuesta.Identidad),
            ResultadoIdentidad.NoEncontrado => new(EstadoConsultaIdentidad.NoEncontrado),
            _ => new(EstadoConsultaIdentidad.NoDisponible),
        };
    }
}
