using Sigh.Administracion.Dominio.Catalogos;
using Sigh.Compartido.Errores;

namespace Sigh.Administracion.Dominio.Tests.Catalogos;

/// <summary>Reglas de los catálogos (spec 002, FR-002 a FR-004; RC17).</summary>
public sealed class ElementoCatalogoTests
{
    [Theory]
    [InlineData(" j18 ", "J18")]
    [InlineData("e11.9", "E11.9")]
    [InlineData("S72.01", "S72.01")]
    public void Acepta_y_normaliza_codigos_cie10(string ingresado, string esperado)
    {
        var elemento = ElementoCatalogo.Crear(TipoCatalogo.Cie10, ingresado, new("Diagnóstico ficticio"));

        Assert.Equal(esperado, elemento.Codigo);
        Assert.True(elemento.Activo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("118")]
    [InlineData("J1")]
    [InlineData("J18.")]
    [InlineData("J18.123")]
    public void Rechaza_codigos_sin_formato_cie10(string codigo) =>
        Assert.Throws<ReglaNegocioError>(() => ElementoCatalogo.Crear(TipoCatalogo.Cie10, codigo, new("Diagnóstico")));

    [Fact]
    public void Un_medicamento_exige_presentacion_y_concentracion()
    {
        Assert.Throws<ReglaNegocioError>(() => ElementoCatalogo.Crear(TipoCatalogo.Medicamento, "MED-001", new("Paracetamol")));
        Assert.Equal("500 mg", ElementoCatalogo.Crear(TipoCatalogo.Medicamento, "MED-001",
            new("Paracetamol", "Tableta", "500 mg")).Concentracion);
    }

    [Fact]
    public void Cada_catalogo_solo_admite_sus_propios_datos()
    {
        Assert.Throws<ReglaNegocioError>(() => ElementoCatalogo.Crear(TipoCatalogo.Cie10, "J18", new("Neumonía", "Tableta")));
        Assert.Throws<ReglaNegocioError>(() => ElementoCatalogo.Crear(TipoCatalogo.Medicamento, "MED-1",
            new("Paracetamol", "Tableta", "500 mg", Unidad: "mg/dL")));
        Assert.Equal("mg/dL", ElementoCatalogo.Crear(TipoCatalogo.Examen, "LAB-001", new("Glucosa", Unidad: "mg/dL")).Unidad);
    }

    [Fact]
    public void El_texto_de_busqueda_no_tiene_tildes_ni_mayusculas_y_se_actualiza_al_editar()
    {
        var elemento = ElementoCatalogo.Crear(TipoCatalogo.Cie10, "J18.9", new("Neumonía"));
        Assert.Equal("j18.9 neumonia", elemento.TextoBusqueda);

        elemento.Editar(new("Infección pulmonar"));

        Assert.Equal("j18.9 infeccion pulmonar", elemento.TextoBusqueda);
        Assert.Equal("J18.9", elemento.Codigo);
    }

    [Fact]
    public void Se_desactiva_y_reactiva()
    {
        var elemento = ElementoCatalogo.Crear(TipoCatalogo.Cie10, "J18", new("Neumonía"));
        elemento.Desactivar();
        Assert.False(elemento.Activo);
        elemento.Reactivar();
        Assert.True(elemento.Activo);
    }
}
