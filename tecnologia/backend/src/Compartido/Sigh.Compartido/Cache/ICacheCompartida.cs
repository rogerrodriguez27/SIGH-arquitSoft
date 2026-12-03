namespace Sigh.Compartido.Cache;

/// <summary>
/// Caché compartida entre instancias (ADR-006). No es fuente de verdad: si falla, se comporta como si
/// el dato no estuviera guardado y nunca lanza un error (constitución, principio IV).
/// </summary>
public interface ICacheCompartida
{
    Task<string?> ObtenerAsync(string clave);

    Task GuardarAsync(string clave, string valor, TimeSpan duracion);

    Task EliminarAsync(string clave);
}

/// <summary>
/// Claves de la caché. Las usan el módulo que guarda el dato y el dueño del dato, que las borra cuando
/// cambia (spec 002, FR-010).
/// </summary>
public static class ClavesCache
{
    public static string Catalogo(string tipo, string codigo) =>
        $"sigh:catalogo:v1:{tipo.ToLowerInvariant()}:{codigo.Trim().ToUpperInvariant()}";
}
