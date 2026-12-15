# Lo ejecutan los hooks de .claude/settings.json: recibe un evento de Claude Code y actualiza el panel.
# Cada ejecucion del orquestador se guarda en sesiones\<fecha>-<tareas>.json, y todas juntas en
# estado.js, porque un navegador no deja que una pagina abierta desde el disco lea un JSON.
# Solo guarda nombres de archivo, mensajes de commit y descripciones: nunca contenido ni comandos.
# Compatible con Windows PowerShell 5.1.
param([string]$Datos = $PSScriptRoot, [string]$Repo = (Split-Path $PSScriptRoot))
$ErrorActionPreference = 'Stop'
$utf8 = New-Object Text.UTF8Encoding $false
$sesiones = Join-Path $Datos 'sesiones'
$nombres = @{ 'analista-requisitos' = 'analista'; 'planificador-proyecto' = 'planificador' }
$equipo = 'orquestador', 'analista', 'planificador', 'programador', 'verificador', 'probador'
$ahora = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()

function Get-Corto($s) {
    $s = ("$s" -replace '\s+', ' ').Trim()
    if ($s.Length -gt 110) { $s.Substring(0, 109) + [char]0x2026 } else { $s }
}
function Read-Json($ruta) { [IO.File]::ReadAllText($ruta, $utf8) | ConvertFrom-Json }
function Write-Texto($ruta, $texto) {
    [IO.File]::WriteAllText("$ruta.tmp", $texto, $utf8)
    for ($i = 0; ; $i++) {
        try { Move-Item "$ruta.tmp" $ruta -Force; return }
        catch { if ($i -ge 20) { throw }; Start-Sleep -Milliseconds 50 }  # lo esta leyendo el navegador
    }
}
function Add-Evento($e, $agente, $tipo, $texto, $t = $ahora) {
    $e.eventos = @($e.eventos) + , @($t, $agente, $tipo, $texto)
}
function Get-Accion($nombre, $entrada) {
    $archivo = ("$($entrada.file_path)" -split '[\\/]')[-1]
    switch ($nombre) {
        { $_ -in 'Bash', 'PowerShell' } { if ($entrada.description) { Get-Corto $entrada.description } else { 'Ejecuta un comando' } }
        'Read' { "Lee $archivo" }
        'Write' { "Escribe $archivo" }
        'Edit' { "Modifica $archivo" }
        'Grep' { 'Busca en los archivos' }
        'Glob' { 'Busca archivos' }
        default { "Usa $nombre" }
    }
}
function Get-Commits($desde) {
    $p = New-Object Diagnostics.ProcessStartInfo 'git', "-C `"$Repo`" log -50 --since=$desde --format=%h|%ct|%s"
    $p.UseShellExecute = $false; $p.RedirectStandardOutput = $true; $p.RedirectStandardError = $true
    $p.CreateNoWindow = $true; $p.StandardOutputEncoding = $utf8
    $g = [Diagnostics.Process]::Start($p)
    $salida = $g.StandardOutput.ReadToEnd()
    foreach ($l in $salida -split "`n" | Where-Object { $_ }) {
        $h, $t, $s = $l.Trim() -split '\|', 3
        if ([long]$t -ge $desde) { [pscustomobject]@{ hash = $h; t = [long]$t; texto = $s } }
    }
}
function Add-Commits($e) {
    foreach ($c in @(Get-Commits $e.inicio) | Sort-Object t) {
        if ($c.hash -notin @($e.commits)) {
            $e.commits = @($e.commits) + $c.hash
            Add-Evento $e 'orquestador' 'commit' (Get-Corto $c.texto) $c.t
        }
    }
}
function Get-Tareas($e) {
    # Que tareas (T-xx) se han desarrollado, con sus intentos y el ultimo veredicto.
    $tareas = New-Object Collections.ArrayList; $actual = $null
    foreach ($p in $e.pasos) {
        if ($p.agente -eq 'programador') {
            $id = if ($p.encargo -match 'T-\d+') { $Matches[0] } else { 'Sin identificar' }
            $actual = $tareas | Where-Object { $_.id -eq $id }
            if (-not $actual) {
                $titulo = ''
                foreach ($v in $e.eventos) { if ($v[2] -eq 'commit' -and $v[3] -match "^$id intento \d+: (.+)") { $titulo = $Matches[1]; break } }
                $actual = [pscustomobject]@{ id = $id; titulo = $titulo; intentos = 0; resultado = $null }
                [void]$tareas.Add($actual)
            }
            $actual.intentos++; $actual.resultado = $null
        }
        elseif ($actual -and $p.agente -in 'verificador', 'probador') { $actual.resultado = $p.resultado }
    }
    , $tareas.ToArray()
}
function Save-Ejecucion($e, $puntero, $anterior) {
    $e.tareas = Get-Tareas $e
    $fecha = [DateTimeOffset]::FromUnixTimeSeconds($e.inicio).LocalDateTime.ToString('yyyyMMdd-HHmmss')
    $nombre = ((@($fecha) + @($e.tareas | ForEach-Object { $_.id })) -join '-') -replace ' ', '-'
    Write-Texto (Join-Path $sesiones "$nombre.json") (ConvertTo-Json $e -Depth 6)
    if ($anterior -and $anterior -ne "$nombre.json") { Remove-Item (Join-Path $sesiones $anterior) }
    Write-Texto $puntero "$nombre.json"
    $todas = Get-ChildItem $sesiones -Filter *.json | ForEach-Object { [IO.File]::ReadAllText($_.FullName, $utf8) }
    Write-Texto (Join-Path $Datos 'estado.js') "recibir({`"actualizado`":$ahora,`"ejecuciones`":[$($todas -join ',')]})"
}

function Update-Panel($d) {
    $tipo = "$($d.agent_type)"; $agente = if ($nombres[$tipo]) { $nombres[$tipo] } else { $tipo }
    $evento = $d.hook_event_name; $herramienta = $d.tool_name
    $puntero = Join-Path $sesiones "$($d.session_id).activa"
    $espera = Join-Path $sesiones "$($d.session_id).encargo"

    # El encargo no llega con el arranque del agente, sino con la llamada que lo lanza.
    if ($evento -eq 'PreToolUse' -and $herramienta -eq 'Agent') {
        if ("$($d.tool_input.subagent_type)" -in (@('orquestador') + $(if ($tipo -eq 'orquestador') { $equipo + @($nombres.Keys) }))) {
            Write-Texto $espera (ConvertTo-Json @{ de = "$($d.agent_id)"; tipo = $d.tool_input.subagent_type; encargo = Get-Corto $d.tool_input.description })
        }
        return
    }
    if (-not $agente) { return }

    $encargo = $null
    if ($evento -eq 'SubagentStart' -and (Test-Path $espera)) {
        $x = Read-Json $espera
        if ($x.tipo -eq $tipo) { $encargo = $x; Remove-Item $espera }
    }
    $archivo = $null; $e = $null
    if (Test-Path $puntero) { $archivo = [IO.File]::ReadAllText($puntero, $utf8); $e = Read-Json (Join-Path $sesiones $archivo) }

    if ($evento -eq 'SubagentStart') {
        if ($agente -eq 'orquestador') {
            $archivo = $null
            $e = [pscustomobject]@{ id = "$($d.agent_id)-$ahora"; encargo = "$($encargo.encargo)"; estado = 'en_curso'; inicio = $ahora; fin = $null
                tareas = @(); commits = @(); pasos = @(); eventos = @() }
        }
        elseif (-not $e -or -not $encargo -or $encargo.de -ne $e.pasos[0].rastro) { return }  # no lo ha lanzado el orquestador
        $intento = @($e.pasos | Where-Object { $_.agente -eq 'programador' }).Count + [int]($agente -eq 'programador')
        if (-not $intento) { $intento = $null }
        $paso = [pscustomobject]@{ agente = $agente; encargo = "$($encargo.encargo)"; intento = $intento; estado = 'en_curso'
            resultado = $null; inicio = $ahora; fin = $null; rastro = $d.agent_id }
        $e.pasos = @($e.pasos) + $paso
        Add-Evento $e $agente 'inicio' $paso.encargo
    }
    else {
        if (-not $e) { return }
        $paso = @($e.pasos | Where-Object { $_.rastro -eq $d.agent_id })[-1]
        if (-not $paso) { return }
        if ($evento -eq 'PreToolUse' -and $herramienta -eq 'SubagentHandback') {
            $informe = "$($d.tool_input.message)"
        }
        elseif ($evento -eq 'PreToolUse') { Add-Evento $e $agente 'accion' (Get-Accion $herramienta $d.tool_input) }
        elseif ($evento -eq 'SubagentStop') { $informe = "$($d.last_assistant_message)" }

        if ($agente -in 'verificador', 'probador' -and $informe -and -not $paso.resultado -and
            $informe -cmatch '(?m)^\W*(NO CUMPLE|CUMPLE|REQUISITO DUDOSO|NO SE PUDO PROBAR|NO PASA|PASA)\b') { $paso.resultado = $Matches[1] }
        if ($evento -eq 'SubagentStop' -and -not $paso.fin) {
            if (-not $paso.resultado) { $paso.resultado = if ($agente -eq 'orquestador') { 'Terminado' } else { 'Ha terminado' } }
            $paso.fin = $ahora; $paso.estado = 'hecho'
        }
    }
    Add-Commits $e
    if ($evento -eq 'SubagentStop' -and $paso.fin -eq $ahora) {
        Add-Evento $e $agente 'fin' $(if ($agente -eq 'orquestador') { 'Entrega el informe final' } else { $paso.resultado })
        if ($agente -eq 'orquestador') { $e.fin = $ahora; $e.estado = 'hecho' }
    }
    Save-Ejecucion $e $puntero $archivo
}

$cerrojo = $null
try {
    $entrada = New-Object IO.StreamReader ([Console]::OpenStandardInput()), $utf8
    $d = $entrada.ReadToEnd() | ConvertFrom-Json
    if (-not $d.agent_id -and $d.tool_name -ne 'Agent') { exit 0 }  # accion de la conversacion principal
    [void](New-Item $sesiones -ItemType Directory -Force)
    $cerrojo = New-Object Threading.Mutex $false, ('Local\panel-agentes-' + ($Datos -replace '\W', '-'))
    try { [void]$cerrojo.WaitOne(15000) } catch [Threading.AbandonedMutexException] { }
    Update-Panel $d
}
catch { try { "$(Get-Date -Format s) $_ $($_.ScriptStackTrace)" | Add-Content (Join-Path $Datos 'errores.log') } catch { } }
finally { if ($cerrojo) { try { $cerrojo.ReleaseMutex() } catch { } } }
exit 0  # un fallo del panel nunca debe frenar a un agente
