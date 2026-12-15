using System.Diagnostics;
using ClosedXML.Excel;

namespace VisorProyectos.Tests;

public sealed class LectorProyectosTests : IDisposable
{
    private static readonly string[] Cabeceras =
        ["Proyecto", "Producto", "Fase", "Inicio", "Entrega prevista", "Coste objetivo (€)"];

    private static readonly Proyecto[] ProyectosDelExcel =
    [
        new("P-101", "Tostadora de dos ranuras", "Diseño", new(2026, 6, 5), new(2027, 5, 15), 18m),
        new("P-102", "Freidora de aire de 4 litros", "Prototipo", new(2026, 5, 11), new(2027, 6, 3), 46m),
        new("P-103", "Batidora de vaso", "Validación", new(2025, 11, 18), new(2027, 6, 7), 38m),
        new("P-104", "Cafetera de cápsulas", "Producción", new(2026, 6, 20), new(2027, 6, 25), 52m),
        new("P-105", "Placa de inducción portátil", "Diseño", new(2026, 5, 31), new(2027, 6, 7), 58m),
        new("P-106", "Purificador de aire", "Prototipo", new(2025, 12, 9), new(2027, 5, 13), 85m)
    ];

    private static readonly Proyecto Nuevo =
        new("P-107", "Hervidor de agua", "Diseño", new(2026, 7, 1), new(2027, 7, 2), 23.45m);

    private static readonly Proyecto Otro =
        new("P-108", "Exprimidor", "Prototipo", new(2026, 8, 3), new(2027, 8, 4), 12m);

    private readonly string carpeta = Directory.CreateTempSubdirectory("VisorProyectos-").FullName;

    public void Dispose() => Directory.Delete(carpeta, recursive: true);

    [Fact]
    public void ConElExcelActualDevuelveLosSeisProyectosConSusDatos()
    {
        Assert.Equal(ProyectosDelExcel, LectorProyectos.Leer(CopiarExcelActual()));
    }

    [Fact]
    public void ConUnaFilaMasDevuelveSieteProyectos()
    {
        var ruta = CopiarExcelActual();
        using (var libro = new XLWorkbook(ruta))
        {
            EscribirFila(libro.Worksheet("Proyectos"), 8, Nuevo);
            libro.Save();
        }

        Assert.Equal([.. ProyectosDelExcel, Nuevo], LectorProyectos.Leer(ruta));
    }

    // Si se pidiera permiso de escritura, Windows denegaría la apertura.
    [Fact]
    public void AbreElArchivoEnModoDeSoloLectura()
    {
        var ruta = CopiarExcelActual();
        File.SetAttributes(ruta, FileAttributes.ReadOnly);
        try
        {
            Assert.Equal(6, LectorProyectos.Leer(ruta).Count);
        }
        finally
        {
            File.SetAttributes(ruta, FileAttributes.Normal);
        }
    }

    [Fact]
    public void ElContenidoDelExcelNoCambiaAlLeerlo()
    {
        var ruta = CopiarExcelActual();
        var antes = File.ReadAllBytes(ruta);

        LectorProyectos.Leer(ruta);

        Assert.Equal(antes, File.ReadAllBytes(ruta));
    }

    [Fact]
    public async Task CargaElExcelAunqueOtroProcesoLoTengaAbierto()
    {
        var ruta = CopiarExcelActual();
        using var proceso = AbrirEnOtroProceso(ruta);
        try
        {
            Assert.Equal("abierto", await proceso.StandardOutput.ReadLineAsync());
            Assert.Throws<IOException>(() => File.OpenWrite(ruta).Dispose());

            Assert.Equal(ProyectosDelExcel, LectorProyectos.Leer(ruta));
        }
        finally
        {
            // Al cerrarle la entrada, suelta el archivo y termina; si se matara, podría seguir bloqueado al borrar la carpeta.
            proceso.StandardInput.Close();
            await proceso.WaitForExitAsync();
        }
    }

    [Fact]
    public void IgnoraLasFilasVaciasEnMedioYAlFinal()
    {
        var ruta = CrearExcel(hoja =>
        {
            EscribirCabeceras(hoja);
            EscribirFila(hoja, 2, Nuevo);
            EscribirFila(hoja, 5, Otro);

            // Filas vacías que el archivo sí guarda, por tener formato.
            hoja.Range("A4:F4").Style.Fill.BackgroundColor = XLColor.Yellow;
            hoja.Range("A6:F8").Style.Fill.BackgroundColor = XLColor.Yellow;
        });

        Assert.Equal([Nuevo, Otro], LectorProyectos.Leer(ruta));
    }

    [Fact]
    public void LocalizaLasColumnasPorSuCabeceraAunqueCambieElOrdenOHayaMas()
    {
        var ruta = CrearExcel(hoja =>
        {
            XLCellValue[] cabeceras =
                ["Notas", "Coste objetivo (€)", "Entrega prevista", "Responsable", "Inicio", "Producto", "Fase", "Proyecto"];
            XLCellValue[] datos =
                ["Una nota", Nuevo.CosteObjetivo, Nuevo.EntregaPrevista, "Ana", Nuevo.Inicio, Nuevo.Producto, Nuevo.Fase, Nuevo.Identificador];
            for (var i = 0; i < cabeceras.Length; i++)
            {
                hoja.Cell(1, i + 1).Value = cabeceras[i];
                hoja.Cell(2, i + 1).Value = datos[i];
            }
        });

        Assert.Equal([Nuevo], LectorProyectos.Leer(ruta));
    }

    [Fact]
    public void DevuelveTalCualUnaFaseDesconocida()
    {
        var conOtraFase = Nuevo with { Fase = "En pausa (2.ª revisión)" };
        var ruta = CrearExcel(hoja =>
        {
            EscribirCabeceras(hoja);
            EscribirFila(hoja, 2, conOtraFase);
        });

        Assert.Equal([conOtraFase], LectorProyectos.Leer(ruta));
    }

    private string CopiarExcelActual()
    {
        var copia = Path.Combine(carpeta, "copia.xlsx");
        File.Copy(Path.Combine(SolucionTests.CarpetaSolucion(), "docs", "CLING-datos-ejemplo.xlsx"), copia);
        return copia;
    }

    private string CrearExcel(Action<IXLWorksheet> rellenar)
    {
        var ruta = Path.Combine(carpeta, "generado.xlsx");
        using var libro = new XLWorkbook();
        rellenar(libro.AddWorksheet("Proyectos"));
        libro.SaveAs(ruta);
        return ruta;
    }

    private static void EscribirCabeceras(IXLWorksheet hoja)
    {
        for (var i = 0; i < Cabeceras.Length; i++)
        {
            hoja.Cell(1, i + 1).Value = Cabeceras[i];
        }
    }

    private static void EscribirFila(IXLWorksheet hoja, int fila, Proyecto proyecto)
    {
        hoja.Cell(fila, 1).Value = proyecto.Identificador;
        hoja.Cell(fila, 2).Value = proyecto.Producto;
        hoja.Cell(fila, 3).Value = proyecto.Fase;
        hoja.Cell(fila, 4).Value = proyecto.Inicio;
        hoja.Cell(fila, 5).Value = proyecto.EntregaPrevista;
        hoja.Cell(fila, 6).Value = proyecto.CosteObjetivo;
    }

    // Lo abre como Excel: para leer y escribir, dejando a los demás solo leer.
    private static Process AbrirEnOtroProceso(string ruta)
    {
        var inicio = new ProcessStartInfo("powershell.exe",
            ["-NoProfile", "-NonInteractive", "-Command",
             "$archivo = [IO.File]::Open($env:RUTA_EXCEL, 'Open', 'ReadWrite', 'Read'); 'abierto'; [void][Console]::In.ReadLine(); $archivo.Close()"])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        inicio.Environment["RUTA_EXCEL"] = ruta;
        return Process.Start(inicio)!;
    }
}
