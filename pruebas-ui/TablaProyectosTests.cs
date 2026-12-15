using System.Drawing;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;

namespace PruebasUi;

public class VisorConExcelOriginal : VisorAbierto;

/// <summary>T-05 con el Excel tal como se entrega. Ninguna prueba cambia el tamaño de la ventana.</summary>
public class TablaProyectosTests(VisorConExcelOriginal visor) : IClassFixture<VisorConExcelOriginal>
{
    private readonly string[][] _esperados = ExcelProyectos.Leer(VisorAbierto.ExcelDeReferencia);

    [Fact]
    public void T05_1_y_T05_8_Al_arrancar_se_ven_los_seis_proyectos_del_Excel_dato_a_dato()
    {
        var textos = visor.Textos();

        Assert.Equal(6, textos.Length);
        Assert.Equal(ExcelProyectos.Cabeceras, visor.Cabeceras().Select(c => c.Name));
        for (var fila = 0; fila < 6; fila++)
        {
            Assert.Equal(_esperados[fila], textos[fila]);
        }
    }

    [Fact]
    public void T05_15_Los_seis_datos_se_ven_en_una_ventana_sin_desplazarse()
    {
        Assert.Equal(1, visor.VentanasAbiertas);

        var desplazamiento = visor.Tabla.Patterns.Scroll.Pattern;
        Assert.False(desplazamiento.HorizontallyScrollable.Value, "hay que desplazarse en horizontal");
        Assert.False(desplazamiento.VerticallyScrollable.Value, "hay que desplazarse en vertical");
        Assert.False(visor.SeVeBarraHorizontal(), "se ve una barra horizontal");

        var tabla = visor.Tabla.BoundingRectangle;
        var cabeceras = visor.Cabeceras();
        Assert.Equal(6, cabeceras.Length);
        Assert.All(cabeceras, c => Assert.True(tabla.Contains(c.BoundingRectangle), $"La cabecera {c.Name} se sale de la tabla"));
        for (var f = 0; f < _esperados.Length; f++)
        {
            for (var c = 0; c < 6; c++)
            {
                var celda = visor.Celda(f, c).BoundingRectangle;
                var texto = visor.TextoDe(f, c);
                Assert.True(tabla.Contains(celda), $"La celda {f},{c} se sale de la tabla");
                Assert.True(celda.Contains(texto.BoundingRectangle), $"El texto «{texto.Name}» se corta en su celda");
            }
        }
    }

    [Fact]
    public void T05_10_Pulsar_las_cabeceras_no_cambia_el_orden()
    {
        // Si alguien está usando el ratón, no se le quita: la prueba falla con un aviso de entorno.
        Assert.True(FlaUI.Core.Tools.Retry.WhileFalse(() => Win32.TiempoSinUsarElEquipo() > TimeSpan.FromSeconds(3),
            TimeSpan.FromSeconds(30), TimeSpan.FromMilliseconds(250)).Result, "ENTORNO: alguien está usando el ratón o el teclado.");

        visor.Ventana.SetForeground();
        var cursor = Mouse.Position;
        try
        {
            for (var columna = 0; columna < 6; columna++)
            {
                var cabecera = visor.Cabeceras()[columna];
                // Dos pulsaciones: si ordenara, la segunda dejaría la columna en descendente, nunca como en el Excel.
                Pulsar(cabecera);
                Pulsar(cabecera);

                // Control: pulsar una fila por el mismo medio sí tiene efecto, así que las pulsaciones anteriores llegaron.
                var texto = visor.TextoDe(columna, 0);
                var identificador = texto.Name;
                Pulsar(texto);
                VisorAbierto.EsperarA(() => FilaSeleccionada() == identificador, $"que se seleccione la fila {identificador}");

                Assert.Equal(_esperados.Select(p => p[0]), visor.Textos().Select(p => p[0]));
            }
            visor.Capturar("T-05-10-tras-pulsar-cabeceras");
        }
        finally
        {
            Mouse.Position = cursor;
        }
    }

    private string? FilaSeleccionada() =>
        visor.Tabla.Patterns.Selection.Pattern.Selection.Value
            .Select(f => f.FindFirstDescendant(c => c.ByControlType(ControlType.Text))?.Name)
            .FirstOrDefault(n => n is not null);

    private void Pulsar(AutomationElement elemento)
    {
        var r = elemento.BoundingRectangle;
        var punto = new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
        visor.ComprobarQueEsDelVisor(punto);
        Mouse.Position = punto;
        Assert.True(Mouse.Position == punto, "ENTORNO: alguien está moviendo el ratón.");
        Mouse.Click();
    }
}
