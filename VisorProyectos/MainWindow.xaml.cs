using System.Windows;

namespace VisorProyectos;

public partial class MainWindow : Window
{
    public MainWindow() : this(App.RutaExcel)
    {
    }

    public MainWindow(string rutaExcel)
    {
        InitializeComponent();
        try
        {
            TablaProyectos.ItemsSource = LectorProyectos.Leer(rutaExcel);
        }
        catch (Exception causa)
        {
            var error = causa as LecturaProyectosException
                ?? new LecturaProyectosException("No se puede leer el archivo de datos", rutaExcel, causa);
            MensajeError.Text = error.Message;
            MensajeError.Visibility = Visibility.Visible;
            TablaProyectos.Visibility = Visibility.Collapsed;
        }
    }
}
