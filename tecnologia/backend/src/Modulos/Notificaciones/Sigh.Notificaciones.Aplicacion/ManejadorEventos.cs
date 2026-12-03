using Sigh.Admision.Aplicacion.Publico;
using Sigh.Compartido.Eventos;
using Sigh.Compartido.Tiempo;
using Sigh.Farmacia.Aplicacion.Publico;
using Sigh.Hce.Aplicacion.Fachada;
using Sigh.Laboratorio.Aplicacion.Publico;
using Sigh.Notificaciones.Dominio.Contratos;
using Sigh.Notificaciones.Dominio.Entidades;

namespace Sigh.Notificaciones.Aplicacion;

/// <summary>
/// Patrón Observer (ADR-014): convierte cada evento en un aviso para quien corresponde (RF25, RF26). Guarda en la
/// misma transacción del evento; el push lo envía después <see cref="EnviarPendientesCasoUso"/>.
/// </summary>
public sealed class ManejadorEventos(IRepositorioNotificaciones notificaciones, IReloj reloj) :
    IManejadorEvento<PacientePrioridadUno>, IManejadorEvento<OrdenLaboratorioEmitida>, IManejadorEvento<ResultadoLaboratorioRegistrado>,
    IManejadorEvento<RecetaEmitida>, IManejadorEvento<StockBajo>, IManejadorEvento<MedicamentoPorVencer>,
    IManejadorEvento<AlertaEpidemiologicaDetectada>
{
    public Task ManejarAsync(PacientePrioridadUno evento, CancellationToken ct = default) =>
        AvisarAsync(TipoNotificacion.PacientePrioridadUno, "Medico", "/cola", ct);

    public Task ManejarAsync(OrdenLaboratorioEmitida evento, CancellationToken ct = default) =>
        AvisarAsync(TipoNotificacion.OrdenLaboratorio, "PersonalLaboratorio", "/laboratorio", ct);

    public Task ManejarAsync(RecetaEmitida evento, CancellationToken ct = default) =>
        AvisarAsync(TipoNotificacion.RecetaEmitida, "Farmaceutico", "/recetas", ct);

    public Task ManejarAsync(StockBajo evento, CancellationToken ct = default) =>
        AvisarAsync(TipoNotificacion.StockBajo, "Farmaceutico", "/inventario", ct);

    public Task ManejarAsync(MedicamentoPorVencer evento, CancellationToken ct = default) =>
        AvisarAsync(TipoNotificacion.MedicamentoPorVencer, "Farmaceutico", "/inventario", ct);

    public Task ManejarAsync(AlertaEpidemiologicaDetectada evento, CancellationToken ct = default) =>
        AvisarAsync(TipoNotificacion.AlertaEpidemiologica, "Epidemiologo", "/alertas", ct);

    public Task ManejarAsync(ResultadoLaboratorioRegistrado evento, CancellationToken ct = default) =>
        notificaciones.AgregarAsync(Notificacion.ParaUsuario(TipoNotificacion.ResultadoLaboratorio, evento.MedicoId,
            $"/pacientes/{evento.PacienteId}/historia", reloj), ct);

    private Task AvisarAsync(TipoNotificacion tipo, string rol, string enlace, CancellationToken ct) =>
        notificaciones.AgregarAsync(Notificacion.ParaRol(tipo, rol, enlace, reloj), ct);
}
