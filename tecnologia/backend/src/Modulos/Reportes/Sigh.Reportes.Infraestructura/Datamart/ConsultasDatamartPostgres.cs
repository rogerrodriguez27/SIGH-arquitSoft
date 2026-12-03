using Microsoft.Extensions.Configuration;
using Npgsql;
using NpgsqlTypes;
using Sigh.Compartido.Errores;
using Sigh.Reportes.Dominio.Contratos;

namespace Sigh.Reportes.Infraestructura.Datamart;

/// <summary>
/// Lee sigh_olap con el usuario de solo lectura (ConnectionStrings__SighOlap). Si el datamart no responde, solo los
/// reportes fallan, con un error controlado (spec 007).
/// </summary>
internal sealed class ConsultasDatamartPostgres : IConsultasDatamart, IAsyncDisposable
{
    private readonly NpgsqlDataSource? _datos;

    public ConsultasDatamartPostgres(IConfiguration configuracion) =>
        _datos = configuracion.GetConnectionString("SighOlap") is { Length: > 0 } cadena ? NpgsqlDataSource.Create(cadena) : null;

    public ValueTask DisposeAsync() => _datos?.DisposeAsync() ?? ValueTask.CompletedTask;

    public Task<IReadOnlyList<CasosAgrupados>> ConsultarCasosAsync(FiltroCasos filtro, int maximo, CancellationToken ct = default) =>
        LeerAsync("""
            SELECT date_trunc($1, h.fecha::timestamp)::date, h.codigo_cie10, d.descripcion, h.distrito, sum(h.casos)::int
            FROM dw.hecho_diagnostico h JOIN dw.dim_diagnostico d USING (codigo_cie10)
            WHERE h.fecha BETWEEN $2 AND $3 AND ($4::text IS NULL OR h.codigo_cie10 ILIKE $4 || '%') AND ($5::text IS NULL OR h.distrito = $5)
            GROUP BY 1, 2, 3, 4 ORDER BY 1 DESC, 5 DESC, 2, 4 LIMIT $6
            """,
            r => new CasosAgrupados(r.GetFieldValue<DateOnly>(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetInt32(4)), ct,
            Texto(filtro.Periodo switch { Periodo.Dia => "day", Periodo.Semana => "week", _ => "month" }),
            new() { Value = filtro.Desde }, new() { Value = filtro.Hasta }, Texto(Escapar(filtro.Codigo)), Texto(filtro.Distrito?.Trim().ToUpperInvariant()),
            new() { Value = maximo });

    public Task<IReadOnlyList<AlertaDetectada>> ConsultarAlertasAsync(int maximo, CancellationToken ct = default) =>
        LeerAsync("""
            SELECT a.id, a.codigo_cie10, d.descripcion, a.distrito, a.semana_inicio, a.casos, a.promedio, a.umbral, a.detectada_en
            FROM dw.alertas a JOIN dw.dim_diagnostico d USING (codigo_cie10) ORDER BY a.detectada_en DESC LIMIT $1
            """,
            r => new AlertaDetectada(r.GetGuid(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetFieldValue<DateOnly>(4), r.GetInt32(5),
                r.GetDecimal(6), r.GetDecimal(7), r.GetFieldValue<DateTimeOffset>(8)), ct, new NpgsqlParameter { Value = maximo });

    public async Task<bool> ExisteAlertaAsync(Guid id, CancellationToken ct = default) =>
        (await LeerAsync("SELECT 1 FROM dw.alertas WHERE id = $1", r => r.GetInt32(0), ct, new NpgsqlParameter { Value = id })).Count > 0;

    public async Task<DateTimeOffset?> UltimaCargaAsync(CancellationToken ct = default) =>
        (await LeerAsync("SELECT fin FROM dw.control_etl ORDER BY id DESC LIMIT 1", r => (DateTimeOffset?)r.GetFieldValue<DateTimeOffset>(0), ct)).FirstOrDefault();

    private async Task<IReadOnlyList<T>> LeerAsync<T>(string sql, Func<NpgsqlDataReader, T> mapear, CancellationToken ct, params NpgsqlParameter[] parametros)
    {
        if (_datos is null)
            throw new ConflictoError("El datamart analítico no está configurado.");
        try
        {
            await using var comando = _datos.CreateCommand(sql);
            comando.CommandTimeout = 15;
            comando.Parameters.AddRange(parametros);
            await using var lector = await comando.ExecuteReaderAsync(ct);
            var filas = new List<T>();
            while (await lector.ReadAsync(ct))
                filas.Add(mapear(lector));
            return filas;
        }
        catch (NpgsqlException e) when (e.IsTransient || e.InnerException is System.Net.Sockets.SocketException or TimeoutException
            || e is PostgresException { SqlState: PostgresErrorCodes.UndefinedTable or PostgresErrorCodes.InvalidSchemaName })
        {
            throw new ConflictoError("El datamart analítico no está disponible en este momento.");
        }
    }

    private static NpgsqlParameter Texto(string? valor) => new() { Value = (object?)valor ?? DBNull.Value, NpgsqlDbType = NpgsqlDbType.Text };

    private static string? Escapar(string? codigo) => string.IsNullOrWhiteSpace(codigo) ? null
        : codigo.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
