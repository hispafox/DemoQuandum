# Panel de agentes

Muestra qué hace cada agente del proyecto: quién trabaja, en qué intento va, los veredictos y cada acción. Solo observa; no controla a los agentes.

**Abre `panel/index.html` en el navegador.** No hay que arrancar ni instalar nada: se actualiza solo mientras trabaja el orquestador y, el resto del tiempo, muestra las sesiones guardadas.

## Sesiones guardadas

Cada ejecución del orquestador queda en `panel/sesiones/`, con la fecha y las tareas en el nombre, por ejemplo `20261215-161931-T-01.json`. Incluye qué tareas se hicieron, cuántos intentos necesitaron, los veredictos y todas las acciones. Elígela en la lista de la página y pulsa «Reproducir».

El repositorio incluye en `ejemplos.js` las seis sesiones con las que se desarrolló la aplicación, de T-01 a T-06. La más interesante es T-04: el verificador rechaza el primer intento y el programador lo corrige. En T-05 y T-06 interviene el probador.

## Cómo funciona

Los hooks de `.claude/settings.json` hacen que Claude Code ejecute `panel.ps1` cada vez que un agente empieza, actúa o termina. El script guarda la sesión y reúne todas en `estado.js`, que es lo que lee la página: un navegador no deja que una página abierta desde el disco lea un JSON.

- Solo se registra lo que hace el orquestador y los agentes que él lanza.
- Se guardan nombres de archivo, mensajes de commit y descripciones de las acciones, nunca contenido ni comandos.
- Las sesiones que grabes se quedan en tu equipo: no se suben al repositorio.
- Funciona en Windows. Claude Code solo ejecuta los hooks si has aceptado confiar en la carpeta.
- Si algo falla, los agentes siguen trabajando y el error queda en `panel/errores.log`.

Pruebas: `powershell -NoProfile -ExecutionPolicy Bypass -File panel\pruebas.ps1`
