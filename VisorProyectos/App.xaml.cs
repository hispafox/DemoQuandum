using System.IO;
using System.Windows;

namespace VisorProyectos;

public partial class App : Application
{
    public static string RutaExcel => Path.Combine(AppContext.BaseDirectory, "CLING-datos-ejemplo.xlsx");
}
