# Visor de proyectos de ingeniería

Aplicación de escritorio WPF en .NET 10 que muestra en una tabla, en modo de solo lectura, los proyectos de la hoja `Proyectos` de un Excel. Es el proyecto práctico de un curso sobre Claude Code y la desarrolla un equipo de agentes.

## Documentos

| Archivo | Qué contiene | Quién lo cambia |
|---|---|---|
| `docs/PRD.md` | Qué se quiere. Si algo lo contradice, manda el PRD | Solo la persona responsable |
| `docs/analisis.md` | Cómo se implementa cada requisito | `analista-requisitos` |
| `docs/seguimiento.xlsx` | Tareas, criterios y avance | `planificador-proyecto` |
| `docs/agentes.md` | Cómo trabaja el equipo de agentes | |
| `docs/requisitos.md` | Qué instalar | |

Lee el PRD y el análisis antes de cambiar código.

## Estructura

- `VisorProyectos/`: la aplicación.
- `VisorProyectos.Tests/`: pruebas unitarias con xUnit.
- `pruebas-ui/`: pruebas de interfaz con FlaUI, cuando existan. Van fuera de la solución porque abren la aplicación.
- `panel/`: página local que muestra lo que hacen los agentes. La actualizan los hooks de `.claude/settings.json` y no forma parte de la aplicación.

## Comandos

```powershell
dotnet build
dotnet test
```

- No ejecutes `dotnet run`: la aplicación la abre la persona. La única excepción es el agente `probador`, desde `pruebas-ui/`.
- No repitas pruebas en bucle: una ejecución por cambio y 3 como máximo ante un fallo intermitente.

## Reglas

- **Alcance:** nada que el PRD no pida ni que figure en «Fuera de alcance». Los huecos del PRD se preguntan, no se suponen.
- **Sencillez:** el mínimo código que cumpla el requisito, sin capas ni opciones para más adelante.
- **Pruebas:** cada cambio incluye las suyas.
- **Datos:** se edita el Excel de `docs/`, nunca la copia que hay junto al ejecutable: al recompilar se puede perder. La aplicación no escribe en el Excel.
- **Librerías:** solo las que figuran en el análisis.
- **Idioma:** español en nombres del dominio, mensajes, documentos, commits y descripciones de los comandos.
- **Formatos:** fechas `dd/MM/yyyy` e importes en euros con dos decimales, siempre con la cultura `es-ES`.
- **Git:** el repositorio es público. No incluyas datos personales ni credenciales, y no hagas push sin que se pida.

## Agentes

Para desarrollar una tarea del plan, usa el agente `orquestador`, que coordina a los demás y admite tres intentos por tarea. No empieza si hay cambios sin confirmar en Git.
