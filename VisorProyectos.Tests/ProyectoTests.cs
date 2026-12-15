using System.Globalization;

namespace VisorProyectos.Tests;

public class ProyectoTests
{
    [Theory]
    [InlineData("en-US")]
    [InlineData("es-ES")]
    public void LasFechasYElCosteSeFormanIgualConCualquierCulturaDeWindows(string cultura)
    {
        var anterior = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(cultura);
            var proyecto = Crear(18m);

            Assert.Equal("05/06/2026", proyecto.InicioTexto);
            Assert.Equal("15/05/2027", proyecto.EntregaPrevistaTexto);
            Assert.Equal("18,00 €", proyecto.CosteObjetivoTexto);
        }
        finally
        {
            CultureInfo.CurrentCulture = anterior;
        }
    }

    [Theory]
    [InlineData("23.454", "23,45 €")]
    [InlineData("23.455", "23,46 €")]
    [InlineData("23.445", "23,45 €")]
    public void ElCosteSeRedondeaSoloAlMostrarlo(string coste, string esperado)
    {
        var valor = decimal.Parse(coste, CultureInfo.InvariantCulture);
        var proyecto = Crear(valor);

        Assert.Equal(esperado, proyecto.CosteObjetivoTexto);
        Assert.Equal(valor, proyecto.CosteObjetivo);
    }

    private static Proyecto Crear(decimal coste) =>
        new("P-101", "Tostadora de dos ranuras", "Diseño", new(2026, 6, 5), new(2027, 5, 15), coste);
}
