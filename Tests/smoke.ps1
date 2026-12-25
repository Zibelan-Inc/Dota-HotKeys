# Abre el programa de verdad, recorre sus pestanas y le manda una partida falsa
# como lo haria Dota. Deja capturas en -Out y falla si el programa se cierra o
# apunta algun error en su registro.
param([string]$Exe, [string]$Out)
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing, System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class Win {
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int L, T, R, B; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint x, uint y, uint d, IntPtr e);
    [DllImport("user32.dll")] public static extern void keybd_event(byte k, byte s, uint f, IntPtr e);
}
"@

New-Item -ItemType Directory -Force $Out | Out-Null
try { Set-DisplayResolution -Width 1920 -Height 1080 -Force } catch { Write-Host "Resolucion: $_" }

$folder = Join-Path $env:APPDATA 'Dota HotKeys'
Remove-Item $folder -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory $folder | Out-Null
'{"Language":"es","GsiToken":"prueba","OverlayOnlyInDota":false}' | Set-Content (Join-Path $folder 'settings.json') -Encoding ascii

function Shot([string]$name) {
    $size = [System.Windows.Forms.SystemInformation]::VirtualScreen
    $image = New-Object System.Drawing.Bitmap $size.Width, $size.Height
    $g = [System.Drawing.Graphics]::FromImage($image)
    $g.CopyFromScreen($size.Location, [System.Drawing.Point]::Empty, $size.Size)
    $image.Save((Join-Path (Resolve-Path $Out) "$name.png"))
    $g.Dispose(); $image.Dispose()
}

# Trozo de pantalla donde sale el aviso: su esquina de abajo a la izquierda esta al 0.5 % y al 72 %.
function Overlay() {
    $size = [System.Windows.Forms.SystemInformation]::PrimaryMonitorSize
    $image = New-Object System.Drawing.Bitmap 230, 160
    $g = [System.Drawing.Graphics]::FromImage($image)
    $g.CopyFromScreen([int]($size.Width * 0.005), ([int]($size.Height * 0.72) - 160), 0, 0, $image.Size)
    $g.Dispose()
    $pixels = @()
    for ($x = 5; $x -lt 210; $x += 12) { for ($y = 4; $y -lt 156; $y += 8) { $pixels += $image.GetPixel($x, $y).ToArgb() } }
    $image.Dispose()
    return $pixels
}

function Different($a, $b) {
    $n = 0
    for ($i = 0; $i -lt $a.Count; $i++) { if ($a[$i] -ne $b[$i]) { $n++ } }
    return [int](100 * $n / $a.Count)
}

function Click([int]$x, [int]$y) {
    $r = New-Object Win+Rect
    [Win]::GetWindowRect($script:window, [ref]$r) | Out-Null
    [Win]::SetCursorPos($r.L + $x, $r.T + $y) | Out-Null
    Start-Sleep -Milliseconds 200
    [Win]::mouse_event(2, 0, 0, 0, [IntPtr]::Zero)
    [Win]::mouse_event(4, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep -Milliseconds 1200
}

function Keys([byte[]]$codes) {
    foreach ($c in $codes) { [Win]::keybd_event($c, 0, 0, [IntPtr]::Zero) }
    foreach ($c in $codes) { [Win]::keybd_event($c, 0, 2, [IntPtr]::Zero) }
    Start-Sleep -Milliseconds 800
}

function Send([int]$clock, [string]$events) {
    $gold = [int]($clock * 1.5)
    $body = '{"map":{"matchid":"8600000001","game_time":' + ($clock + 270) + ',"clock_time":' + $clock +
        ',"game_state":"DOTA_GAMERULES_STATE_GAME_IN_PROGRESS","paused":false,"customgamename":""},' +
        '"player":{"team_name":"radiant","activity":"playing","gold_from_income":' + $gold + '},' +
        '"events":[' + $events + '],"auth":{"token":"prueba"}}'
    Invoke-WebRequest 'http://localhost:47010/' -Method Post -Body $body -UseBasicParsing | Out-Null
    Start-Sleep -Milliseconds 700
}

$app = Start-Process $Exe -PassThru
for ($i = 0; $i -lt 60 -and $app.MainWindowHandle -eq 0; $i++) { Start-Sleep -Milliseconds 500; $app.Refresh() }
if ($app.HasExited -or $app.MainWindowHandle -eq 0) { Shot 'no-abre'; throw 'El programa no abre.' }
$script:window = $app.MainWindowHandle
[Win]::SetForegroundWindow($window) | Out-Null
Start-Sleep 3
Shot '1-heroes'

Click 70 160; Shot '2-heroe'
Click 451 20; Shot '3-timers'

$before = Overlay
Send 0 ''
Send 1100 ''
Send 1101 '{"game_time":1370,"event_type":"roshan_killed","killed_by_team":"dire","killer_player_id":6}'
Send 1172 ''
Shot '4-partida'
$seen = Different $before (Overlay)
Write-Host "Aviso en pantalla: cambia el $seen % de su zona."
if ($seen -lt 60) { throw 'El aviso no se ve.' }

Send 1184 ''
Shot '4b-stack'

Keys 0x12, 0x4A   # Alt+J: Tormentor muerto
Keys 0x12, 0x48   # Alt+H: el mismo Roshan otra vez, no debe contar
Shot '5-atajos'

Send 1590 ''
Shot '6-roshan-puede-estar'

Click 25 20; Start-Sleep 2; Shot '7-ajustes'
$app.Refresh()
if ($app.HasExited) { throw 'El programa se cerro solo.' }

Click 357 20; Shot '8-registro'

Click 1020 20
if (-not $app.WaitForExit(8000)) { Shot 'no-cierra'; $app.Kill(); throw 'El programa no se cierra.' }

$log = Get-Content (Join-Path $folder 'log.txt') -Encoding UTF8
$log | Write-Host
if ($log -match 'ERROR') { throw 'Hay errores en el registro.' }
$text = $log -join "`n"
if ($text -notmatch 'Roshan muerto \(lo dijo el juego\)') { throw 'No conto a Roshan.' }
if ($text -notmatch 'Tormentor muerto \(con el atajo\)') { throw 'El atajo del Tormentor no funciona.' }
if ($text -notmatch 'Runa de poder, runa de recompensa y catapulta en \d+ segundos') { throw 'No junto los avisos de los 20:00.' }
if ($text -notmatch 'Prepara el stack') { throw 'No aviso para stackear.' }
if ($text -match 'Roshan muerto \(con el atajo\)') { throw 'Conto dos veces a Roshan.' }
Write-Host 'Todo bien.'
