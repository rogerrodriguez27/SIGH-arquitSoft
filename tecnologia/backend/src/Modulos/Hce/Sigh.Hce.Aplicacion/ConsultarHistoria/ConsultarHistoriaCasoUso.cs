using Sigh.Compartido.Errores;
using Sigh.Compartido.Persistencia;
using Sigh.Hce.Dominio.Contratos;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Aplicacion.ConsultarHistoria;

/// <summary>La consulta y su registro en la bitácora se confirman juntos: sin registro no hay lectura (RN-06).</summary>
public sealed class ConsultarHistoriaCasoUso(IRepositorioHistorias historias, IRepositorioIndicaciones indicaciones,
    IBitacoraAuditoria bitacora, IUnidadDeTrabajo unidad)
{
    public async Task<HistoriaDto> EjecutarAsync(Guid pacienteId, Profesional medico, CancellationToken ct = default)
    {
        var historia = await historias.ObtenerCompletaAsync(pacienteId, ct)
            ?? throw new RecursoNoEncontradoError("El paciente no tiene historia clínica.");
        var recetas = (await indicaciones.ObtenerRecetasAsync(historia.Id, ct)).ToLookup(r => r.AtencionId);
        var ordenes = (await indicaciones.ObtenerOrdenesAsync(historia.Id, ct)).ToLookup(o => o.AtencionId);

        await unidad.EjecutarEnTransaccionAsync(() => bitacora.RegistrarAccesoAsync(medico.Id, AccionesHce.RolMedico,
            AccionesHce.ConsultarHistoria, historia.Id, ct: ct), ct);

        return new HistoriaDto(historia.Id, historia.PacienteId, historia.Numero, historia.AbiertaEn,
            [.. historia.Antecedentes.OrderByDescending(a => a.RegistradoEn)
                .Select(a => new AntecedenteDto(a.Id, a.Descripcion, a.AutorNombre, a.RegistradoEn))],
            [.. historia.Atenciones.OrderByDescending(a => a.RegistradaEn)
                .Select(a => new AtencionDto(a.Id, a.MedicoId, a.MedicoNombre, a.FechaFirma, a.Evolucion, a.Tratamiento,
                    a.Diagnosticos,
                    [.. a.Notas.OrderBy(n => n.RegistradaEn).Select(n => new NotaDto(n.Id, n.Texto, n.AutorNombre, n.RegistradaEn))],
                    [.. recetas[a.Id].OrderByDescending(r => r.EmitidaEn)
                        .Select(r => new RecetaDto(r.Id, r.Estado, r.EmitidaEn, r.DispensadaEn, r.Items))],
                    [.. ordenes[a.Id].OrderByDescending(o => o.EmitidaEn)
                        .Select(o => new OrdenDto(o.Id, o.Estado, o.EmitidaEn, o.AtendidaEn, o.Examenes, o.Resultados))]))]);
    }
}
