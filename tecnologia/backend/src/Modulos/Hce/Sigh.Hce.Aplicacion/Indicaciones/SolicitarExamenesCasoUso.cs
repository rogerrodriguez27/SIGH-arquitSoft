using Sigh.Compartido.Errores;
using Sigh.Compartido.Eventos;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Tiempo;
using Sigh.Hce.Aplicacion.Fachada;
using Sigh.Hce.Dominio.Contratos;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Aplicacion.Indicaciones;

/// <summary>Solicita exámenes de laboratorio desde una atención firmada del médico (HU07, RF11).</summary>
public sealed class SolicitarExamenesCasoUso(IRepositorioHistorias historias, IRepositorioIndicaciones indicaciones,
    ICatalogoExamenes examenes, IBitacoraAuditoria bitacora, IUnidadDeTrabajo unidad, IPublicadorEventos eventos,
    IReloj reloj)
{
    public async Task<Guid> EjecutarAsync(Guid atencionId, Profesional medico, IReadOnlyList<string> codigos,
        CancellationToken ct = default)
    {
        var atencion = await historias.ObtenerAtencionDelAutorAsync(bitacora, atencionId, medico, AccionesHce.SolicitarExamenes, ct);

        var solicitados = new List<ExamenSolicitado>();
        foreach (var codigo in codigos)
        {
            solicitados.Add(await examenes.BuscarAsync(codigo, ct)
                ?? throw new ReglaNegocioError($"El examen '{codigo}' no está disponible en el catálogo."));
        }
        var orden = OrdenExamen.Solicitar(atencion, medico, solicitados, reloj);

        await unidad.EjecutarEnTransaccionAsync(async () =>
        {
            await indicaciones.AgregarAsync(orden, ct);
            await bitacora.RegistrarAccesoAsync(medico.Id, AccionesHce.RolMedico, AccionesHce.SolicitarExamenes,
                atencion.HistoriaClinicaId, ct: ct);
            await eventos.PublicarAsync(new OrdenLaboratorioEmitida(orden.Id), ct);
        }, ct);
        return orden.Id;
    }
}
