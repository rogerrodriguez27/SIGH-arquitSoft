using Sigh.Administracion.Infraestructura.Catalogos;

namespace Sigh.Api.Arranque;

/// <summary>Carga los catálogos iniciales en el primer arranque (spec 002, FR-011).</summary>
public static class CargarCatalogosIniciales
{
    public static async Task CargarCatalogosInicialesAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue("Catalogos:CargaInicial", true))
            return;
        await using var ambito = app.Services.CreateAsyncScope();
        var cargados = await ambito.ServiceProvider.GetRequiredService<CargaInicialCatalogos>().EjecutarAsync();
        if (cargados > 0)
            app.Logger.LogInformation("Se cargaron {Cantidad} elementos en los catálogos iniciales.", cargados);
    }
}
