using Sigh.Admision.Dominio.Contratos;
using Sigh.Compartido.Errores;
using Sigh.Compartido.Textos;

namespace Sigh.Admision.Aplicacion.Pacientes;

/// <summary>Busca por documento, nombres y apellidos o número de historia (HU02, RF03).</summary>
public sealed class BuscarPacientesCasoUso(IRepositorioPacientes pacientes)
{
    private const int Maximo = 20;

    public async Task<IReadOnlyList<PacienteDto>> EjecutarAsync(string busqueda, CancellationToken ct = default)
    {
        var texto = TextoNormalizado.De(busqueda);
        if (texto.Length < 3)
            throw new ReglaNegocioError("Escriba al menos 3 caracteres para buscar.");
        var palabras = texto.Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct().Take(6).ToList();
        return [.. (await pacientes.BuscarAsync(palabras, Maximo, ct)).Select(PacienteDto.Desde)];
    }

    public async Task<PacienteDto> ObtenerAsync(Guid id, CancellationToken ct = default) =>
        PacienteDto.Desde(await pacientes.ObtenerAsync(id, ct) ?? throw new RecursoNoEncontradoError("El paciente no existe."));
}
