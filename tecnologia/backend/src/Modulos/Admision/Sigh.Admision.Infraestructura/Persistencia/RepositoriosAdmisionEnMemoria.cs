using System.Collections.Concurrent;
using Sigh.Admision.Dominio.Contratos;
using Sigh.Admision.Dominio.Entidades;
using Sigh.Compartido.Errores;

namespace Sigh.Admision.Infraestructura.Persistencia;

/// <summary>Implementación en memoria para las pruebas (docs §6.5).</summary>
public sealed class RepositorioPacientesEnMemoria : IRepositorioPacientes
{
    private readonly ConcurrentDictionary<Guid, Paciente> _pacientes = new();

    public Task<Paciente?> ObtenerAsync(Guid id, CancellationToken ct = default) => Task.FromResult(_pacientes.GetValueOrDefault(id));

    public Task<IReadOnlyList<Paciente>> ObtenerVariosAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Paciente>>([.. ids.Where(_pacientes.ContainsKey).Select(id => _pacientes[id])]);

    public Task<Paciente?> ObtenerPorDocumentoAsync(TipoDocumento tipo, string numero, CancellationToken ct = default) =>
        Task.FromResult(_pacientes.Values.FirstOrDefault(p => p.TipoDocumento == tipo && p.NumeroDocumento == numero));

    public Task<IReadOnlyList<Paciente>> BuscarAsync(IReadOnlyCollection<string> palabras, int maximo, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Paciente>>([.. _pacientes.Values.Where(p => palabras.All(p.TextoBusqueda.Contains)).Take(maximo)]);

    public Task AgregarAsync(Paciente paciente, CancellationToken ct = default)
    {
        _pacientes[paciente.Id] = paciente;
        return Task.CompletedTask;
    }
}

public sealed class RepositorioIngresosEnMemoria : IRepositorioIngresos
{
    private readonly ConcurrentDictionary<Guid, Ingreso> _ingresos = new();

    public Task<Ingreso?> ObtenerAsync(Guid id, CancellationToken ct = default) => Task.FromResult(_ingresos.GetValueOrDefault(id));

    public Task<IReadOnlyList<Ingreso>> ObtenerPorEstadoAsync(EstadoIngreso estado, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Ingreso>>([.. _ingresos.Values.Where(i => i.Estado == estado).OrderBy(i => i.Prioridad).ThenBy(i => i.RegistradoEn)]);

    public Task<IReadOnlyList<Ingreso>> ObtenerConTriajeAsync(Guid pacienteId, int maximo, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Ingreso>>([.. _ingresos.Values.Where(i => i.PacienteId == pacienteId && i.Triaje is not null)
            .OrderByDescending(i => i.RegistradoEn).Take(maximo)]);

    public Task AgregarAsync(Ingreso ingreso, CancellationToken ct = default)
    {
        if (_ingresos.Values.Any(i => i.PacienteId == ingreso.PacienteId && i.Abierto))
            throw new ConflictoError("El paciente ya tiene un ingreso abierto.");
        _ingresos[ingreso.Id] = ingreso;
        return Task.CompletedTask;
    }

    public Task ActualizarAsync(Ingreso ingreso, CancellationToken ct = default) => Task.CompletedTask;
}
