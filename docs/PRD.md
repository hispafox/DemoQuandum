# PRD: visor de proyectos de ingeniería

Versión 0.3 · 15/12/2026

## 1. Objetivo

Una aplicación de escritorio en .NET que muestra en una tabla los proyectos de ingeniería guardados en el Excel de datos. Solo sirve para consultarlos: no crea, modifica ni borra nada.

## 2. Contexto

La aplicación es el proyecto práctico de un curso sobre Claude Code para proyectos de ingeniería. Esta es la primera entrega y se limita a ver la lista de proyectos, que hoy solo se consulta abriendo el Excel.

La usa una sola persona, en su equipo Windows, sin conexión a ningún servicio.

## 3. Fuentes

| Documento | Qué contiene | Uso en esta versión |
|---|---|---|
| `CLING-datos-ejemplo.xlsx` | Nueve hojas. La hoja `Proyectos` tiene seis, de P-101 a P-106 | Única fuente de datos, y solo la hoja `Proyectos` |
| `CLING-diseno-base.docx` | Diseño eléctrico de una tostadora de dos ranuras | Ninguno |
| `CLING-escandallo.docx` | Precios de las piezas de esa tostadora | Ninguno |

Los dos Word describen el interior de un único producto, que por su descripción corresponde a P-101. No añaden proyectos a la lista.

### Datos de cada proyecto

| Columna del Excel | Tipo | Cómo se muestra | Ejemplo |
|---|---|---|---|
| Proyecto | Texto, identificador único | Tal cual | P-101 |
| Producto | Texto | Tal cual | Tostadora de dos ranuras |
| Fase | Texto | Tal cual | Diseño |
| Inicio | Fecha | dd/mm/aaaa | 05/06/2026 |
| Entrega prevista | Fecha | dd/mm/aaaa | 15/05/2027 |
| Coste objetivo (€) | Número | Dos decimales y símbolo € | 18,00 € |

Los seis datos son obligatorios. Una celda vacía en una fila con datos se trata como dato no válido.

Las fases que aparecen en los datos son Diseño, Prototipo, Validación y Producción.

## 4. Requisitos

### Funcionales

**RF-01. Cargar los proyectos al arrancar.** La aplicación lee la hoja `Proyectos` sin que el usuario tenga que hacer nada.
- Con el Excel actual se cargan seis proyectos.
- Si se añade una fila al Excel que está junto al ejecutable y se reinicia la aplicación, el proyecto nuevo aparece sin tocar el código.

**RF-02. Mostrar los proyectos en una tabla.** Hay una fila por proyecto y una columna por cada dato de la sección 3, en el mismo orden que el Excel.
- Los seis datos de cada proyecto se ven en una sola ventana, sin abrir otra pantalla.
- Los valores coinciden con los del Excel y siguen el formato de la sección 3.
- Los proyectos aparecen en el orden del Excel y la tabla no se puede reordenar.
- Ninguna celda se puede editar.

**RF-03. Avisar si no se pueden leer los datos.** Si falta el archivo, falta la hoja `Proyectos` o su contenido no se puede interpretar, la aplicación muestra un mensaje que dice qué ha fallado y en qué archivo.
- La aplicación no se cierra de forma inesperada.
- Si un dato no es válido, no se muestra ningún proyecto y el mensaje indica la celda.
- Si la hoja no contiene ningún proyecto, se muestra un mensaje que lo indica.

### Técnicos

- **RT-01.** Aplicación de escritorio para Windows, en .NET 10 con WPF.
- **RT-02.** El Excel `CLING-datos-ejemplo.xlsx` está en la misma carpeta que el ejecutable. Se abre en modo de solo lectura y no cambia tras usar la aplicación.
- **RT-03.** La aplicación funciona en un equipo que no tenga Excel instalado.
- **RT-04.** La lectura de datos lleva pruebas automáticas: carga correcta de los seis proyectos, archivo ausente, hoja ausente y dato no válido.

## 5. Fuera de alcance

- Pantalla de detalle de un proyecto.
- Crear, editar, borrar o exportar proyectos.
- Las otras ocho hojas del Excel: Requisitos, Ensayos, Componentes, Proveedores, Hallazgos, Cambios, No-conformidades y Entregas.
- Mostrar el contenido de los documentos Word.
- Búsqueda, filtros, gráficos e indicadores.
- Base de datos, usuarios y permisos.

## 6. Decisiones tomadas

| Decisión | Elección |
|---|---|
| Alcance de la visualización | Solo la lista de proyectos, sin pantalla de detalle |
| Tecnología de la interfaz | WPF |
| Ubicación del Excel | Junto al ejecutable, con el nombre actual y sin pantalla para elegir el archivo |
| Dato no válido o vacío | Bloquea toda la lista y se indica la celda |
| Hoja sin proyectos | Se muestra un mensaje, no una tabla vacía |
| Orden de la tabla | El del Excel, sin opción de reordenar |

## 7. Cuándo está terminada

La versión se da por buena cuando se cumplen los criterios de RF-01 a RF-03, pasan las pruebas de RT-04 y los seis proyectos en pantalla coinciden, dato a dato, con la hoja `Proyectos`.
