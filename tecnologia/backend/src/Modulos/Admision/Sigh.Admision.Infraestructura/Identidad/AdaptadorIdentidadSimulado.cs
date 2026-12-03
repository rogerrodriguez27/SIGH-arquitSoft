using Sigh.Admision.Dominio.Contratos;

namespace Sigh.Admision.Infraestructura.Identidad;

/// <summary>Identidades ficticias para las pruebas automatizadas: nunca consume el plan de APIPERU (principio VII).</summary>
public sealed class AdaptadorIdentidadSimulado : IServicioIdentidad
{
    public const string DniExistente = "00000001";

    public bool Disponible { get; set; } = true;
    public int Consultas { get; private set; }

    public Task<RespuestaIdentidad> ValidarDniAsync(string dni, CancellationToken ct = default)
    {
        Consultas++;
        return Task.FromResult(!Disponible ? new RespuestaIdentidad(ResultadoIdentidad.NoDisponible)
            : dni == DniExistente ? new(ResultadoIdentidad.Encontrado, new IdentidadPersona("PERSONA", "FICTICIA", "DE PRUEBA"))
            : new(ResultadoIdentidad.NoEncontrado));
    }
}
