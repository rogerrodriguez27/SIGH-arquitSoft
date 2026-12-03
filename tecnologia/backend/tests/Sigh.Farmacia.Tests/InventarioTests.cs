using Sigh.Compartido.Errores;
using Sigh.Compartido.Eventos;
using Sigh.Compartido.Persistencia;
using Sigh.Compartido.Tiempo;
using Sigh.Farmacia.Aplicacion.Inventario;
using Sigh.Farmacia.Aplicacion.Publico;
using Sigh.Farmacia.Dominio.Contratos;
using Sigh.Farmacia.Dominio.Entidades;
using Sigh.Farmacia.Infraestructura.Persistencia;

namespace Sigh.Farmacia.Tests;

/// <summary>Inventario: stock vigente, descuento por vencimiento y avisos (spec 005). Datos ficticios.</summary>
public sealed class InventarioTests
{
    private sealed class RelojMovil : IReloj
    {
        public DateTimeOffset Ahora { get; set; } = new(2026, 12, 2, 8, 0, 0, TimeSpan.Zero);
    }

    private sealed class Dobles : ICatalogoMedicamentos, IUnidadDeTrabajo, IPublicadorEventos
    {
        public List<IEventoDominio> Eventos { get; } = [];
        public bool TransaccionActiva => true;
        public Task EjecutarEnTransaccionAsync(Func<Task> operacion, CancellationToken ct = default) => operacion();
        public Task<MedicamentoCatalogo?> BuscarAsync(string codigo, CancellationToken ct = default) =>
            Task.FromResult(codigo == "MED-001" ? new MedicamentoCatalogo(codigo, "Paracetamol") : null);
        public Task PublicarAsync<T>(T evento, CancellationToken ct = default) where T : IEventoDominio
        {
            Eventos.Add(evento);
            return Task.CompletedTask;
        }
    }

    private readonly RelojMovil _reloj = new();
    private readonly Dobles _dobles = new();
    private DateOnly Hoy => DateOnly.FromDateTime(_reloj.Ahora.UtcDateTime);

    private MedicamentoInventario ConLotes(params (int Dias, int Cantidad)[] lotes)
    {
        var medicamento = new MedicamentoInventario("MED-001", "Paracetamol");
        foreach (var (dias, cantidad) in lotes)
            medicamento.RegistrarLote($"L{dias}", Hoy.AddDays(dias), cantidad, Guid.NewGuid(), _reloj);
        return medicamento;
    }

    [Fact]
    public void Descuenta_primero_el_lote_que_vence_antes()
    {
        var m = ConLotes((300, 10), (60, 10));

        var salidas = m.Descontar(15, Hoy);

        Assert.Equal([("L60", 10), ("L300", 5)], salidas.Select(s => (m.Lotes.Single(l => l.Id == s.LoteId).Numero, s.Cantidad)));
        Assert.Equal(5, m.Stock(Hoy));
    }

    [Fact]
    public void Los_lotes_vencidos_no_cuentan_y_sin_stock_no_cambia_nada()
    {
        var m = ConLotes((5, 10), (300, 10));
        _reloj.Ahora = _reloj.Ahora.AddDays(5);

        Assert.Equal(10, m.Stock(Hoy));
        Assert.Throws<ReglaNegocioError>(() => m.Descontar(11, Hoy));
        Assert.Equal([10, 10], m.Lotes.Select(l => l.Disponible));
        Assert.True(m.StockBajo(Hoy));
    }

    [Fact]
    public void Rechaza_lotes_invalidos()
    {
        Assert.Throws<ReglaNegocioError>(() => ConLotes((0, 10)));
        Assert.Throws<ReglaNegocioError>(() => ConLotes((10, 0)));
        Assert.Throws<ReglaNegocioError>(() => ConLotes().RegistrarLote(" ", Hoy.AddDays(9), 1, Guid.NewGuid(), _reloj));
        Assert.Throws<ReglaNegocioError>(() => ConLotes().CambiarStockMinimo(-1));
    }

    [Fact]
    public async Task Registra_lotes_del_catalogo_y_avisa_una_sola_vez_por_lote_proximo_a_vencer()
    {
        var casoUso = new InventarioCasoUso(new RepositorioInventarioEnMemoria(), _dobles, _dobles, _dobles, _reloj);
        await Assert.ThrowsAsync<ReglaNegocioError>(() => casoUso.RegistrarLoteAsync("X", "L1", Hoy.AddDays(90), 10, Guid.NewGuid()));
        await casoUso.RegistrarLoteAsync("MED-001", "L1", Hoy.AddDays(20), 10, Guid.NewGuid());
        var m = await casoUso.RegistrarLoteAsync("MED-001", "L2", Hoy.AddDays(90), 30, Guid.NewGuid());

        Assert.Equal((40, false), (m.Stock, m.StockBajo));
        Assert.True((await casoUso.CambiarStockMinimoAsync("MED-001", 50)).StockBajo);
        Assert.Equal((1, 0), (await casoUso.AvisarVencimientosAsync(), await casoUso.AvisarVencimientosAsync()));
        Assert.Equal([new MedicamentoPorVencer("MED-001")], _dobles.Eventos);
    }

    [Fact]
    public void El_dominio_solo_referencia_la_biblioteca_base_y_Sigh_Compartido() =>
        Assert.DoesNotContain(typeof(Lote).Assembly.GetReferencedAssemblies(),
            a => !a.Name!.StartsWith("System", StringComparison.Ordinal) && a.Name is not ("Sigh.Compartido" or "netstandard"));
}
