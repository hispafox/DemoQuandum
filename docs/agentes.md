# Los agentes del proyecto

Cinco agentes de Claude Code se reparten el desarrollo del visor de proyectos: uno coordina y los otros cuatro analizan, planifican, programan y verifican. Este documento explica qué hace cada uno, cómo trabajan juntos y cómo se usan.

Un agente es un archivo de texto con instrucciones, guardado en `.claude/agents/`. Cada vez que se le llama empieza de cero, sin recordar llamadas anteriores. Por eso lo que debe perdurar se guarda en documentos del repositorio.

## 1. Quién es quién

```mermaid
flowchart TD
    P([Pedro]) -->|encarga una tarea| O[Orquestador]
    O -->|informa y plantea decisiones| P
    O <--> A[Analista]
    O <--> L[Planificador]
    O <--> D[Programador]
    O <--> V[Verificador]
```

Los cuatro agentes especializados no hablan entre sí: todo pasa por el orquestador.

| Agente | Pregunta que responde | Qué entrega | Qué no hace |
|---|---|---|---|
| [Orquestador](../.claude/agents/orquestador.md) | ¿A quién le toca ahora? | Informe final y commits locales | Programar, verificar, decidir por Pedro |
| [Analista](../.claude/agents/analista-requisitos.md) | ¿Cómo se implementa cada requisito? | `docs/analisis.md` | Programar, cambiar el PRD, crear tareas |
| [Planificador](../.claude/agents/planificador-proyecto.md) | ¿Qué tareas hay y cómo van? | `docs/seguimiento.xlsx` | Programar, comprobar el código |
| [Programador](../.claude/agents/programador.md) | ¿Cómo se construye esta tarea? | Código y pruebas | Aprobar su trabajo, hacer commits |
| [Verificador](../.claude/agents/verificador.md) | ¿Cumple lo que se pidió? | Veredicto con evidencia | Corregir lo que encuentra |

Pedro conserva tres cosas: escribir el PRD, tomar las decisiones y comprobar la aplicación en pantalla.

## 2. Qué documento usa cada uno

Las flechas que salen de un documento indican quién lo lee; las que llegan, quién lo escribe.

```mermaid
flowchart LR
    P([Pedro]) --> PRD[/PRD.md/]
    PRD --> A[Analista]
    A --> AN[/analisis.md/]
    PRD --> L[Planificador]
    AN --> L
    L --> S[/seguimiento.xlsx/]
    PRD --> D[Programador]
    AN --> D
    D --> C[/Código y pruebas/]
    PRD --> V[Verificador]
    AN --> V
    C --> V
```

El veredicto del verificador no se guarda en un documento propio: lo recibe el orquestador, que se lo pasa al planificador para que lo anote en la hoja.

Si el PRD y el análisis se contradicen, manda el PRD.

## 3. Cómo se desarrolla una tarea

Este es el recorrido cuando la tarea cumple a la primera.

```mermaid
sequenceDiagram
    actor P as Pedro
    participant O as Orquestador
    participant A as Analista
    participant L as Planificador
    participant D as Programador
    participant V as Verificador

    P->>O: Desarrolla la siguiente tarea
    opt Falta el análisis o ha cambiado el PRD
        O->>A: Actualiza el análisis
        A-->>O: Análisis y decisiones pendientes
    end
    opt Falta el plan o han cambiado el PRD o el análisis
        O->>L: Actualiza las tareas
        L-->>O: Tareas y criterios
    end
    O->>D: Tarea, criterios y número de intento
    D-->>O: Código y pruebas
    O->>O: Commit local
    O->>V: Tarea, criterios y commit
    V-->>O: CUMPLE, con evidencia
    O->>L: Informe del verificador
    L-->>O: Seguimiento actualizado
    O->>O: Commit local
    O-->>P: Resultado y qué mirar en pantalla
```

El orquestador no le pasa al verificador las explicaciones del programador. Así juzga el resultado y no lo que el programador dice haber hecho.

## 4. El bucle de tres intentos

Un intento es una ejecución del programador seguida de una del verificador. Hay **tres por tarea**, contando el primero: un desarrollo y hasta dos correcciones.

```mermaid
flowchart TD
    I([Tarea elegida]) --> D[El programador desarrolla o corrige]
    D --> V[El verificador comprueba]
    V --> R{Veredicto}
    R -->|CUMPLE| OK[El planificador anota el resultado]
    OK --> F([Informe a Pedro])
    R -->|NO CUMPLE| Q{¿Quedan intentos?}
    Q -->|Sí| D
    Q -->|No| KO[El planificador anota los fallos]
    KO --> S([Parada: informe a Pedro])
    R -->|REQUISITO DUDOSO| A[El analista estudia la duda]
    A --> T{¿La resuelve?}
    T -->|Sí| Q
    T -->|No, decide Pedro| S2([Parada: pregunta a Pedro])
```

- **CUMPLE:** la solución compila, pasan todas las pruebas y cada criterio está comprobado o solo falta verlo en pantalla.
- **NO CUMPLE:** falla algún criterio, la compilación o una prueba, o ha dejado de funcionar una tarea anterior. El programador recibe el informe completo del verificador.
- **REQUISITO DUDOSO:** el requisito admite dos lecturas. Volver a programar no lo arregla, así que pasa al analista.

El programador también puede plantear una duda antes de escribir código. En ese caso no gasta un intento. El analista interviene por dudas una sola vez por tarea; si surge otra, el orquestador se detiene.

## 5. Cómo se mide el avance

Cada tarea se divide en criterios que se responden con sí o no. La hoja de seguimiento calcula el porcentaje: criterios cumplidos entre criterios totales.

| Valor del criterio | Qué significa | ¿Suma? |
|---|---|---|
| Sí | Comprobado por el verificador, con evidencia, o confirmado por Pedro | Sí |
| No | Sin hacer, con fallos o sin verificar | No |
| Por comprobar | El código es correcto, pero hay que verlo en pantalla | No, hasta que Pedro lo confirme |

Una tarea está **Pendiente** con un 0 %, **Completada** con un 100 % y **Parcial** en cualquier punto intermedio.

## 6. Cómo se usan

Se piden en lenguaje normal, en una sesión de Claude Code abierta en la carpeta del proyecto:

| Para | Escribe |
|---|---|
| Avanzar una tarea | «Usa el agente orquestador para desarrollar la siguiente tarea» |
| Desarrollar una concreta | «Usa el agente orquestador para desarrollar la tarea T-03» |
| Poner al día los documentos tras cambiar el PRD | «Usa el agente orquestador para actualizar el análisis y el plan» |
| Estudiar un requisito | «Usa el agente analista-requisitos para revisar el RF-03» |
| Comprobar una tarea sin desarrollar nada | «Usa el agente verificador para comprobar la tarea T-03» |

Sin más indicaciones, el orquestador desarrolla una sola tarea y se detiene. Si hay cambios sin confirmar en Git, no empieza.

Si creas o cambias un agente y Claude Code no lo reconoce, abre una sesión nueva.

## 7. Límites que conviene conocer

- **Las reglas son instrucciones, no bloqueos técnicos.** Al analista, al planificador y al verificador se les pide que no programen, pero todos tienen acceso a la terminal. Lo mismo ocurre con el máximo de tres intentos. Git permite revisar qué ha cambiado.
- **Consumo.** Una tarea que cumple a la primera usa al menos tres agentes además del orquestador: programador, verificador y planificador. Si agota los intentos, son siete o más.
- **Nada se publica solo.** El orquestador hace commits locales, pero nunca los sube a GitHub.
- **La aplicación la abre Pedro.** Los agentes compilan y ejecutan las pruebas automáticas, pero no lanzan el programa.
- **La ruta de Python es la del equipo de Pedro.** Para usar los agentes en otro equipo hay que cambiarla en el analista, el planificador y el verificador.

## 8. Por qué está repartido así

- **Quien programa no aprueba.** Un agente que revisa su propio trabajo tiende a darlo por bueno.
- **Quien verifica no corrige.** Si arreglase algo, nadie comprobaría ese arreglo.
- **El qué, el cómo y el seguimiento van en documentos distintos.** Cada uno cambia por motivos diferentes y tiene un único responsable.
- **El bucle tiene un final.** Si tres intentos no bastan, suele faltar información o una decisión, y eso le corresponde a una persona.

Para una aplicación de una sola ventana, este montaje es más de lo necesario. Aquí sirve para aprender a repartir el trabajo entre agentes; en un proyecto pequeño bastaría con menos.
