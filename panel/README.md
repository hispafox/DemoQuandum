# Panel de agentes

Muestra en directo qué hace cada agente del proyecto: quién trabaja, en qué intento va, los veredictos y cada acción. Solo observa; no controla a los agentes.

1. En la carpeta del proyecto, ejecuta `python panel/panel.py` y déjalo abierto. Se detiene con Ctrl+C.
2. Abre `panel/index.html` en el navegador.

`panel.py` lee los registros que Claude Code guarda en `~/.claude/projects` y escribe `estado.json` cada dos segundos. `estado.js` contiene los mismos datos: es la copia que lee la página, porque un navegador no deja que una página abierta desde el disco lea un JSON. Esos dos archivos no se suben al repositorio.

Solo se guardan nombres de archivo, mensajes de commit y descripciones de las acciones, nunca contenido ni comandos.

Necesita Python 3.11 o posterior, sin más instalaciones. El formato de los registros es interno de Claude Code: si cambia en una versión futura, habrá que adaptar `panel.py`.

Pruebas: `python -m unittest discover panel`
