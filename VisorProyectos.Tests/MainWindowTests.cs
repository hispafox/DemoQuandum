using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ClosedXML.Excel;

namespace VisorProyectos.Tests;

// Crean la ventana sin mostrarla y calculan la disposición de su contenido.
public sealed class MainWindowTests : IDisposable
{
    // Algo menos que el interior de la ventana de 800 x 450, que depende del tema de Windows.
    private static readonly Size Interior = new(780, 400);

    private static readonly string[][] FilasDelExcel =
    [
        ["P-101", "Tostadora de dos ranuras", "Diseño", "05/06/2026", "15/05/2027", "18,00 €"],
        ["P-102", "Freidora de aire de 4 litros", "Prototipo", "11/05/2026", "03/06/2027", "46,00 €"],
        ["P-103", "Batidora de vaso", "Validación", "18/11/2025", "07/06/2027", "38,00 €"],
        ["P-104", "Cafetera de cápsulas", "Producción", "20/06/2026", "25/06/2027", "52,00 €"],
        ["P-105", "Placa de inducción portátil", "Diseño", "31/05/2026", "07/06/2027", "58,00 €"],
        ["P-106", "Purificador de aire", "Prototipo", "09/12/2025", "13/05/2027", "85,00 €"]
    ];

    private readonly string carpeta = Directory.CreateTempSubdirectory("VisorProyectos-").FullName;

    public void Dispose() => Directory.Delete(carpeta, recursive: true);

    [Fact]
    public void AlCrearseMuestraLosSeisProyectosDelExcelEnSuOrden() => EnHiloDeInterfaz(() =>
    {
        var tabla = Disponer(new MainWindow());

        Assert.Equal(FilasDelExcel, Textos(tabla));
    });

    [Fact]
    public void LasColumnasSonLasSeisDelExcelEnSuOrden() => EnHiloDeInterfaz(() =>
    {
        var tabla = Disponer(new MainWindow());

        Assert.Equal(
            ["Proyecto", "Producto", "Fase", "Inicio", "Entrega prevista", "Coste objetivo (€)"],
            tabla.Columns.OrderBy(columna => columna.DisplayIndex).Select(columna => columna.Header));
        Assert.False(tabla.CanUserReorderColumns);
    });

    [Fact]
    public void LaTablaNoPermiteEditarAnadirBorrarNiOrdenar() => EnHiloDeInterfaz(() =>
    {
        var tabla = Disponer(new MainWindow());

        Assert.True(tabla.IsReadOnly);
        Assert.False(tabla.CanUserAddRows);
        Assert.False(tabla.CanUserDeleteRows);
        Assert.All(tabla.Columns, columna =>
        {
            Assert.True(columna.IsReadOnly);
            Assert.False(columna.CanUserSort);
        });
    });

    [Fact]
    public void ConUnaFilaMasEnElExcelMuestraElProyectoNuevo() => EnHiloDeInterfaz(() =>
    {
        var ruta = CopiarExcelConFilasDeMas(1, "Hervidor de agua");

        var tabla = Disponer(new MainWindow(ruta));

        Assert.Equal(
            [.. FilasDelExcel, ["P-107", "Hervidor de agua", "Diseño", "01/07/2026", "02/07/2027", "23,46 €"]],
            Textos(tabla));
        Assert.Equal(23.456m, ((Proyecto)tabla.Items[6]).CosteObjetivo);
    });

    [Fact]
    public void ConElExcelActualTodoSeVeSinBarrasDeDesplazamiento() => EnHiloDeInterfaz(() =>
    {
        var desplazamiento = Desplazamiento(Disponer(new MainWindow()));

        Assert.Equal(Visibility.Collapsed, desplazamiento.ComputedHorizontalScrollBarVisibility);
        Assert.Equal(Visibility.Collapsed, desplazamiento.ComputedVerticalScrollBarVisibility);
    });

    [Fact]
    public void SiUnTextoNoCabeApareceLaBarraHorizontal() => EnHiloDeInterfaz(() =>
    {
        var ruta = CopiarExcelConFilasDeMas(1, string.Join(' ', Enumerable.Repeat("Hervidor de agua", 20)));

        var desplazamiento = Desplazamiento(Disponer(new MainWindow(ruta)));

        Assert.Equal(Visibility.Visible, desplazamiento.ComputedHorizontalScrollBarVisibility);
    });

    [Fact]
    public void SiHayMasFilasQueEspacioApareceLaBarraVertical() => EnHiloDeInterfaz(() =>
    {
        var ruta = CopiarExcelConFilasDeMas(60, "Hervidor de agua");

        var desplazamiento = Desplazamiento(Disponer(new MainWindow(ruta)));

        Assert.Equal(Visibility.Visible, desplazamiento.ComputedVerticalScrollBarVisibility);
    });

    private string CopiarExcelConFilasDeMas(int cantidad, string producto)
    {
        var ruta = Path.Combine(carpeta, "copia.xlsx");
        using var libro = new XLWorkbook(Path.Combine(SolucionTests.CarpetaSolucion(), "docs", "CLING-datos-ejemplo.xlsx"));
        var hoja = libro.Worksheet("Proyectos");
        for (var i = 0; i < cantidad; i++)
        {
            XLCellValue[] datos =
                [$"P-{107 + i}", producto, "Diseño", new DateTime(2026, 7, 1), new DateTime(2027, 7, 2), 23.456];
            for (var columna = 0; columna < datos.Length; columna++)
            {
                hoja.Cell(8 + i, columna + 1).Value = datos[columna];
            }
        }

        libro.SaveAs(ruta);
        return ruta;
    }

    private static DataGrid Disponer(MainWindow ventana)
    {
        var contenido = (FrameworkElement)ventana.Content;
        contenido.Measure(Interior);
        contenido.Arrange(new Rect(Interior));
        // El DataGrid termina de calcular los anchos en operaciones pendientes del Dispatcher.
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        contenido.UpdateLayout();
        return (DataGrid)ventana.FindName("TablaProyectos");
    }

    private static string[][] Textos(DataGrid tabla) =>
        [.. tabla.Items.Cast<object>().Select(fila =>
            tabla.Columns.Select(columna => ((TextBlock)columna.GetCellContent(fila)).Text).ToArray())];

    private static ScrollViewer Desplazamiento(DependencyObject elemento)
    {
        while (elemento is not ScrollViewer)
        {
            elemento = VisualTreeHelper.GetChild(elemento, 0);
        }

        return (ScrollViewer)elemento;
    }

    // WPF exige un hilo STA y xUnit no los usa. La cultura inglesa comprueba que la tabla no depende de la de Windows.
    private static void EnHiloDeInterfaz(Action prueba)
    {
        ExceptionDispatchInfo? error = null;
        var hilo = new Thread(() =>
        {
            CultureInfo.CurrentCulture = new CultureInfo("en-US");
            try
            {
                prueba();
            }
            catch (Exception causa)
            {
                error = ExceptionDispatchInfo.Capture(causa);
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });
        hilo.SetApartmentState(ApartmentState.STA);
        hilo.Start();
        hilo.Join();
        error?.Throw();
    }
}
