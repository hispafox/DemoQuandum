using System.Globalization;

namespace VisorProyectos;

public record Proyecto(
    string Identificador,
    string Producto,
    string Fase,
    DateTime Inicio,
    DateTime EntregaPrevista,
    decimal CosteObjetivo)
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-ES");

    public string InicioTexto => Inicio.ToString("dd/MM/yyyy", Cultura);

    public string EntregaPrevistaTexto => EntregaPrevista.ToString("dd/MM/yyyy", Cultura);

    // El formato "C2" separaría el símbolo con un espacio de no separación, distinto del que pide el PRD.
    public string CosteObjetivoTexto => CosteObjetivo.ToString("N2", Cultura) + " €";
}
