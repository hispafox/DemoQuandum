# Análisis: visor de proyectos de ingeniería

15/12/2026 · Analiza el PRD versión 0.3 (15/12/2026). Todavía no hay código.

## 1. Solución general

Una solución `VisorProyectos` con dos proyectos, ambos para `net10.0-windows`:

| Proyecto | Pieza | Qué hace |
|---|---|---|
| `VisorProyectos` (WPF) | `Proyecto` | Los seis datos con su tipo (texto, fecha, decimal) y los textos ya formateados de las fechas y el coste |
| | `LectorProyectos` | Recibe la ruta del Excel y devuelve la lista completa o lanza `LecturaProyectosException` |
| | `LecturaProyectosException` | Lleva el mensaje para el usuario: qué ha fallado y en qué archivo |
| | `MainWindow` | Llama al lector al abrirse y muestra la tabla o el mensaje |
| `VisorProyectos.Tests` (xUnit) | Pruebas | Del lector y del formato de `Proyecto` |

No hacen falta más capas: hay una ventana, una fuente y ninguna escritura.

**Librerías**

- **ClosedXML 0.105.1** (MIT) para leer el Excel. Es compatible con .NET 10 a través de .NET Standard 2.1 y no necesita Excel. Distingue texto, número y fecha, y da la dirección de cada celda para los mensajes. ExcelDataReader (MIT) es más ligera, pero solo lee; con ClosedXML, las pruebas también pueden generar sus Excel.
- **xUnit 2.9.3** (Apache 2.0), con los paquetes de la plantilla `xunit` del SDK de .NET 10.

**Lo que hay en la hoja `Proyectos`:** rango A1:F7, cabeceras en la fila 1 y seis proyectos. Las fechas son fechas de Excel y los costes, números sin formato de moneda (`18`, no `18,00 €`). No hay celdas vacías, fórmulas, celdas combinadas ni filas ocultas.

## 2. Requisitos

### RF-01 y RT-02. Cargar al arrancar desde el Excel junto al ejecutable

**Cómo.** La ruta se forma con la carpeta del ejecutable, no con el directorio de trabajo. Al compilar, `docs/CLING-datos-ejemplo.xlsx` se copia a la carpeta de salida si es más reciente que la copia existente. El archivo se abre solo para lectura, permitiendo que otro programa lo tenga abierto, y nunca se guarda. Las columnas se localizan por el texto de la cabecera y se leen todas las filas con datos, sin un número fijo.

**Casos límite**

| Caso | Comportamiento |
|---|---|
| El Excel está abierto en Excel | Se carga la última versión guardada |
| Filas sin ninguno de los seis datos, en medio o al final, aunque tengan texto en una columna de más | Se ignoran: no cuentan como filas con datos |
| Columnas en otro orden, o columnas de más | Se leen las seis esperadas; las demás se ignoran |
| Fase distinta de las cuatro conocidas | Se muestra tal cual: el PRD no las define como lista cerrada |
| La hoja solo tiene cabeceras | Mensaje de error, en RF-03 (D-03) |

La aplicación lee la copia que está junto al ejecutable. Una fila añadida en `docs` no aparece hasta volver a compilar.

**Pruebas automáticas.** El Excel real da seis proyectos, con todos sus datos iguales a los esperados. Con una fila más salen siete. Se ignoran las filas vacías y las que solo tienen texto en una columna de más. Se carga con el archivo abierto por otro proceso. El contenido del archivo es idéntico antes y después de leerlo.
**En pantalla.** Al abrir la aplicación aparecen los seis proyectos sin hacer nada.

### RF-02. Mostrar los proyectos en una tabla

**Cómo.** Un `DataGrid` de solo lectura, sin fila para añadir ni opción de borrar, con seis columnas definidas a mano en el orden de la sección 3 del PRD. Fechas y coste se formatean siempre con la cultura `es-ES`, sea cual sea la configuración de Windows. Las filas siguen el orden del Excel y la ordenación desde la cabecera está desactivada (D-04).

**Casos límite.** Un coste con más de dos decimales se redondea solo al mostrarlo. Si un texto no cabe o hay más filas que espacio, aparecen barras de desplazamiento.

**Pruebas automáticas.** 05/06/2026 y `18,00 €` se forman bien también con Windows en inglés.
**En pantalla.** Seis columnas visibles sin desplazarse al abrir, ninguna celda editable, sin cambios de orden al pulsar una cabecera y valores iguales, dato a dato, a los del Excel.

### RF-03. Avisar si no se pueden leer los datos

**Cómo.** El lector comprueba todo antes de devolver nada y se detiene en el primer fallo. Un solo dato no válido bloquea toda la lista (D-01). La ventana muestra el mensaje en el lugar de la tabla y sigue abierta hasta que el usuario la cierra. Cualquier error no previsto durante la carga se muestra de la misma forma, como fallo al leer el archivo.

| Fallo | El mensaje indica, además de la ruta del archivo |
|---|---|
| No existe el archivo | Que no se encuentra |
| No se puede abrir (bloqueado, dañado o no es un Excel) | Que no se puede abrir |
| Falta la hoja `Proyectos` | El nombre de la hoja |
| Falta una cabecera esperada | El nombre de la columna |
| Fecha o coste que no es fecha o número, incluidos los escritos como texto | La celda y el valor encontrado |
| Coste numérico que no cabe en un `decimal` (por ejemplo, 1E+30) | La celda y el valor encontrado |
| Celda vacía en una fila con datos | La celda y el nombre de la columna (D-02) |
| Identificador de proyecto repetido | El identificador y la celda. El PRD lo define como único |
| La hoja no tiene proyectos | "La hoja Proyectos no contiene proyectos" (D-03) |

**Pruebas automáticas.** Una por cada fila de la tabla; comprueban el tipo de error, el archivo y el detalle del mensaje.
**En pantalla.** Renombrar el Excel y abrir la aplicación: se ve el mensaje, no hay tabla y la ventana se cierra con normalidad.

### RT-01 y RT-03. WPF en .NET 10, sin Excel instalado

**Cómo.** Proyecto WPF para `net10.0-windows`. ClosedXML lee el archivo directamente, sin automatizar Excel. La aplicación se entrega dependiente de .NET: el equipo necesita el Desktop Runtime 10.

**Pruebas.** La compilación confirma la plataforma, y las pruebas del lector no usan Excel. Para cerrar RT-03 hay que abrir la aplicación en un equipo sin Excel.

### RT-04. Pruebas automáticas de la lectura

**Cómo.** Los cuatro casos exigidos (seis proyectos, archivo ausente, hoja ausente y dato no válido) están incluidos en las pruebas de RF-01 y RF-03. La carga correcta usa el Excel real. Los demás casos generan un Excel pequeño con ClosedXML en una carpeta temporal, que se borra al terminar. `docs` no se modifica.

**Límite.** Si cambian los datos de `docs/CLING-datos-ejemplo.xlsx`, hay que actualizar los valores esperados de la prueba de los seis proyectos.

## 3. Decisiones

Pedro aceptó las cuatro propuestas el 15/12/2026. No queda ninguna pendiente.

| ID | Pregunta | Decisión | Afecta a | Estado |
|---|---|---|---|---|
| D-01 | Si un proyecto tiene un dato no válido, ¿se bloquea toda la lista o se muestran los demás con un aviso? | Bloquear toda la lista e indicar la celda. Es lo más simple y nunca deja una lista incompleta | RF-03, RT-04 | Decidida |
| D-02 | ¿Puede un proyecto tener datos vacíos, por ejemplo sin fecha de entrega? | No: los seis son obligatorios y una celda vacía es un dato no válido. Hoy no hay ninguna | RF-01, RF-03, RT-04 | Decidida |
| D-03 | Si la hoja no tiene ningún proyecto, ¿se ve una tabla vacía o un mensaje? | Mensaje "La hoja Proyectos no contiene proyectos", con la ruta del archivo | RF-01, RF-03 | Decidida |
| D-04 | ¿Se puede ordenar la tabla pulsando la cabecera? | No: se mantiene el orden del Excel, porque el PRD no pide ordenar | RF-02 | Decidida |
