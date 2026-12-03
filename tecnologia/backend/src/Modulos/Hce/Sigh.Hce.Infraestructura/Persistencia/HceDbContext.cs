using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Persistencia.EfCore;
using Sigh.Hce.Dominio.Entidades;

namespace Sigh.Hce.Infraestructura.Persistencia;

/// <summary>Contexto de EF Core del módulo HCE, dueño del esquema "hce" (principio II).</summary>
public sealed class HceDbContext(DbContextOptions<HceDbContext> opciones, ConexionOltp? conexion = null)
    : ContextoModulo(opciones, Esquema, conexion)
{
    public const string Esquema = "hce";
    public const string SecuenciaHistorias = "numero_historia";

    public DbSet<HistoriaClinica> Historias => Set<HistoriaClinica>();
    public DbSet<Antecedente> Antecedentes => Set<Antecedente>();
    public DbSet<Atencion> Atenciones => Set<Atencion>();
    public DbSet<NotaCorreccion> Notas => Set<NotaCorreccion>();
    public DbSet<Receta> Recetas => Set<Receta>();
    public DbSet<OrdenExamen> Ordenes => Set<OrdenExamen>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasSequence<long>(SecuenciaHistorias, Esquema);
        base.OnModelCreating(modelBuilder);
    }
}

/// <summary>Solo para generar migraciones con "dotnet ef": la cadena no tiene credenciales (principio VI).</summary>
internal sealed class FabricaDisenoHce : IDesignTimeDbContextFactory<HceDbContext>
{
    public HceDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<HceDbContext>()
        .UseNpgsql("Host=localhost;Database=sigh_oltp", DependencyInjection.ConfigurarNpgsql).Options);
}
