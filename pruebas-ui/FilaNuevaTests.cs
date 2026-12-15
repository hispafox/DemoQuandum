namespace PruebasUi;

public class VisorConFilaNueva : VisorAbierto
{
    public const string ProductoLargo =
        "Robot de cocina multifunción con báscula integrada, cesta de vapor de dos alturas, jarra de acero inoxidable, " +
        "pantalla táctil y conexión para actualizar las recetas";

    protected override void PrepararExcel(string ruta) =>
        ExcelProyectos.AnadirFila(ruta, "P-107", ProductoLargo, "Diseño", new DateTime(2026, 9, 3), new DateTime(2027, 11, 8), 1234.5);
}

/// <summary>T-05 con un séptimo proyecto, de nombre largo, añadido al Excel que está junto al ejecutable.</summary>
public class FilaNuevaTests(VisorConFilaNueva visor) : IClassFixture<VisorConFilaNueva>
{
    [Fact]
    public void T05_13_El_proyecto_anadido_al_Excel_aparece_al_reiniciar()
    {
        var textos = visor.Textos();

        Assert.Equal(7, textos.Length);
        string[] nuevo = ["P-107", VisorConFilaNueva.ProductoLargo, "Diseño", "03/09/2026", "08/11/2027", "1.234,50 €"];
        string[][] esperados = [.. ExcelProyectos.Leer(VisorAbierto.ExcelDeReferencia), nuevo];
        for (var fila = 0; fila < 7; fila++)
        {
            Assert.Equal(esperados[fila], textos[fila]);
        }
    }

    [Fact]
    public void T05_16_Aparecen_barras_si_un_texto_no_cabe_o_hay_mas_filas_que_espacio()
    {
        var desplazamiento = visor.Tabla.Patterns.Scroll.Pattern;
        var inicial = visor.Ventana.BoundingRectangle;

        // Texto que no cabe, con el tamaño inicial de la ventana.
        Assert.True(desplazamiento.HorizontallyScrollable.Value, "no se puede desplazar en horizontal");
        Assert.True(visor.SeVeBarraHorizontal(), "no se ve la barra horizontal");
        desplazamiento.SetScrollPercent(100, -1);
        VisorAbierto.EsperarA(() => visor.Tabla.BoundingRectangle.Contains(visor.Cabeceras()[5].BoundingRectangle),
            "que la última columna se vea al desplazarse");
        Assert.False(visor.HayHuecoDeBarraVertical(), "la barra vertical aparece aunque caben todas las filas");
        visor.Capturar("T-05-16-desplazada-a-la-derecha");

        // Más filas que espacio: ventana a un tercio de su altura.
        var transformar = visor.Ventana.Patterns.Transform.Pattern;
        transformar.Resize(inicial.Width, inicial.Height / 3);
        try
        {
            VisorAbierto.EsperarA(() => desplazamiento.VerticallyScrollable.Value, "que se pueda desplazar en vertical");
            visor.Capturar("T-05-16-pocas-filas-arriba");
            // La barra vertical estrecha la zona visible: hay que volver a llegar al borde derecho antes de medir su hueco.
            desplazamiento.SetScrollPercent(100, -1);
            VisorAbierto.EsperarA(visor.HayHuecoDeBarraVertical, "que se vea la barra vertical");
            desplazamiento.SetScrollPercent(0, 100);
            VisorAbierto.EsperarA(() => !visor.TextoDe(6, 0).IsOffscreen
                && visor.Tabla.BoundingRectangle.Contains(visor.TextoDe(6, 0).BoundingRectangle), "que la última fila se vea al desplazarse");
            visor.Capturar("T-05-16-pocas-filas-abajo");
        }
        finally
        {
            transformar.Resize(inicial.Width, inicial.Height);
            desplazamiento.SetScrollPercent(0, -1);
        }
    }
}
