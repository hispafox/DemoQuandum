using ClosedXML.Excel;

namespace VisorProyectos.Tests;

public sealed class ErroresDeLecturaTests : IDisposable
{
    private readonly string carpeta = Directory.CreateTempSubdirectory("VisorProyectos-").FullName;

    private string Ruta => Path.Combine(carpeta, "datos.xlsx");

    public void Dispose() => Directory.Delete(carpeta, recursive: true);

    [Fact]
    public void ArchivoAusente()
    {
        ComprobarError("No se encuentra el archivo de datos");
    }

    [Fact]
    public void CarpetaAusente()
    {
        var ruta = Path.Combine(carpeta, "no existe", "datos.xlsx");

        ComprobarError("No se encuentra el archivo de datos", ruta);
    }

    [Fact]
    public void ArchivoBloqueado()
    {
        CrearExcel();
        using var bloqueo = new FileStream(Ruta, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        ComprobarError("No se puede abrir el archivo de datos");
    }

    [Fact]
    public void ArchivoDanado()
    {
        CrearExcel();
        var contenido = File.ReadAllBytes(Ruta);
        File.WriteAllBytes(Ruta, contenido[..(contenido.Length / 2)]);

        ComprobarError("No se puede abrir el archivo de datos");
    }

    [Theory]
    [InlineData("")]
    [InlineData("Esto no es un Excel")]
    public void ArchivoDeTextoConExtensionDeExcel(string contenido)
    {
        File.WriteAllText(Ruta, contenido);

        ComprobarError("No se puede abrir el archivo de datos");
    }

    [Fact]
    public void DocumentoDeWordConExtensionDeExcel()
    {
        File.Copy(Path.Combine(SolucionTests.CarpetaSolucion(), "docs", "CLING-escandallo.docx"), Ruta);

        ComprobarError("No se puede abrir el archivo de datos");
    }

    [Fact]
    public void HojaAusente()
    {
        CrearExcel(hoja => hoja.Name = "Otra");

        ComprobarError("No se encuentra la hoja Proyectos");
    }

    [Theory]
    [InlineData("A1", "Proyecto")]
    [InlineData("B1", "Producto")]
    [InlineData("C1", "Fase")]
    [InlineData("D1", "Inicio")]
    [InlineData("E1", "Entrega prevista")]
    [InlineData("F1", "Coste objetivo (€)")]
    public void CabeceraAusente(string celda, string columna)
    {
        CrearExcel(hoja => hoja.Cell(celda).Value = "Otra cosa");

        ComprobarError($"Falta la columna «{columna}» en la hoja Proyectos");
    }

    // La fila 3 es la última: las anteriores son válidas y aun así no se devuelve ningún proyecto.
    [Theory]
    [InlineData("D3", "05/06/2026", "una fecha")]
    [InlineData("E3", "pendiente", "una fecha")]
    [InlineData("E3", 46178, "una fecha")]
    [InlineData("F3", "18", "un número")]
    [InlineData("F3", "18,00 €", "un número")]
    public void DatoNoValido(string celda, object valor, string esperado)
    {
        // Clear quita el formato de fecha, que convertiría el número en una fecha válida.
        CrearExcel(hoja => hoja.Cell(celda).Clear().Value = XLCellValue.FromObject(valor));

        ComprobarError($"El valor «{valor}» de la celda {celda} no es {esperado}");
    }

    [Theory]
    [InlineData(1E+30, "1E+30")]
    [InlineData(-1E+30, "-1E+30")]
    public void CosteQueNoCabeEnUnDecimal(double valor, string texto)
    {
        CrearExcel(hoja => hoja.Cell("F3").Value = valor);

        ComprobarError($"El valor «{texto}» de la celda F3 está fuera del rango admitido para un coste");
    }

    [Fact]
    public void FechaEnLaColumnaDelCoste()
    {
        CrearExcel(hoja => hoja.Cell("F3").Value = new DateTime(2026, 6, 5));

        ComprobarError("El valor «5/6/2026 0:00:00» de la celda F3 no es un número");
    }

    // Excel admite estos números en una celda con formato de fecha u hora, pero .NET no puede convertirlos.
    [Theory]
    [InlineData("D3", 20260605, "dd/mm/yyyy", "una fecha")]
    [InlineData("E3", 5062026, "dd/mm/yyyy", "una fecha")]
    [InlineData("E3", 2958466, "dd/mm/yyyy", "una fecha")]
    [InlineData("D3", -657436, "dd/mm/yyyy", "una fecha")]
    [InlineData("D3", 20260605, "[h]:mm", "una fecha")]
    [InlineData("F3", 20260605, "dd/mm/yyyy", "un número")]
    [InlineData("F3", 20260605, "[h]:mm:ss", "un número")]
    public void FechaImposible(string celda, int valor, string formato, string esperado)
    {
        CrearExcel(hoja => PonerNumero(hoja.Cell(celda), valor, formato));

        ComprobarError($"El valor «{valor}» de la celda {celda} no es {esperado}");
    }

    [Fact]
    public void UnaFechaImposibleEnUnaColumnaDeMasSeIgnora()
    {
        CrearExcel(hoja =>
        {
            // Va delante para que el lector pase por su cabecera al buscar las demás.
            hoja.Column(1).InsertColumnsBefore(1);
            foreach (var celda in new[] { "A1", "A3", "A4" })
            {
                PonerNumero(hoja.Cell(celda), 20260605, "dd/mm/yyyy");
            }
        });

        Assert.Equal(["P-201", "P-202"], LectorProyectos.Leer(Ruta).Select(proyecto => proyecto.Identificador));
    }

    [Fact]
    public void UnaFechaImposibleEnUnaColumnaDeTextoSeLeeComoSuNumero()
    {
        CrearExcel(hoja => PonerNumero(hoja.Cell("B3"), 20260605, "dd/mm/yyyy"));

        Assert.Equal("20260605", LectorProyectos.Leer(Ruta)[1].Producto);
    }

    [Theory]
    [InlineData("A3", "Proyecto")]
    [InlineData("B3", "Producto")]
    [InlineData("C3", "Fase")]
    [InlineData("D3", "Inicio")]
    [InlineData("E3", "Entrega prevista")]
    [InlineData("F3", "Coste objetivo (€)")]
    public void CeldaVaciaEnUnaFilaConDatos(string celda, string columna)
    {
        CrearExcel(hoja => hoja.Cell(celda).Clear());

        ComprobarError($"La celda {celda}, de la columna «{columna}», está vacía");
    }

    [Fact]
    public void CeldaSoloConEspaciosCuentaComoVacia()
    {
        CrearExcel(hoja => hoja.Cell("B3").Value = "  ");

        ComprobarError("La celda B3, de la columna «Producto», está vacía");
    }

    [Fact]
    public void UnaNotaEnUnaDeLasSeisColumnasEsUnaFilaConDatos()
    {
        CrearExcel(hoja => hoja.Cell("B4").Value = "Revisar en enero");

        ComprobarError("La celda A4, de la columna «Proyecto», está vacía");
    }

    [Fact]
    public void IdentificadorRepetido()
    {
        CrearExcel(hoja => hoja.Cell("A3").Value = "P-201");

        ComprobarError("El identificador de proyecto «P-201» de la celda A3 está repetido");
    }

    [Fact]
    public void HojaSoloConCabeceras()
    {
        CrearExcel(hoja => hoja.Rows(2, 3).Delete());

        ComprobarError("La hoja Proyectos no contiene proyectos");
    }

    [Fact]
    public void UnaFilaSoloConTextoEnUnaColumnaDeMasNoEsUnProyecto()
    {
        CrearExcel(hoja =>
        {
            hoja.Rows(2, 3).Delete();
            hoja.Cell("H2").Value = "Una nota";
        });

        ComprobarError("La hoja Proyectos no contiene proyectos");
    }

    [Fact]
    public void LasFilasSoloConTextoEnUnaColumnaDeMasSeIgnoran()
    {
        CrearExcel(hoja =>
        {
            hoja.Row(3).InsertRowsAbove(1);
            hoja.Cell("H3").Value = "Una nota en medio";
            hoja.Cell("H5").Value = "Una nota al final";
        });

        Assert.Equal(["P-201", "P-202"], LectorProyectos.Leer(Ruta).Select(proyecto => proyecto.Identificador));
    }

    private void ComprobarError(string fallo, string? ruta = null)
    {
        ruta ??= Ruta;

        var error = Assert.Throws<LecturaProyectosException>(() => LectorProyectos.Leer(ruta));

        Assert.Equal($"{fallo}.{Environment.NewLine}Archivo: {ruta}", error.Message);
    }

    private static void PonerNumero(IXLCell celda, int valor, string formato)
    {
        celda.Value = valor;
        celda.Style.NumberFormat.Format = formato;
    }

    // Parte de un Excel válido con dos proyectos, en las filas 2 y 3, para que cada prueba introduzca un solo fallo.
    private void CrearExcel(Action<IXLWorksheet>? cambiar = null)
    {
        XLCellValue[][] filas =
        [
            ["Proyecto", "Producto", "Fase", "Inicio", "Entrega prevista", "Coste objetivo (€)"],
            ["P-201", "Hervidor de agua", "Diseño", new DateTime(2026, 7, 1), new DateTime(2027, 7, 2), 23.45],
            ["P-202", "Exprimidor", "Prototipo", new DateTime(2026, 8, 3), new DateTime(2027, 8, 4), 12]
        ];
        using var libro = new XLWorkbook();
        var hoja = libro.AddWorksheet("Proyectos");
        for (var fila = 0; fila < filas.Length; fila++)
        {
            for (var columna = 0; columna < filas[fila].Length; columna++)
            {
                hoja.Cell(fila + 1, columna + 1).Value = filas[fila][columna];
            }
        }

        cambiar?.Invoke(hoja);
        libro.SaveAs(Ruta);
    }
}
