using Sigh.Compartido.Errores;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Tiempo;
using Sigh.Hce.Dominio.Contratos;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Aplicacion.Atenciones;

/// <summary>Agrega un antecedente a la historia del paciente (RF07).</summary>
public sealed class AgregarAntecedenteCasoUso(IRepositorioHistorias historias, IBitacoraAuditoria bitacora,
    IUnidadDeTrabajo unidad, IReloj reloj)
{
    public async Task<Guid> EjecutarAsync(Guid pacienteId, Profesional medico, string descripcion, CancellationToken ct = default)
    {
        var historia = await historias.ObtenerPorPacienteAsync(pacienteId, ct)
            ?? throw new RecursoNoEncontradoError("RN-01: el paciente no tiene historia clínica.");
        var antecedente = historia.AgregarAntecedente(medico, descripcion, reloj);

        await unidad.EjecutarEnTransaccionAsync(async () =>
        {
            await historias.GuardarAntecedenteAsync(antecedente, ct);
            await bitacora.RegistrarAccesoAsync(medico.Id, AccionesHce.RolMedico,
                AccionesHce.RegistrarAntecedente, historia.Id, ct: ct);
        }, ct);
        return antecedente.Id;
    }
}
