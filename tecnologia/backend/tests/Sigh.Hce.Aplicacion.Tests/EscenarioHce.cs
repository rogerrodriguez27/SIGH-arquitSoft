using Sigh.Compartido.Cache;
using Sigh.Compartido.Eventos;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Tiempo;
using Sigh.Hce.Aplicacion.Fachada;
using Sigh.Hce.Dominio.Contratos;
using Sigh.Hce.Dominio.Entidades;
using Sigh.Hce.Infraestructura.Persistencia;

namespace Sigh.Hce.Aplicacion.Tests;

internal sealed class UnidadFalsa : IUnidadDeTrabajo
{
    public bool TransaccionActiva { get; private set; }

    public async Task EjecutarEnTransaccionAsync(Func<Task> operacion, CancellationToken ct = default)
    {
        TransaccionActiva = true;
        try { await operacion(); }
        finally { TransaccionActiva = false; }
    }
}

internal sealed class BitacoraFalsa(UnidadFalsa unidad) : IBitacoraAuditoria
{
    public List<(string Accion, Guid HistoriaId, string Modulo, bool Permitido)> Entradas { get; } = [];

    public Task RegistrarAccesoAsync(Guid usuarioId, string rol, string accion, Guid historiaId, string moduloOrigen = "Hce", CancellationToken ct = default)
    {
        Assert.True(unidad.TransaccionActiva, "El acceso permitido se registra dentro de la transacción (FR-022).");
        Entradas.Add((accion, historiaId, moduloOrigen, true));
        return Task.CompletedTask;
    }

    public Task RegistrarIntentoDenegadoAsync(Guid usuarioId, string rol, string accion, Guid historiaId, CancellationToken ct = default)
    {
        Entradas.Add((accion, historiaId, "Hce", false));
        return Task.CompletedTask;
    }
}

internal sealed class CatalogosFalsos : ICatalogoCie10, ICatalogoMedicamentos, ICatalogoExamenes
{
    public int Consultas { get; private set; }

    Task<Diagnostico?> ICatalogoCie10.BuscarAsync(string codigo, CancellationToken ct)
    {
        Consultas++;
        return Task.FromResult(codigo == "J18.9" ? new Diagnostico(codigo, "Neumonía") : null);
    }

    Task<MedicamentoCatalogo?> ICatalogoMedicamentos.BuscarAsync(string codigo, CancellationToken ct) =>
        Task.FromResult(codigo == "MED-001" ? new MedicamentoCatalogo(codigo, "Paracetamol 500 mg") : null);

    Task<ExamenSolicitado?> ICatalogoExamenes.BuscarAsync(string codigo, CancellationToken ct) =>
        Task.FromResult(codigo == "LAB-001" ? new ExamenSolicitado(codigo, "Hemoglobina", "g/dL", "12-16") : null);
}

/// <summary>Módulo HCE en memoria con un paciente ficticio que ya tiene historia.</summary>
internal sealed class EscenarioHce
{
    public static readonly Profesional Medico = new(Guid.NewGuid(), "med01");
    public UnidadFalsa Unidad { get; } = new();
    public RepositorioHistoriasEnMemoria Historias { get; } = new();
    public RepositorioIndicacionesEnMemoria Indicaciones { get; } = new();
    public CatalogosFalsos Catalogos { get; } = new();
    public BitacoraFalsa Bitacora { get; }
    public EventosFalsos Eventos { get; } = new();
    public IReloj Reloj { get; } = new RelojSistema();
    public Guid PacienteId { get; } = Guid.NewGuid();
    public HceFachada Fachada { get; }

    public EscenarioHce()
    {
        Bitacora = new BitacoraFalsa(Unidad);
        Fachada = new HceFachada(Historias, Indicaciones, Bitacora, Unidad, Reloj);
        Historias.AgregarHistoriaAsync(HistoriaClinica.Abrir(PacienteId, 1, Reloj)).GetAwaiter().GetResult();
    }

    public Aplicacion.RegistrarAtencion.RegistrarAtencionCasoUso RegistrarAtencion => new(Historias, Catalogos, Bitacora, Unidad, Reloj);

    public Task<Guid> AtencionAsync() =>
        RegistrarAtencion.EjecutarAsync(new(PacienteId, Medico, "Tos y fiebre", ["J18.9"], "Reposo"));

    public Task<Guid> RecetaAsync(Guid atencionId, Profesional? medico = null, string codigo = "MED-001") =>
        new Indicaciones.EmitirRecetaCasoUso(Historias, Indicaciones, Catalogos, Bitacora, Unidad, Eventos, Reloj)
            .EjecutarAsync(atencionId, medico ?? Medico, [new(codigo, "1 tableta", "Cada 8 horas", 3, 9)]);

    public Task<Guid> OrdenAsync(Guid atencionId, string codigo = "LAB-001") =>
        new Indicaciones.SolicitarExamenesCasoUso(Historias, Indicaciones, Catalogos, Bitacora, Unidad, Eventos, Reloj)
            .EjecutarAsync(atencionId, Medico, [codigo]);
}

internal sealed class CacheEnMemoria : ICacheCompartida
{
    public Dictionary<string, string> Datos { get; } = [];

    public Task<string?> ObtenerAsync(string clave) => Task.FromResult(Datos.GetValueOrDefault(clave));

    public Task GuardarAsync(string clave, string valor, TimeSpan duracion)
    {
        Datos[clave] = valor;
        return Task.CompletedTask;
    }

    public Task EliminarAsync(string clave)
    {
        Datos.Remove(clave);
        return Task.CompletedTask;
    }
}

internal sealed class EventosFalsos : IPublicadorEventos
{
    public List<IEventoDominio> Publicados { get; } = [];

    public Task PublicarAsync<T>(T evento, CancellationToken ct = default) where T : IEventoDominio
    {
        Publicados.Add(evento);
        return Task.CompletedTask;
    }
}
