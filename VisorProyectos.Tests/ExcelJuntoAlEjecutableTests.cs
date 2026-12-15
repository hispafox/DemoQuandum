using System.Diagnostics;

namespace VisorProyectos.Tests;

public class ExcelJuntoAlEjecutableTests
{
    private const string NombreExcel = "CLING-datos-ejemplo.xlsx";

    [Fact]
    public void LaRutaDelExcelUsaLaCarpetaDelEjecutableYNoElDirectorioDeTrabajo()
    {
        var carpetaAplicacion = Path.GetDirectoryName(typeof(App).Assembly.Location)!;
        var directorioInicial = Environment.CurrentDirectory;
        try
        {
            Environment.CurrentDirectory = Path.GetPathRoot(carpetaAplicacion)!;

            Assert.Equal(Path.Combine(carpetaAplicacion, NombreExcel), App.RutaExcel);
            Assert.True(File.Exists(App.RutaExcel));
        }
        finally
        {
            Environment.CurrentDirectory = directorioInicial;
        }
    }

    // Compila una copia del proyecto para poder cambiar el Excel y sus fechas sin tocar docs.
    [Fact]
    public async Task AlCompilarSeCopiaElExcelSoloSiEsMasRecienteQueLaCopia()
    {
        var raiz = Path.Combine(AppContext.BaseDirectory, $"prueba-{Guid.NewGuid():N}");
        try
        {
            var proyecto = CopiarProyecto(raiz);
            var original = Path.Combine(raiz, "docs", NombreExcel);
            var salida = Path.Combine(raiz, "salida");
            var copia = Path.Combine(salida, NombreExcel);
            var fecha = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Directory.CreateDirectory(Path.GetDirectoryName(original)!);
            Escribir(original, "original", fecha);
            await Compilar(proyecto, salida);
            Assert.True(File.Exists(Path.Combine(salida, "VisorProyectos.exe")));
            Assert.Equal("original", File.ReadAllText(copia));

            Escribir(copia, "copia de la misma fecha", fecha);
            await Compilar(proyecto, salida);
            Assert.Equal("copia de la misma fecha", File.ReadAllText(copia));

            Escribir(copia, "copia más reciente", fecha.AddDays(1));
            await Compilar(proyecto, salida);
            Assert.Equal("copia más reciente", File.ReadAllText(copia));

            Escribir(original, "original más reciente", fecha.AddDays(2));
            await Compilar(proyecto, salida);
            Assert.Equal("original más reciente", File.ReadAllText(copia));
        }
        finally
        {
            if (Directory.Exists(raiz))
            {
                Directory.Delete(raiz, recursive: true);
            }
        }
    }

    private static string CopiarProyecto(string raiz)
    {
        var origen = Path.Combine(SolucionTests.CarpetaSolucion(), "VisorProyectos");
        var destino = Path.Combine(raiz, "VisorProyectos");
        foreach (var archivo in Directory.EnumerateFiles(origen, "*", SearchOption.AllDirectories))
        {
            var relativa = Path.GetRelativePath(origen, archivo);
            if (relativa.Split(Path.DirectorySeparatorChar)[0] is "bin" or "obj")
            {
                continue;
            }

            var nueva = Path.Combine(destino, relativa);
            Directory.CreateDirectory(Path.GetDirectoryName(nueva)!);
            File.Copy(archivo, nueva);
        }

        return Path.Combine(destino, "VisorProyectos.csproj");
    }

    private static void Escribir(string ruta, string contenido, DateTime fechaUtc)
    {
        File.WriteAllText(ruta, contenido);
        File.SetLastWriteTimeUtc(ruta, fechaUtc);
    }

    private static async Task Compilar(string proyecto, string salida)
    {
        // Sin procesos de compilación residentes: dejarían abierta la salida y bloqueada la carpeta.
        var inicio = new ProcessStartInfo("dotnet",
            ["build", proyecto, "-o", salida, "-nodeReuse:false", "-p:UseSharedCompilation=false"])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var proceso = Process.Start(inicio)!;
        var texto = proceso.StandardOutput.ReadToEndAsync();
        var errores = proceso.StandardError.ReadToEndAsync();
        await proceso.WaitForExitAsync();

        Assert.True(proceso.ExitCode == 0, await texto + await errores);
    }
}
