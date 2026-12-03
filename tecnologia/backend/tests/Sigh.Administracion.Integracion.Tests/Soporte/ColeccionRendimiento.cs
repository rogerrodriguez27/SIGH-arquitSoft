namespace Sigh.Administracion.Integracion.Tests.Soporte;

/// <summary>
/// Las pruebas que miden tiempos (SC-006, SC-007) se ejecutan solas: en paralelo con otras, la contención
/// de CPU y de contenedores contaminaría la medida.
/// </summary>
[CollectionDefinition(Nombre, DisableParallelization = true)]
public sealed class ColeccionRendimiento
{
    public const string Nombre = "Rendimiento";
}
