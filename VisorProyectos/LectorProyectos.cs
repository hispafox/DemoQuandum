using System.Globalization;
using System.IO;
using ClosedXML.Excel;

namespace VisorProyectos;

public static class LectorProyectos
{
    private const string NombreHoja = "Proyectos";
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-ES");

    public static IReadOnlyList<Proyecto> Leer(string ruta)
    {
        using var libro = Abrir(ruta);
        if (!libro.TryGetWorksheet(NombreHoja, out var hoja))
        {
            throw Error($"No se encuentra la hoja {NombreHoja}");
        }

        var identificador = Columna("Proyecto");
        var producto = Columna("Producto");
        var fase = Columna("Fase");
        var inicio = Columna("Inicio");
        var entregaPrevista = Columna("Entrega prevista");
        var costeObjetivo = Columna("Coste objetivo (€)");
        int[] columnas = [identificador, producto, fase, inicio, entregaPrevista, costeObjetivo];

        var identificadores = new HashSet<string>();
        var proyectos = hoja.RowsUsed(XLCellsUsedOptions.Contents)
            .Skip(1)
            // RowsUsed incluye las filas que solo tienen texto en una columna de más.
            .Where(fila => columnas.Any(columna => !EstaVacia(fila.Cell(columna))))
            .Select(fila => new Proyecto(
                Identificador(fila),
                Texto(Dato(fila, producto)),
                Texto(Dato(fila, fase)),
                Fecha(fila, inicio),
                Fecha(fila, entregaPrevista),
                Coste(fila)))
            .ToList();

        return proyectos.Count > 0 ? proyectos : throw Error($"La hoja {NombreHoja} no contiene proyectos");

        LecturaProyectosException Error(string fallo) => new(fallo, ruta);

        int Columna(string cabecera) =>
            hoja.Row(1).CellsUsed().FirstOrDefault(celda => Texto(celda) == cabecera)?.Address.ColumnNumber
                ?? throw Error($"Falta la columna «{cabecera}» en la hoja {NombreHoja}");

        IXLCell Dato(IXLRow fila, int columna)
        {
            var celda = fila.Cell(columna);
            return EstaVacia(celda)
                ? throw Error($"La celda {celda.Address}, de la columna «{hoja.Cell(1, columna).GetString()}», está vacía")
                : celda;
        }

        string Identificador(IXLRow fila)
        {
            var celda = Dato(fila, identificador);
            var valor = Texto(celda);
            return identificadores.Add(valor)
                ? valor
                : throw Error($"El identificador de proyecto «{valor}» de la celda {celda.Address} está repetido");
        }

        DateTime Fecha(IXLRow fila, int columna)
        {
            var celda = Dato(fila, columna);
            return celda.Value.IsDateTime && !EsFechaUHoraImposible(celda.Value) ? celda.GetDateTime() : throw NoValido(celda, "una fecha");
        }

        decimal Coste(IXLRow fila)
        {
            var celda = Dato(fila, costeObjetivo);
            if (!celda.Value.IsNumber)
            {
                throw NoValido(celda, "un número");
            }

            try
            {
                return (decimal)celda.GetDouble();
            }
            catch (OverflowException)
            {
                throw Error($"El valor «{Texto(celda)}» de la celda {celda.Address} está fuera del rango admitido para un coste");
            }
        }

        LecturaProyectosException NoValido(IXLCell celda, string esperado) =>
            Error($"El valor «{Texto(celda)}» de la celda {celda.Address} no es {esperado}");
    }

    private static bool EstaVacia(IXLCell celda) => string.IsNullOrWhiteSpace(Texto(celda));

    private static string Texto(IXLCell celda) => EsFechaUHoraImposible(celda.Value)
        ? celda.Value.GetUnifiedNumber().ToString(Cultura)
        : celda.Value.ToString(Cultura);

    // ClosedXML da por fecha u hora cualquier número con ese formato, aunque .NET no pueda representarlo, y falla al convertirlo.
    private static bool EsFechaUHoraImposible(XLCellValue valor)
    {
        try
        {
            _ = valor.ToString(Cultura);
            return false;
        }
        catch (Exception causa) when (causa is ArgumentException or OverflowException)
        {
            return true;
        }
    }

    private static XLWorkbook Abrir(string ruta)
    {
        try
        {
            // Sin FileShare.ReadWrite no se podría abrir mientras Excel lo tiene abierto para escritura.
            using var archivo = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return new XLWorkbook(archivo);
        }
        catch (Exception causa) when (causa is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new LecturaProyectosException("No se encuentra el archivo de datos", ruta, causa);
        }
        // ClosedXML no documenta qué excepciones lanza con un archivo dañado o que no es un Excel.
        catch (Exception causa)
        {
            throw new LecturaProyectosException("No se puede abrir el archivo de datos", ruta, causa);
        }
    }
}
