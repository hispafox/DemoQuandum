using System.Diagnostics;
using System.Drawing;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Tools;
using FlaUI.UIA3;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace PruebasUi;

/// <summary>
/// Abre una copia temporal de la aplicación y la cierra al terminar. Las pruebas de una clase comparten la ventana.
/// </summary>
public abstract class VisorAbierto : IDisposable
{
    private static readonly TimeSpan Espera = TimeSpan.FromSeconds(20);
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "VisorProyectos-ui-" + Guid.NewGuid().ToString("N"));
    private readonly UIA3Automation _automatizacion = new();
    private Process? _proceso;

    protected VisorAbierto()
    {
        try
        {
            CopiarAplicacion();
            PrepararExcel(RutaExcel);
            _proceso = Process.Start(new ProcessStartInfo(Path.Combine(_carpeta, "VisorProyectos.exe")) { UseShellExecute = false })!;
            Ventana = Esperar(BuscarVentana, "la ventana principal");
            EsperarContenido();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public static string ExcelDeReferencia => Path.Combine(Repositorio, "docs", "CLING-datos-ejemplo.xlsx");

    public string RutaExcel => Path.Combine(_carpeta, "CLING-datos-ejemplo.xlsx");

    public Window Ventana { get; } = null!;

    public AutomationElement Tabla { get; private set; } = null!;

    public int VentanasAbiertas => VentanasDelProceso().Length;

    private static string Repositorio
    {
        get
        {
            var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
            while (!File.Exists(Path.Combine(carpeta.FullName, "VisorProyectos.slnx")))
            {
                carpeta = carpeta.Parent ?? throw new DirectoryNotFoundException("No se encuentra VisorProyectos.slnx");
            }
            return carpeta.FullName;
        }
    }

    protected Process Proceso => _proceso!;

    protected virtual void PrepararExcel(string ruta)
    {
    }

    /// <summary>Por defecto espera la tabla con filas; en los casos de error aparece el mensaje en su lugar.</summary>
    protected virtual void EsperarContenido()
    {
        Tabla = Esperar(() => Ventana.FindFirstDescendant("TablaProyectos"), "la tabla TablaProyectos");
        Esperar(() => Tabla.FindFirstDescendant(c => c.ByControlType(ControlType.DataItem)), "alguna fila en la tabla");
        Capturar("T-05-al-abrir-" + GetType().Name);
    }

    public AutomationElement[] Cabeceras() =>
        Tabla.FindAllDescendants(c => c.ByControlType(ControlType.HeaderItem))
            .Where(h => h.Name.Length > 0).ToArray();

    public AutomationElement Celda(int fila, int columna) => Tabla.Patterns.Grid.Pattern.GetItem(fila, columna);

    /// <summary>Texto que se ve en cada celda, por filas.</summary>
    public string[][] Textos()
    {
        var cuadricula = Tabla.Patterns.Grid.Pattern;
        return Enumerable.Range(0, cuadricula.RowCount.Value)
            .Select(f => Enumerable.Range(0, cuadricula.ColumnCount.Value).Select(c => TextoDe(f, c).Name).ToArray())
            .ToArray();
    }

    public AutomationElement TextoDe(int fila, int columna) =>
        Celda(fila, columna).FindFirstDescendant(c => c.ByControlType(ControlType.Text))
            ?? throw new InvalidOperationException($"La celda {fila},{columna} no tiene texto en pantalla");

    public void Capturar(string nombre)
    {
        var carpeta = Environment.GetEnvironmentVariable("CAPTURAS_UI") ?? Path.Combine(Path.GetTempPath(), "VisorProyectos-capturas");
        Directory.CreateDirectory(carpeta);
        Win32.Capturar(Ventana.Properties.NativeWindowHandle.Value, Path.Combine(carpeta, nombre + ".png"));
    }

    // El DataGrid no publica sus barras de desplazamiento como controles; se comprueban por lo que se ve.

    /// <summary>
    /// Mira el centro de la franja inferior de la tabla, donde va la barra: sin barra es fondo liso.
    /// Solo sirve si las filas no llegan hasta abajo.
    /// </summary>
    public bool SeVeBarraHorizontal()
    {
        var ventana = Ventana.Properties.NativeWindowHandle.Value;
        var t = Tabla.BoundingRectangle;
        var margen = (int)(8 * Win32.Escala(ventana));
        return Win32.ColoresEnLinea(ventana, t.Left + margen, t.Right - margen, t.Bottom - margen) > 1;
    }

    /// <summary>
    /// Con la tabla desplazada del todo a la derecha, la última columna llega al borde salvo que la barra vertical ocupe ese hueco.
    /// </summary>
    public bool HayHuecoDeBarraVertical() =>
        Tabla.BoundingRectangle.Right - Cabeceras()[5].BoundingRectangle.Right
            > 10 * Win32.Escala(Ventana.Properties.NativeWindowHandle.Value);

    /// <summary>Impide pulsar sobre una ventana ajena.</summary>
    public void ComprobarQueEsDelVisor(Point punto)
    {
        using var dueno = Process.GetProcessById(_automatizacion.FromPoint(punto).Properties.ProcessId.Value);
        Assert.True(dueno.Id == _proceso!.Id, $"ENTORNO: una ventana de {dueno.ProcessName} tapa el visor; no se pulsa.");
    }

    public static T Esperar<T>(Func<T?> buscar, string que) where T : class =>
        Retry.WhileNull(buscar, Espera, TimeSpan.FromMilliseconds(100), ignoreException: true).Result
            ?? throw new TimeoutException($"No apareció {que} en {Espera.TotalSeconds} s");

    public static void EsperarA(Func<bool> condicion, string que) =>
        Assert.True(Retry.WhileFalse(condicion, TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(50), ignoreException: true).Result,
            "No ocurrió en 5 s: " + que);

    public void Dispose()
    {
        if (_proceso is not null)
        {
            if (!_proceso.HasExited && !(_proceso.CloseMainWindow() && _proceso.WaitForExit(5000)))
            {
                _proceso.Kill();
                _proceso.WaitForExit(5000);
            }
            _proceso.Dispose();
        }
        _automatizacion.Dispose();
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, recursive: true);
        }
        GC.SuppressFinalize(this);
    }

    private Window? BuscarVentana()
    {
        if (_proceso!.HasExited)
        {
            throw new InvalidOperationException($"La aplicación se cerró al arrancar (código {_proceso.ExitCode})");
        }
        return VentanasDelProceso().FirstOrDefault()?.AsWindow();
    }

    private AutomationElement[] VentanasDelProceso() =>
        _automatizacion.GetDesktop().FindAllChildren(c => c.ByProcessId(_proceso!.Id).And(c.ByControlType(ControlType.Window)));

    private void CopiarAplicacion()
    {
        var origen = Path.Combine(Repositorio, "VisorProyectos", "bin", "Debug", "net10.0-windows");
        foreach (var archivo in Directory.EnumerateFiles(origen, "*", SearchOption.AllDirectories))
        {
            var destino = Path.Combine(_carpeta, Path.GetRelativePath(origen, archivo));
            Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
            File.Copy(archivo, destino);
        }
    }
}
