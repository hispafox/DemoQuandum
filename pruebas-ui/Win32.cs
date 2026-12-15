using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace PruebasUi;

internal static partial class Win32
{
    // Sin esto, con la pantalla escalada las coordenadas de los controles no coinciden con las del ratón.
    [ModuleInitializer]
    internal static void UsarPixelesReales() => SetProcessDpiAwarenessContext(-4);

    /// <summary>Captura solo el contenido de la ventana, aunque otra la tape.</summary>
    public static void Capturar(nint ventana, string ruta)
    {
        using var imagen = Imagen(ventana, out _);
        imagen.Save(ruta, ImageFormat.Png);
    }

    /// <summary>Cuántos colores distintos hay en una línea horizontal de la ventana, en coordenadas de pantalla.</summary>
    public static int ColoresEnLinea(nint ventana, int izquierda, int derecha, int y)
    {
        using var imagen = Imagen(ventana, out var origen);
        return Enumerable.Range(izquierda, derecha - izquierda)
            .Select(x => imagen.GetPixel(x - origen.X, y - origen.Y).ToArgb()).Distinct().Count();
    }

    public static double Escala(nint ventana) => GetDpiForWindow(ventana) / 96.0;

    private static Bitmap Imagen(nint ventana, out Point origen)
    {
        GetWindowRect(ventana, out var r);
        origen = new Point(r.Izquierda, r.Arriba);
        var imagen = new Bitmap(r.Derecha - r.Izquierda, r.Abajo - r.Arriba);
        using (var lienzo = Graphics.FromImage(imagen))
        {
            var hdc = lienzo.GetHdc();
            PrintWindow(ventana, hdc, 2);
            lienzo.ReleaseHdc(hdc);
        }
        return imagen;
    }

    public static TimeSpan TiempoSinUsarElEquipo()
    {
        var info = new UltimaEntrada { Tamano = 8 };
        GetLastInputInfo(ref info);
        return TimeSpan.FromMilliseconds(unchecked((uint)Environment.TickCount - info.Momento));
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rectangulo { public int Izquierda, Arriba, Derecha, Abajo; }

    [StructLayout(LayoutKind.Sequential)]
    private struct UltimaEntrada { public uint Tamano, Momento; }

    [DllImport("user32.dll")] private static extern bool SetProcessDpiAwarenessContext(nint contexto);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint ventana);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint ventana, out Rectangulo r);
    [DllImport("user32.dll")] private static extern bool PrintWindow(nint ventana, nint hdc, uint opciones);
    [DllImport("user32.dll")] private static extern bool GetLastInputInfo(ref UltimaEntrada info);
}
