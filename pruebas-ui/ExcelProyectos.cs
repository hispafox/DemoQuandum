using System.Globalization;
using ClosedXML.Excel;

namespace PruebasUi;

/// <summary>Valores esperados: se leen del Excel y se formatean según la sección 3 del PRD.</summary>
internal static class ExcelProyectos
{
    public static readonly string[] Cabeceras =
        ["Proyecto", "Producto", "Fase", "Inicio", "Entrega prevista", "Coste objetivo (€)"];

    public static string[][] Leer(string ruta)
    {
        var es = CultureInfo.GetCultureInfo("es-ES");
        using var libro = new XLWorkbook(ruta);
        var hoja = libro.Worksheet("Proyectos");
        Assert.Equal(Cabeceras, Enumerable.Range(1, 6).Select(c => hoja.Cell(1, c).GetString()));
        return hoja.RowsUsed().Skip(1).Select(fila => new[]
        {
            fila.Cell(1).GetString(),
            fila.Cell(2).GetString(),
            fila.Cell(3).GetString(),
            fila.Cell(4).GetDateTime().ToString("dd/MM/yyyy", es),
            fila.Cell(5).GetDateTime().ToString("dd/MM/yyyy", es),
            fila.Cell(6).GetDouble().ToString("N2", es) + " €",
        }).ToArray();
    }

    public static void AnadirFila(string ruta, string id, string producto, string fase, DateTime inicio, DateTime entrega, double coste)
    {
        using var libro = new XLWorkbook(ruta);
        var hoja = libro.Worksheet("Proyectos");
        var fila = hoja.LastRowUsed()!.RowBelow();
        fila.Cell(1).Value = id;
        fila.Cell(2).Value = producto;
        fila.Cell(3).Value = fase;
        fila.Cell(4).Value = inicio;
        fila.Cell(5).Value = entrega;
        fila.Cell(6).Value = coste;
        libro.Save();
    }
}
