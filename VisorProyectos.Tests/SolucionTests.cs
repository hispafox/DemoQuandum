using System.Reflection;
using System.Runtime.Versioning;
using System.Windows;
using System.Xml.Linq;

namespace VisorProyectos.Tests;

public class SolucionTests
{
    [Fact]
    public void LaAplicacionEsWpfParaWindows()
    {
        Assert.True(typeof(App).IsSubclassOf(typeof(Application)));
        Assert.True(typeof(MainWindow).IsSubclassOf(typeof(Window)));
        Assert.NotNull(typeof(App).Assembly.EntryPoint);

        var proyecto = XDocument.Load(Path.Combine(CarpetaSolucion(), "VisorProyectos", "VisorProyectos.csproj"));
        Assert.Equal("WinExe", proyecto.Descendants("OutputType").Single().Value);
        Assert.Equal("true", proyecto.Descendants("UseWPF").Single().Value);
    }

    [Theory]
    [InlineData(typeof(App))]
    [InlineData(typeof(SolucionTests))]
    public void LosProyectosTienenDestinoNet10Windows(Type tipo)
    {
        var ensamblado = tipo.Assembly;

        Assert.Equal(".NETCoreApp,Version=v10.0",
            ensamblado.GetCustomAttribute<TargetFrameworkAttribute>()!.FrameworkName);
        Assert.StartsWith("Windows",
            ensamblado.GetCustomAttribute<TargetPlatformAttribute>()?.PlatformName);
    }

    [Fact]
    public void LaSolucionContieneSoloLosDosProyectos()
    {
        var solucion = XDocument.Load(Path.Combine(CarpetaSolucion(), "VisorProyectos.slnx"));
        var proyectos = solucion.Descendants("Project").Select(p => p.Attribute("Path")!.Value).Order(StringComparer.Ordinal);

        Assert.Equal(
            ["VisorProyectos.Tests/VisorProyectos.Tests.csproj", "VisorProyectos/VisorProyectos.csproj"],
            proyectos);
    }

    internal static string CarpetaSolucion()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(carpeta.FullName, "VisorProyectos.slnx")))
        {
            carpeta = carpeta.Parent
                ?? throw new DirectoryNotFoundException("No se encuentra VisorProyectos.slnx.");
        }

        return carpeta.FullName;
    }
}
