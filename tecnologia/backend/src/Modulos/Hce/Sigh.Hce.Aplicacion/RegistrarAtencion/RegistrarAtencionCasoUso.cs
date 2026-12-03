using Sigh.Compartido.Errores;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Tiempo;
using Sigh.Hce.Dominio.Contratos;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Aplicacion.RegistrarAtencion;

/// <summary>Registra y firma una atención (HU05, RF08, RF09, RN-01 a RN-04 y RN-06).</summary>
public sealed class RegistrarAtencionCasoUso(IRepositorioHistorias historias, ICatalogoCie10 cie10,
    IBitacoraAuditoria bitacora, IUnidadDeTrabajo unidad, IReloj reloj)
{
    public async Task<Guid> EjecutarAsync(RegistrarAtencionComando comando, CancellationToken ct = default)
    {
        var historia = await historias.ObtenerPorPacienteAsync(comando.PacienteId, ct)
            ?? throw new RecursoNoEncontradoError("RN-01: el paciente no tiene historia clínica.");

        var diagnosticos = new List<Diagnostico>();
        foreach (var codigo in comando.CodigosCie10)
        {
            diagnosticos.Add(await cie10.BuscarAsync(codigo, ct)
                ?? throw new ReglaNegocioError($"RN-02: el código CIE-10 '{codigo}' no es válido."));
        }

        var atencion = historia.RegistrarAtencion(comando.Medico, comando.Evolucion, diagnosticos, comando.Tratamiento, reloj);
        atencion.Firmar(comando.Medico.Id, reloj);

        await unidad.EjecutarEnTransaccionAsync(async () =>
        {
            await historias.GuardarAtencionAsync(atencion, ct);
            await bitacora.RegistrarAccesoAsync(comando.Medico.Id, AccionesHce.RolMedico,
                AccionesHce.RegistrarAtencion, historia.Id, ct: ct);
        }, ct);
        return atencion.Id;
    }
}
