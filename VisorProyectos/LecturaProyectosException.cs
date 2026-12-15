namespace VisorProyectos;

public class LecturaProyectosException(string fallo, string ruta, Exception? causa = null)
    : Exception($"{fallo}.{Environment.NewLine}Archivo: {ruta}", causa);
