using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Sigh.Admision.Dominio.Contratos;

namespace Sigh.Admision.Infraestructura.Identidad;

/// <summary>
/// Adapter de APIPERU (ADR-009, docs.apiperu.dev): POST {BaseUrl}/dni con token Bearer. Cualquier falla
/// (tiempo agotado, cuota, token, circuito abierto o formato inesperado) es "no disponible", para que la
/// admisión continúe con registro manual (RF02, EQ-03). Los logs nunca llevan el DNI ni el token.
/// </summary>
internal sealed class AdaptadorApiPeru(HttpClient http, IOptions<OpcionesApiPeru> opciones, ILogger<AdaptadorApiPeru> logger)
    : IServicioIdentidad
{
    private static readonly RespuestaIdentidad NoDisponible = new(ResultadoIdentidad.NoDisponible);

    public async Task<RespuestaIdentidad> ValidarDniAsync(string dni, CancellationToken ct = default)
    {
        var (baseUrl, token) = (opciones.Value.BaseUrl.TrimEnd('/'), opciones.Value.Token);
        if (token.Length == 0 || !Uri.TryCreate($"{baseUrl}/dni", UriKind.Absolute, out var url))
            return NoDisponible;

        try
        {
            using var peticion = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(new { dni }) };
            peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            peticion.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            using var respuesta = await http.SendAsync(peticion, ct);

            if (respuesta.IsSuccessStatusCode || respuesta.StatusCode == HttpStatusCode.NotFound)
                return Traducir(await respuesta.Content.ReadFromJsonAsync<Respuesta>(ct));
            logger.LogWarning("El servicio de identidad respondió {Estado}", (int)respuesta.StatusCode);
        }
        catch (Exception e) when (e is HttpRequestException or ExecutionRejectedException or JsonException
            || (e is OperationCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogWarning("El servicio de identidad no está disponible: {Motivo}", e.GetType().Name);
        }
        return NoDisponible;
    }

    private static RespuestaIdentidad Traducir(Respuesta? r) => r switch
    {
        { Success: true, Data: { Nombres.Length: > 0, ApellidoPaterno.Length: > 0 } d } => new(ResultadoIdentidad.Encontrado,
            new IdentidadPersona(d.Nombres, d.ApellidoPaterno, d.ApellidoMaterno ?? string.Empty)),
        { Success: false, Code: "document_not_found" } => new(ResultadoIdentidad.NoEncontrado),
        _ => NoDisponible,
    };

    private sealed record Respuesta(
        [property: JsonPropertyName("success")] bool Success,
        [property: JsonPropertyName("code")] string? Code,
        [property: JsonPropertyName("data")] Datos? Data);

    private sealed record Datos(
        [property: JsonPropertyName("nombres")] string? Nombres,
        [property: JsonPropertyName("apellido_paterno")] string? ApellidoPaterno,
        [property: JsonPropertyName("apellido_materno")] string? ApellidoMaterno);
}
