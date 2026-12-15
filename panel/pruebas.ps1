# Pruebas del panel: powershell -NoProfile -ExecutionPolicy Bypass -File panel\pruebas.ps1
$ErrorActionPreference = 'Stop'
$raiz = Join-Path ([IO.Path]::GetTempPath()) "panel-$([guid]::NewGuid())"
$repo = Join-Path $raiz 'repo'; $datos = Join-Path $raiz 'datos'
[void](New-Item $repo, $datos -ItemType Directory -Force)
$script:fallos = 0; $utf8 = New-Object Text.UTF8Encoding $false

function Send($evento, $id, $tipo, $mas = @{}) {
    $j = ConvertTo-Json (@{ session_id = 's'; hook_event_name = $evento; agent_id = $id; agent_type = $tipo } + $mas) -Depth 5
    $p = New-Object Diagnostics.ProcessStartInfo (Get-Process -Id $PID).Path, "-NoProfile -ExecutionPolicy Bypass -File `"$PSScriptRoot\panel.ps1`" -Datos `"$datos`" -Repo `"$repo`""
    $p.UseShellExecute = $false; $p.RedirectStandardInput = $true; $p.CreateNoWindow = $true
    $x = [Diagnostics.Process]::Start($p)
    $b = $utf8.GetBytes($j); $x.StandardInput.BaseStream.Write($b, 0, $b.Length); $x.StandardInput.Close()
    $x.WaitForExit()
}
function Invoke-Agente($id, $tipo, $encargo, $informe) {
    (Send PreToolUse 'o' 'orquestador' @{ tool_name = 'Agent'; tool_input = @{ subagent_type = $tipo; description = $encargo } })
    (Send SubagentStart $id $tipo)
    if ($informe) { (Send PreToolUse $id $tipo @{ tool_name = 'SubagentHandback'; tool_input = @{ message = $informe } }) }
    (Send SubagentStop $id $tipo @{ last_assistant_message = 'CUMPLE de sobra' })
}
function Get-Sesion { [IO.File]::ReadAllText((Get-ChildItem "$datos\sesiones\*.json" | Sort-Object LastWriteTime | Select-Object -Last 1).FullName, $utf8) | ConvertFrom-Json }
function Assert-Igual($que, $esperado, $real) {
    if ("$esperado" -ceq "$real") { "  bien   $que" } else { $script:fallos++; "  FALLA  $que`n         esperado: $esperado`n         real:     $real" }
}
try {
    git -C $repo init -q; git -C $repo config user.name p; git -C $repo config user.email p@example.com
    # Un agente lanzado sin orquestador no crea ninguna sesion.
    (Send SubagentStart 'suelto' 'verificador')
    Assert-Igual 'ignora agentes sueltos' 0 @(Get-ChildItem "$datos\sesiones\*.json").Count

    (Send PreToolUse $null $null @{ tool_name = 'Agent'; tool_input = @{ subagent_type = 'orquestador'; description = 'Desarrollar T-07' } })
    (Send SubagentStart 'o' 'orquestador')
    Assert-Igual 'sesion en curso' 'en_curso Desarrollar T-07' "$((Get-Sesion).estado) $((Get-Sesion).encargo)"
    Invoke-Agente 'p1' 'programador' 'T-07, intento 1' $null
    git -C $repo commit -q --allow-empty -m 'T-07 intento 1: lectura con eñes y tildes: áéí'
    Invoke-Agente 'v1' 'verificador' 'Verificar T-07' "NO CUMPLE`n`nCUMPLE en parte"
    Invoke-Agente 'p2' 'programador' 'T-07, intento 2' $null
    (Send PreToolUse 'p2' 'programador' @{ tool_name = 'Edit'; tool_input = @{ file_path = 'C:\a\Lector.cs'; new_string = 'secreto' } })
    (Send PreToolUse 'p2' 'programador' @{ tool_name = 'Bash'; tool_input = @{ command = 'echo secreto' } })
    Invoke-Agente 'v2' 'verificador' 'Verificar T-07' 'CUMPLE'
    (Send PreToolUse $null $null @{ tool_name = 'Read'; tool_input = @{ file_path = 'ajeno.txt' } })

    # Varias acciones a la vez: no se pierde ninguna.
    $antes = @((Get-Sesion).eventos).Count
    $procesos = 1..6 | ForEach-Object {
        $j = ConvertTo-Json @{ session_id = 's'; hook_event_name = 'PreToolUse'; agent_id = 'o'; agent_type = 'orquestador'; tool_name = 'Grep'; tool_input = @{} }
        $f = Join-Path $raiz "e$_.json"; [IO.File]::WriteAllText($f, $j, $utf8)
        Start-Process (Get-Process -Id $PID).Path "-NoProfile -ExecutionPolicy Bypass -File `"$PSScriptRoot\panel.ps1`" -Datos `"$datos`" -Repo `"$repo`"" -RedirectStandardInput $f -PassThru -WindowStyle Hidden
    }
    $procesos | Wait-Process
    Assert-Igual 'acciones simultaneas' ($antes + 6) @((Get-Sesion).eventos).Count

    (Send SubagentStop 'o' 'orquestador')
    $e = Get-Sesion; $t = @($e.tareas)
    Assert-Igual 'sesion terminada' 'hecho' $e.estado
    Assert-Igual 'pasos y veredictos' 'orquestador  Terminado|programador 1 Ha terminado|verificador 1 NO CUMPLE|programador 2 Ha terminado|verificador 2 CUMPLE' (($e.pasos | ForEach-Object { "$($_.agente) $($_.intento) $($_.resultado)" }) -join '|')
    Assert-Igual 'tarea' '1 T-07 lectura con eñes y tildes: áéí 2 CUMPLE' "$($t.Count) $($t[0].id) $($t[0].titulo) $($t[0].intentos) $($t[0].resultado)"
    Assert-Igual 'sin intento antes de programar' $true ($null -eq $e.pasos[0].intento)
    Assert-Igual 'un commit' 1 @($e.eventos | Where-Object { $_[2] -eq 'commit' }).Count
    Assert-Igual 'accion con archivo' 1 @($e.eventos | Where-Object { $_[3] -eq 'Modifica Lector.cs' }).Count
    Assert-Igual 'nombre con la tarea' 1 @(Get-ChildItem "$datos\sesiones\*-T-07.json").Count
    Assert-Igual 'un solo archivo' 1 @(Get-ChildItem "$datos\sesiones\*.json").Count

    Start-Sleep 1; (Send SubagentStart 'o2' 'orquestador')
    $js = [IO.File]::ReadAllText("$datos\estado.js", $utf8)
    $todo = $js.Substring(8, $js.Length - 9) | ConvertFrom-Json
    Assert-Igual 'estado.js reune las sesiones' 2 @($todo.ejecuciones).Count
    Assert-Igual 'sin comandos, contenido ni archivos ajenos' $false ($js -match 'secreto|ajeno')
    Assert-Igual 'eventos como listas de cuatro' $true ($js -notmatch '"Count"')
    Assert-Igual 'sin errores' $false (Test-Path "$datos\errores.log")
    if (Test-Path "$datos\errores.log") { Get-Content "$datos\errores.log" }
}
finally { Remove-Item $raiz -Recurse -Force }
if ($script:fallos) { "$($script:fallos) pruebas fallan"; exit 1 } else { 'Todas las pruebas pasan' }
