using Microsoft.EntityFrameworkCore;
using Sigh.Administracion.Dominio.Bitacora;
using Sigh.Administracion.Dominio.Catalogos;
using Sigh.Administracion.Dominio.Seguridad;
using Sigh.Administracion.Dominio.Usuarios;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Persistencia.EfCore;

namespace Sigh.Administracion.Infraestructura.Persistencia;

/// <summary>Contexto de EF Core del módulo Administración, dueño del esquema "administracion" (principio II).</summary>
public sealed class AdministracionDbContext(DbContextOptions<AdministracionDbContext> opciones, ConexionOltp? conexion = null)
    : ContextoModulo(opciones, Esquema, conexion)
{
    public const string Esquema = "administracion";

    public DbSet<EventoSeguridad> EventosSeguridad => Set<EventoSeguridad>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<ElementoCatalogo> ElementosCatalogo => Set<ElementoCatalogo>();
    public DbSet<EntradaBitacora> EntradasBitacora => Set<EntradaBitacora>();
}
