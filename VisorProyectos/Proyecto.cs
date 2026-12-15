namespace VisorProyectos;

public record Proyecto(
    string Identificador,
    string Producto,
    string Fase,
    DateTime Inicio,
    DateTime EntregaPrevista,
    decimal CosteObjetivo);
