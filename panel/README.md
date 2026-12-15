# Panel de agentes

Muestra en directo qué hace cada agente del proyecto: quién trabaja, en qué intento va, los veredictos y cada acción. Solo observa; no controla a los agentes.

1. En la carpeta del proyecto, ejecuta `python panel/panel.py` y déjalo abierto. Se detiene con Ctrl+C.
2. Abre `panel/index.html` en el navegador.

`panel.py` lee los registros que Claude Code guarda en `~/.claude/projects` y escribe `estado.json` cada dos segundos. `estado.js` contiene los mismos datos: es la copia que lee la página, porque un navegador no deja que una página abierta desde el disco lea un JSON.

## Sesiones guardadas

Cada vez que el orquestador termina, su sesión se guarda en `panel/sesiones/` con la fecha y las tareas en el nombre, por ejemplo `20261215-161931-T-01.json`. Incluye qué tareas se hicieron, cuántos intentos necesitaron, los veredictos y todas las acciones. Elígela en la lista de la página y pulsa «Reproducir».

Solo se guarda si `panel.py` se ejecuta antes de que Claude Code borre sus registros.

## Detalles

Los datos, incluidas las sesiones, no se suben al repositorio.

Solo se guardan nombres de archivo, mensajes de commit y descripciones de las acciones, nunca contenido ni comandos.

Necesita Python 3.11 o posterior, sin más instalaciones. El formato de los registros es interno de Claude Code: si cambia en una versión futura, habrá que adaptar `panel.py`.

Pruebas: `python -m unittest discover panel`
