using Sigh.Compartido.Errores;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Tiempo;
using Sigh.Hce.Dominio.Contratos;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Aplicacion.Atenciones;

/// <summary>Agrega una nota de corrección a una atención firmada, sin cambiar el original (RN-05).</summary>
public sealed class AgregarNotaCorreccionCasoUso(IRepositorioHistorias historias, IBitacoraAuditoria bitacora,
    IUnidadDeTrabajo unidad, IReloj reloj)
{
    public async Task<Guid> EjecutarAsync(Guid atencionId, Profesional medico, string texto, CancellationToken ct = default)
    {
        var atencion = await historias.ObtenerAtencionAsync(atencionId, ct)
            ?? throw new RecursoNoEncontradoError("La atención no existe.");
        var nota = atencion.AgregarNotaCorreccion(medico, texto, reloj);

        await unidad.EjecutarEnTransaccionAsync(async () =>
        {
            await historias.GuardarNotaAsync(nota, ct);
            await bitacora.RegistrarAccesoAsync(medico.Id, AccionesHce.RolMedico,
                AccionesHce.AgregarNotaCorreccion, atencion.HistoriaClinicaId, ct: ct);
        }, ct);
        return nota.Id;
    }
}
