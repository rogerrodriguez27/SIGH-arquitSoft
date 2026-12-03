using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Sigh.Compartido.Persistencia;

namespace Sigh.Compartido.Persistencia.EfCore;

/// <summary>
/// Base de los contextos de EF Core de cada módulo (spec 003, D1): un esquema por módulo (principio II),
/// nombres snake_case, concurrencia optimista con la columna version y unión a la transacción compartida
/// de la petición (spec 001, research D3).
/// </summary>
public abstract class ContextoModulo(DbContextOptions opciones, string esquema, ConexionOltp? conexion) : DbContext(opciones)
{
    /// <summary>Propiedad sombra de las entidades con concurrencia optimista.</summary>
    public const string PropiedadVersion = "Version";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(esquema);
        modelBuilder.ApplyConfigurationsFromAssembly(GetType().Assembly);
        foreach (var propiedad in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetProperties()))
        {
            if (propiedad.GetColumnName() == propiedad.Name)
                propiedad.SetColumnName(ASnakeCase(propiedad.Name));
        }
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Se une a la transacción compartida activa; si ya terminó, deja de usarla (varias transacciones por petición).
        if (conexion is not null
            && !ReferenceEquals(Database.CurrentTransaction?.GetDbTransaction(), conexion.Transaccion))
        {
            await Database.UseTransactionAsync(conexion.Transaccion, cancellationToken);
        }

        foreach (var entrada in ChangeTracker.Entries().Where(e => e.State == EntityState.Modified
            && e.Metadata.FindProperty(PropiedadVersion) is not null))
        {
            var version = entrada.Property(PropiedadVersion);
            version.CurrentValue = (int)version.OriginalValue! + 1;
        }

        return await base.SaveChangesAsync(cancellationToken);
    }

    private static string ASnakeCase(string nombre)
    {
        var resultado = new StringBuilder();
        for (var i = 0; i < nombre.Length; i++)
        {
            if (i > 0 && char.IsUpper(nombre[i]))
                resultado.Append('_');
            resultado.Append(char.ToLowerInvariant(nombre[i]));
        }
        return resultado.ToString();
    }
}
