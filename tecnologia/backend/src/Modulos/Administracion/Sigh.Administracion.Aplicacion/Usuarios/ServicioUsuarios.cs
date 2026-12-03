using Sigh.Administracion.Aplicacion.Publico;
using Sigh.Administracion.Dominio.Contratos;
using Sigh.Administracion.Dominio.Roles;
using Sigh.Administracion.Dominio.Usuarios;

namespace Sigh.Administracion.Aplicacion.Usuarios;

/// <summary>Implementación de <see cref="IServicioUsuarios"/>, interna al módulo.</summary>
internal sealed class ServicioUsuarios(IRepositorioUsuarios usuarios) : IServicioUsuarios
{
    private const int TamanoPagina = 100;

    public async Task<IReadOnlyCollection<Guid>> ObtenerActivosPorRolAsync(string rol, CancellationToken ct = default)
    {
        if (!Enum.GetNames<CodigoRol>().Contains(rol))
            return [];
        var filtro = new FiltroUsuarios(null, Enum.Parse<CodigoRol>(rol), EstadoUsuario.Activo);
        var ids = new List<Guid>();
        for (var pagina = 1; ; pagina++)
        {
            var resultado = await usuarios.ListarAsync(filtro, pagina, TamanoPagina, ct);
            ids.AddRange(resultado.Elementos.Select(u => u.Id));
            if (resultado.Elementos.Count < TamanoPagina)
                return ids;
        }
    }

    public async Task<bool> EstaActivoAsync(Guid usuarioId, CancellationToken ct = default) =>
        await usuarios.ObtenerPorIdAsync(usuarioId, ct) is { Estado: EstadoUsuario.Activo };
}
