using Sigh.Admision.Dominio.Contratos;
using Sigh.Admision.Dominio.Entidades;
using Sigh.Compartido.Errores;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Tiempo;
using Sigh.Hce.Aplicacion.Fachada;

namespace Sigh.Admision.Aplicacion.Pacientes;

/// <param name="RegistroManual">No consulta el servicio de identidad: queda sin verificar (RF02).</param>
public sealed record RegistrarPacienteComando(DatosPaciente Datos, bool RegistroManual, Actor Actor);

/// <summary>
/// Registra al paciente y abre su historia en una sola transacción (HU01, FR-005). Con DNI validado se
/// guardan los nombres oficiales, aunque el cliente envíe otros (FR-002).
/// </summary>
public sealed class RegistrarPacienteCasoUso(IRepositorioPacientes pacientes, IServicioIdentidad identidad,
    IHceFachada hce, IUnidadDeTrabajo unidad, IReloj reloj)
{
    public async Task<PacienteDto> EjecutarAsync(RegistrarPacienteComando comando, CancellationToken ct = default)
    {
        var datos = comando.Datos;
        var documento = Paciente.NormalizarDocumento(datos.TipoDocumento, datos.NumeroDocumento);
        if (documento is not null && await pacientes.ObtenerPorDocumentoAsync(datos.TipoDocumento, documento, ct) is not null)
            throw new ConflictoError("Ya existe un paciente con ese documento.");

        var verificada = false;
        if (datos.TipoDocumento == TipoDocumento.Dni && !comando.RegistroManual
            && await identidad.ValidarDniAsync(documento!, ct) is { Resultado: ResultadoIdentidad.Encontrado, Identidad: { } oficial })
        {
            datos = datos with { Nombres = oficial.Nombres, ApellidoPaterno = oficial.ApellidoPaterno, ApellidoMaterno = oficial.ApellidoMaterno };
            verificada = true;
        }
        var paciente = Paciente.Registrar(datos, verificada, reloj);

        await unidad.EjecutarEnTransaccionAsync(async () =>
        {
            var historia = await hce.AbrirHistoriaAsync(paciente.Id,
                new ActorHce(comando.Actor.Id, comando.Actor.Rol, AccionesAdmision.Modulo), ct);
            paciente.VincularHistoria(historia.HistoriaId, historia.Numero);
            await pacientes.AgregarAsync(paciente, ct);
        }, ct);
        return PacienteDto.Desde(paciente);
    }
}
