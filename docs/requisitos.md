# Qué instalar para lanzar las demos

Comprobado el 15/12/2026.

El repositorio contiene tres demos y cada una necesita cosas distintas:

| Demo | Qué es | Qué hay que instalar |
|---|---|---|
| Visor de proyectos | Aplicación de escritorio WPF que lee un Excel | SDK de .NET 10 |
| Agentes | Seis agentes de Claude Code que desarrollan el visor | SDK de .NET 10, Git para Windows, Claude Code y Python con `openpyxl` |
| Panel de agentes | Página web local que muestra lo que hacen los agentes | Nada para abrirla. Para que registre sesiones, lo mismo que los agentes |

## 1. Equipo

- **Windows 11** con una versión que siga teniendo soporte. El visor usa WPF y no funciona en macOS ni en Linux.
- **Conexión a internet** la primera vez que se compila, para descargar los paquetes de `nuget.org`, y siempre que se usen los agentes.
- **Permisos de administrador** para instalar el SDK de .NET.

## 2. Instalación

Los comandos se ejecutan en PowerShell.

### Para el visor

```powershell
winget install Microsoft.DotNet.SDK.10
```

El SDK ya incluye lo necesario para ejecutar aplicaciones de escritorio. Los paquetes del proyecto, como ClosedXML y xUnit, se descargan solos al compilar.

Git hace falta para clonar el repositorio. Si solo quieres el visor, también puedes descargarlo como ZIP desde GitHub.

### Además, para los agentes

```powershell
winget install Git.Git
winget install Anthropic.ClaudeCode
winget install Python.Python.3.14
```

Cierra la terminal, abre otra e instala la librería con la que los agentes leen y escriben la hoja de seguimiento:

```powershell
py -3.14 -m pip install openpyxl
```

- **Git para Windows** incluye Git Bash, que los agentes usan para ejecutar comandos.
- **Claude Code** necesita una cuenta de pago (Pro, Max, Ultra, Team o Enterprise) o una de Console, que cobra por uso. El plan gratuito no sirve. Ejecutar los agentes consume del plan o del saldo.

### Editor, opcional

Las demos se pueden lanzar desde la terminal. Para abrir el código:

- **Visual Studio 2026** (18.0 o posterior), con la carga de trabajo «Desarrollo de escritorio de .NET». Visual Studio 2022 no admite oficialmente proyectos de .NET 10.
- **Visual Studio Code**, con la extensión C# Dev Kit y, si se quiere, la de Claude Code.

## 3. Configuración para los agentes

1. **Cambia la ruta de Python.** Tres agentes llevan escrita la del equipo original, `C:/Users/hispa/AppData/Local/Python/bin/python.exe`. Este comando muestra la tuya:

   ```powershell
   py -3.14 -c "import sys; print(sys.executable)"
   ```

   Sustitúyela, con barras `/`, en estos archivos de `.claude/agents/`: `analista-requisitos.md`, `planificador-proyecto.md` y `verificador.md`.

2. **Confirma el cambio en Git** con un commit local. El orquestador no empieza si hay cambios sin confirmar.

3. **Inicia sesión y acepta la carpeta.** Ejecuta `claude` en la raíz del repositorio y acepta confiar en ella. Si no, el panel no registra nada.

## 4. Comprobar la instalación

| Comando | Qué debe salir | Para |
|---|---|---|
| `dotnet --list-sdks` | Una línea que empiece por `10.0` | Todo |
| `git --version` | Un número de versión | Agentes |
| `claude --version` | Un número de versión | Agentes |
| `py -3.14 -c "import openpyxl; print(openpyxl.__version__)"` | Un número de versión | Agentes |

## 5. Lanzar las demos

```powershell
git clone https://github.com/hispafox/DemoQuandum.git
cd DemoQuandum
```

- **Visor:** `dotnet run --project VisorProyectos`
- **Pruebas del visor:** `dotnet test`
- **Agentes:** ejecuta `claude` y escribe «Usa el agente orquestador para desarrollar la siguiente tarea». Hay más ejemplos en [agentes.md](agentes.md).
- **Panel:** abre `panel/index.html` en el navegador. Incluye las seis sesiones grabadas con las que se desarrolló el visor; pulsa «Reproducir» para verlas.

## 6. Qué no hace falta

- **Excel.** El visor lee el archivo directamente. Solo se necesita un programa de hojas de cálculo para abrir a mano los datos o el seguimiento.
- **Node.js**, si Claude Code se instala como se indica arriba.
- **Base de datos, servidor web, Docker o Azure.**

## 7. Si algo falla

| Síntoma | Causa probable | Solución |
|---|---|---|
| `NETSDK1045` al compilar | El SDK instalado es anterior a .NET 10 | Instala el SDK de .NET 10 |
| La aplicación pide instalar .NET al abrirla | Falta el entorno de escritorio de .NET 10 | `winget install Microsoft.DotNet.DesktopRuntime.10`, o instala el SDK |
| `NU1101` o `NU1301` al compilar | No se llega a `nuget.org` | Revisa la conexión, el proxy y los orígenes con `dotnet nuget list source` |
| Un agente no encuentra Python | La ruta es la del equipo original | Apartado 3, paso 1 |
| El panel no se actualiza | No se ha aceptado confiar en la carpeta, o ha fallado el script | Apartado 3, paso 3, y mira `panel/errores.log` |
