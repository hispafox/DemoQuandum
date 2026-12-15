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
        TablaProyectos.ItemsSource = LectorProyectos.Leer(rutaExcel);
    }
}
