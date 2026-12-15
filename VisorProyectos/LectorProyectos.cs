using System.IO;
using ClosedXML.Excel;

namespace VisorProyectos;

public static class LectorProyectos
{
    public static IReadOnlyList<Proyecto> Leer(string ruta)
    {
        // Sin FileShare.ReadWrite no se podría abrir mientras Excel lo tiene abierto para escritura.
        using var archivo = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var libro = new XLWorkbook(archivo);
        var hoja = libro.Worksheet("Proyectos");

        var identificador = Columna("Proyecto");
        var producto = Columna("Producto");
        var fase = Columna("Fase");
        var inicio = Columna("Inicio");
        var entregaPrevista = Columna("Entrega prevista");
        var costeObjetivo = Columna("Coste objetivo (€)");

        return hoja.RowsUsed(XLCellsUsedOptions.Contents)
            .Skip(1)
            .Select(fila => new Proyecto(
                fila.Cell(identificador).GetString(),
                fila.Cell(producto).GetString(),
                fila.Cell(fase).GetString(),
                fila.Cell(inicio).GetDateTime(),
                fila.Cell(entregaPrevista).GetDateTime(),
                (decimal)fila.Cell(costeObjetivo).GetDouble()))
            .ToList();

        int Columna(string cabecera) =>
            hoja.Row(1).CellsUsed().First(celda => celda.GetString() == cabecera).Address.ColumnNumber;
    }
}
