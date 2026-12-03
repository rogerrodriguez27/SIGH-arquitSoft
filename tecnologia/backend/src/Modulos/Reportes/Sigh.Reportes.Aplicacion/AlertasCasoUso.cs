using Sigh.Compartido.Errores;
using Sigh.Compartido.Tiempo;
using Sigh.Reportes.Dominio.Contratos;
using Sigh.Reportes.Dominio.Entidades;

namespace Sigh.Reportes.Aplicacion;

public sealed record RevisionDto(EstadoAlerta Estado, string Comentario, string Usuario, DateTimeOffset RegistradaEn);

public sealed record AlertaDto(Guid Id, string CodigoCie10, string Diagnostico, string Distrito, DateOnly SemanaInicio, int Casos,
    decimal Promedio, decimal Umbral, DateTimeOffset DetectadaEn, EstadoAlerta Estado, IReadOnlyList<RevisionDto> Revisiones);

/// <summary>Alertas epidemiológicas y su revisión (HU12, RF19). El estado es el de la última revisión.</summary>
public sealed class AlertasCasoUso(IConsultasDatamart datamart, IRepositorioRevisiones revisiones, IReloj reloj)
{
    private const int Maximo = 200;

    public async Task<IReadOnlyList<AlertaDto>> ListarAsync(CancellationToken ct = default)
    {
        var alertas = await datamart.ConsultarAlertasAsync(Maximo, ct);
        var porAlerta = (await revisiones.ObtenerAsync([.. alertas.Select(a => a.Id)], ct)).ToLookup(r => r.AlertaId);
        return [.. alertas.Select(a =>
        {
            var historial = porAlerta[a.Id].OrderByDescending(r => r.RegistradaEn)
                .Select(r => new RevisionDto(r.Estado, r.Comentario, r.UsuarioNombre, r.RegistradaEn)).ToList();
            return new AlertaDto(a.Id, a.CodigoCie10, a.Diagnostico, a.Distrito, a.SemanaInicio, a.Casos, a.Promedio, a.Umbral,
                a.DetectadaEn, historial.Count > 0 ? historial[0].Estado : EstadoAlerta.Pendiente, historial);
        })];
    }

    public async Task RevisarAsync(Guid alertaId, EstadoAlerta estado, string? comentario, Guid usuarioId, string usuario, CancellationToken ct = default)
    {
        if (!await datamart.ExisteAlertaAsync(alertaId, ct))
            throw new RecursoNoEncontradoError("La alerta no existe.");
        await revisiones.AgregarAsync(new RevisionAlerta(alertaId, estado, comentario, usuarioId, usuario, reloj), ct);
    }
}
