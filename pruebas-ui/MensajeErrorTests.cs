using ClosedXML.Excel;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;

namespace PruebasUi;

internal sealed class VisorConError(Action<string> estropear) : VisorAbierto
{
    public AutomationElement Mensaje { get; private set; } = null!;

    protected override void PrepararExcel(string ruta) => estropear(ruta);

    protected override void EsperarContenido() =>
        Mensaje = Esperar(() => Ventana.FindFirstDescendant("MensajeError"), "el mensaje MensajeError");

    public void ComprobarQueSigueAbierto()
    {
        // Que no se cierra sola solo se puede comprobar dejando pasar un tiempo.
        Assert.False(Proceso.WaitForExit(2000), "La aplicación se cerró sola");
        Assert.True(Proceso.Responding, "La aplicación no responde");
        Assert.Equal(1, VentanasAbiertas);
        Assert.Empty(Ventana.ModalWindows);
    }

    public void CerrarConLaX()
    {
        var boton = Ventana.TitleBar?.CloseButton;
        Assert.NotNull(boton);
        boton.Invoke();
        Assert.True(Proceso.WaitForExit(5000), "La aplicación sigue en marcha 5 s después de pulsar la X");
        Assert.Equal(0, Proceso.ExitCode);
    }
}

/// <summary>T-06: cada situación abre la ventana una sola vez y comprueba en ella todos los criterios.</summary>
public class MensajeErrorTests
{
    [Fact]
    public void T06_1_2_3_5_Sin_el_Excel_se_ve_que_falta_el_archivo() =>
        Comprobar("T-06-sin-excel", ruta => File.Move(ruta, ruta + ".renombrado"), "No se encuentra el archivo de datos");

    [Fact]
    public void T06_2_3_4_5_Un_error_no_previsto_se_ve_como_fallo_al_leer_el_archivo() =>
        Comprobar("T-06-error-no-previsto", Cambiar(hoja => hoja.Cell("F4").FormulaA1 = "F4+1"), "No se puede leer el archivo de datos");

    [Fact]
    public void T06_2_3_5_6_Con_un_dato_no_valido_el_mensaje_indica_la_celda() =>
        Comprobar("T-06-dato-no-valido", Cambiar(hoja => hoja.Cell("E4").Value = "pendiente"), "pendiente", "celda E4");

    [Fact]
    public void T06_2_3_5_7_Sin_proyectos_se_ve_el_mensaje_y_no_una_tabla_vacia() =>
        Comprobar("T-06-sin-proyectos", Cambiar(hoja => hoja.Rows(2, hoja.LastRowUsed()!.RowNumber()).Delete()),
            "La hoja Proyectos no contiene proyectos");

    private static Action<string> Cambiar(Action<IXLWorksheet> cambiar) => ruta =>
    {
        using var libro = new XLWorkbook(ruta);
        cambiar(libro.Worksheet("Proyectos"));
        libro.Save();
    };

    private static void Comprobar(string captura, Action<string> estropear, params string[] fallo)
    {
        using var visor = new VisorConError(estropear);
        visor.Capturar(captura);

        // Qué ha fallado, en la primera línea, y en qué archivo, en la segunda.
        var lineas = visor.Mensaje.Patterns.Value.Pattern.Value.Value
            .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lineas.Length);
        Assert.All(fallo, texto => Assert.Contains(texto, lineas[0]));
        Assert.Contains(visor.RutaExcel, lineas[1]);

        // Se lee entero sin desplazarse y ocupa el interior de la ventana, donde iría la tabla.
        Assert.False(visor.Mensaje.IsOffscreen);
        Assert.False(visor.Mensaje.Patterns.Scroll.Pattern.VerticallyScrollable.Value, "hay que desplazarse para leer el mensaje");
        var ventana = visor.Ventana.BoundingRectangle;
        var mensaje = visor.Mensaje.BoundingRectangle;
        Assert.True(ventana.Contains(mensaje), "el mensaje se sale de la ventana");
        Assert.True(mensaje.Width > ventana.Width * 0.9 && mensaje.Height > ventana.Height * 0.85,
            $"el mensaje ocupa {mensaje} de la ventana {ventana}");

        // Ni tabla, ni cabeceras, ni filas.
        Assert.Null(visor.Ventana.FindFirstDescendant("TablaProyectos"));
        Assert.Empty(visor.Ventana.FindAllDescendants(c => c.ByControlType(ControlType.DataGrid)
            .Or(c.ByControlType(ControlType.HeaderItem)).Or(c.ByControlType(ControlType.DataItem))));

        visor.ComprobarQueSigueAbierto();
        visor.CerrarConLaX();
    }
}
