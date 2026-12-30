# Abre el programa de verdad, recorre sus pestanas y le manda una partida falsa
# como lo haria Dota. Deja capturas en -Out y falla si el programa se cierra o
# apunta algun error en su registro.
param([string]$Exe, [string]$Out, [string]$Tests)
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing, System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class Win {
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int L, T, R, B; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint x, uint y, uint d, IntPtr e);
    [DllImport("user32.dll")] public static extern void keybd_event(byte k, byte s, uint f, IntPtr e);
}
"@

New-Item -ItemType Directory -Force $Out | Out-Null
try { Set-DisplayResolution -Width 1920 -Height 1080 -Force } catch { Write-Host "Resolucion: $_" }

$folder = Join-Path $env:APPDATA 'Dota HotKeys'
$local = Join-Path $env:LOCALAPPDATA 'Dota HotKeys'
Remove-Item $folder, $local -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory $folder | Out-Null
$steam = Join-Path $env:TEMP 'steam-falso'
$dota = Join-Path $steam 'steamapps\common\dota 2 beta'
& $Tests --dota-falso $dota
# Lo que apunta Dota al entrar en una partida: el servidor.
$lobby = Join-Path $steam 'userdata\1003\570\remote\scripts\dota_local_disk_lobby_data.txt'
New-Item -ItemType Directory -Force (Split-Path $lobby) | Out-Null
Set-Content $lobby '"lobby" { "version" "1" "timestamp" "1797760000" "connect" "=[A:1:123:1]" }' -Encoding ascii
@{ Language = 'es'; GsiToken = 'prueba'; OverlayOnlyInDota = $false; Role = 'all'; MatchupService = 'http://localhost:47099/'; SteamService = 'http://localhost:47099/'; DotaFolder = $dota; WatchEnemies = $true; HeroNotes = @{ Muerta = 'Comprar dos ramas.' } } |
    ConvertTo-Json | Set-Content (Join-Path $folder 'settings.json') -Encoding ascii

# Conectado con una version anterior, que no pedia los objetos: el programa lo pone al dia.
$cfg = Join-Path $dota 'game\dota\cfg\gamestate_integration\gamestate_integration_dotahotkeys.cfg'
New-Item -ItemType Directory -Force (Split-Path $cfg) | Out-Null
Set-Content $cfg '"Dota HotKeys" { "data" { "map" "1" } }' -Encoding ascii

# Los datos de heroes y de jugadores salen de un servicio inventado: la prueba no va a OpenDota ni a Steam.
$service = Start-Process $Tests '--opendota-falso', '47099' -PassThru -WindowStyle Hidden

function Shot([string]$name) {
    $size = [System.Windows.Forms.SystemInformation]::VirtualScreen
    $image = New-Object System.Drawing.Bitmap $size.Width, $size.Height
    $g = [System.Drawing.Graphics]::FromImage($image)
    $g.CopyFromScreen($size.Location, [System.Drawing.Point]::Empty, $size.Size)
    $image.Save((Join-Path (Resolve-Path $Out) "$name.png"))
    $g.Dispose(); $image.Dispose()
}

# Colores de una rejilla de puntos dentro de un trozo de pantalla.
function Pixels([int]$left, [int]$top, [int]$width, [int]$height) {
    $image = New-Object System.Drawing.Bitmap $width, $height
    $g = [System.Drawing.Graphics]::FromImage($image)
    $g.CopyFromScreen($left, $top, 0, 0, $image.Size)
    $g.Dispose()
    $pixels = @()
    for ($x = 5; $x -lt $width - 4; $x += 12) { for ($y = 4; $y -lt $height - 3; $y += 8) { $pixels += $image.GetPixel($x, $y).ToArgb() } }
    $image.Dispose()
    return $pixels
}

# Trozo donde sale el aviso: su esquina de abajo a la izquierda esta al 0.5 % y al 72 %.
function Overlay([int]$height = 160) {
    $size = [System.Windows.Forms.SystemInformation]::PrimaryMonitorSize
    return Pixels ([int]($size.Width * 0.005)) ([int]($size.Height * 0.72) - $height) 215 $height
}

# Trozo donde salen las notas y el resumen: arriba a la derecha.
function Card() {
    $size = [System.Windows.Forms.SystemInformation]::PrimaryMonitorSize
    return Pixels ([int]($size.Width * 0.99) - 200) ([int]($size.Height * 0.1) + 8) 190 70
}

# Trozo donde sale la tarjeta de rachas: arriba a la izquierda.
function Streaks() {
    $size = [System.Windows.Forms.SystemInformation]::PrimaryMonitorSize
    return Pixels ([int]($size.Width * 0.01) + 4) ([int]($size.Height * 0.1) + 8) 300 400
}

# Lo que el programa ha preguntado de jugadores.
function Asked() { return (Invoke-WebRequest 'http://localhost:47099/pedidos' -UseBasicParsing).Content }

# Trozo de la ventana del programa.
function Inside([int]$x, [int]$y, [int]$width, [int]$height) {
    $r = New-Object Win+Rect
    [Win]::GetWindowRect($script:window, [ref]$r) | Out-Null
    return Pixels ($r.L + $x) ($r.T + $y) $width $height
}

# Cuanto azul hay en la casilla de una pestana: la elegida esta encendida.
function Lit([int]$x) {
    $blue = 0
    $pixels = Inside ($x - 30) 2 60 34
    foreach ($p in $pixels) { $blue += $p -band 255 }
    return [int]($blue / $pixels.Count)
}

function Fail([string]$shot, [string]$message) {
    Shot $shot
    Get-Content (Join-Path $folder 'log.txt') -Encoding UTF8 | Write-Host
    throw $message
}

function Different($a, $b) {
    $n = 0
    for ($i = 0; $i -lt $a.Count; $i++) { if ($a[$i] -ne $b[$i]) { $n++ } }
    return [int](100 * $n / $a.Count)
}

function Point([int]$x, [int]$y) {
    $r = New-Object Win+Rect
    [Win]::GetWindowRect($script:window, [ref]$r) | Out-Null
    [Win]::SetCursorPos($r.L + $x, $r.T + $y) | Out-Null
    Start-Sleep -Milliseconds 200
}

function Click([int]$x, [int]$y) {
    Point $x $y
    [Win]::mouse_event(2, 0, 0, 0, [IntPtr]::Zero)
    [Win]::mouse_event(4, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep -Milliseconds 1200
}

function Keys([byte[]]$codes) {
    foreach ($c in $codes) { [Win]::keybd_event($c, 0, 0, [IntPtr]::Zero) }
    foreach ($c in $codes) { [Win]::keybd_event($c, 0, 2, [IntPtr]::Zero) }
    Start-Sleep -Milliseconds 800
}

function Send([int]$clock, [string]$events, [string]$state = 'GAME_IN_PROGRESS', [string]$winner = 'none', [string]$enemies = $null,
              [int]$mine = 0, [string]$tp = $null, [int]$deaths = 3, [string]$alive = 'true') {
    $gold = [int]($clock * 1.5)
    $body = '{"map":{"matchid":"8600000001","game_time":' + ($clock + 270) + ',"clock_time":' + $clock +
        ',"game_state":"DOTA_GAMERULES_STATE_' + $state + '","paused":false,"customgamename":"","win_team":"' + $winner +
        '","radiant_score":31,"dire_score":22},' +
        '"player":{"accountid":"1003","team_name":"radiant","activity":"playing","gold_from_income":' + $gold +
        ',"gold":' + $mine + ',"kills":9,"deaths":' + $deaths + ',"assists":12,"last_hits":' + [int]($clock / 8) + ',"denies":4,"gpm":588,"xpm":655},' +
        '"hero":{"name":"npc_dota_hero_muerta","xpos":5503,"ypos":-5384,"alive":' + $alive + ',"buyback_cost":1480,"buyback_cooldown":0},' +
        $(if ($tp) { '"items":{"slot0":{"name":"item_blink"},"slot1":{"name":"item_power_treads"},"teleport0":{"name":"' + $tp + '"}},' }) +
        '"minimap":{' + $enemies + '},' +
        '"events":[' + $events + '],"auth":{"token":"prueba"}}'
    Invoke-WebRequest 'http://localhost:47010/' -Method Post -Body $body -UseBasicParsing | Out-Null
    Start-Sleep -Milliseconds 700
}

# Un enemigo a la vista en el minimapa, como lo manda Dota.
function Enemy([string]$hero, [int]$x, [int]$y) {
    return '"o' + $x + '":{"xpos":' + $x + ',"ypos":' + $y + ',"image":"minimap_enemyicon","team":3,"yaw":26,"unitname":"npc_dota_hero_' + $hero + '","visionrange":800}'
}

function Generic([string]$type, [int]$player, [int]$clock) {
    return '{"game_time":' + ($clock + 270) + ',"event_type":"generic_event","data":"{\"type\":\"' + $type + '\",\"playerid1\":' + $player + '}"}'
}

$app = Start-Process $Exe -PassThru
for ($i = 0; $i -lt 60 -and $app.MainWindowHandle -eq 0; $i++) { Start-Sleep -Milliseconds 500; $app.Refresh() }
if ($app.HasExited -or $app.MainWindowHandle -eq 0) { Shot 'no-abre'; throw 'El programa no abre.' }
$script:window = $app.MainWindowHandle
[Win]::SetForegroundWindow($window) | Out-Null
Start-Sleep 3
Shot '1-heroes'

# Las ascuas del logo: dos capturas seguidas no pueden ser iguales.
$one = Inside 118 0 94 52
Start-Sleep -Milliseconds 400
$embers = Different $one (Inside 118 0 94 52)
Write-Host "Ascuas del logo: cambia el $embers % en 0,4 segundos."
if ($embers -lt 3) { throw 'Las ascuas del logo no se mueven.' }

# Al pasar por encima de Axe sale su carta, y el video la tapa y se mueve.
Point 88 126; Start-Sleep 1; Shot '1b-carta'
for ($i = 0; $i -lt 20; $i++) {
    Start-Sleep -Milliseconds 700
    $one = Inside 20 65 136 180
    Start-Sleep -Milliseconds 400
    $moved = Different $one (Inside 20 65 136 180)
    if ($moved -ge 3) { break }
}
Shot '1c-carta-en-movimiento'
Write-Host "Foto animada: se mueve el $moved % de la carta, tras $i intentos."

Click 88 126; Start-Sleep 2; Shot '2-heroe'
$one = Inside 456 147 130 180
Start-Sleep -Milliseconds 500
$page = Different $one (Inside 456 147 130 180)
Write-Host "Pagina del heroe: se mueve el $page % de la foto."

# Con la ventana escondida no debe quedar ningun proceso de WebView2, y al volver sigue el video.
function Edges() { return @(Get-CimInstance Win32_Process -Filter "Name='msedgewebview2.exe'" | Where-Object { $_.CommandLine -match 'Dota HotKeys' }).Count }
$before = Edges
Keys 0x12, 0x24   # Alt+Inicio
for ($i = 0; $i -lt 20 -and (Edges) -gt 0; $i++) { Start-Sleep -Milliseconds 500 }
$hidden = Edges
Keys 0x12, 0x24
Start-Sleep 4
$one = Inside 456 147 130 180
Start-Sleep -Milliseconds 500
$again = Different $one (Inside 456 147 130 180)
Write-Host "Procesos de WebView2: $before con la ventana, $hidden al esconderla. Al volver se mueve el $again %."
if ($hidden -gt 0) { throw 'El video sigue en marcha con la ventana escondida.' }
if ($before -gt 0 -and $again -lt 3) { Shot 'no-vuelve'; throw 'El video no sigue al volver a la ventana.' }
[Win]::SetForegroundWindow($window) | Out-Null
# Rachas: se encienden y se guarda la clave de Steam.
$key = '0123456789abcdef0123456789ABCDEF'
Click 797 20
Click 621 105
Click 760 138
[System.Windows.Forms.SendKeys]::SendWait($key)
Click 865 138
Shot '2b-jugadores'
$settings = Get-Content (Join-Path $folder 'settings.json') -Raw
if ($settings -notmatch '"Streaks":true' -or $settings -notmatch '"SteamKey":"[^"]{40,}"') { Fail 'no-clave' 'No guardo la clave de Steam.' }

Click 451 20; Shot '3-timers'

$bare = Streaks
$before = Overlay
$empty = Card
Send 0 '' 'HERO_SELECTION'
Start-Sleep 1
Shot '3b-notas'
$notes = Different $empty (Card)
Write-Host "Notas al elegir heroe: cambia el $notes % de su zona."
if ($notes -lt 60) { throw 'Las notas no se ven al elegir heroe.' }

# Durante la seleccion solo se busca al propio jugador. Alt+P ensena su racha.
for ($i = 0; $i -lt 20 -and (Asked) -notmatch 'players/1003/heroes'; $i++) { Start-Sleep -Milliseconds 300 }
Keys 0x12, 0x50
Shot '3b2-tu-racha'
$own = Different $bare (Streaks)
Keys 0x12, 0x50
$asked = Asked
Write-Host "Tu racha con Alt+P: cambia el $own % de su zona."
if ($own -lt 20) { Fail 'no-racha' 'Alt+P no ensena tu racha.' }
if ($asked -match 'GetRealtimeStats' -or $asked -match 'players/(?!1003/)') { Fail 'antes-de-tiempo' "Busco a otros jugadores durante la seleccion: $asked" }

# Al acabar la seleccion salen solas las de los diez.
Send -60 '' 'STRATEGY_TIME'
for ($i = 0; $i -lt 40 -and (Asked) -notmatch 'players/1010/heroes'; $i++) { Start-Sleep -Milliseconds 300 }
Start-Sleep -Milliseconds 600
Shot '3b3-rachas'
$all = Different $bare (Streaks)
Write-Host "Rachas de la partida: cambia el $all % de su zona."
if ($all -lt 80) { Fail 'no-rachas' 'Las rachas no se ven al acabar la seleccion.' }
Send 0 ''
Keys 0x12, 0x4E   # Alt+N: quitar las notas
$notes = Different $empty (Card)
if ($notes -gt 10) { throw "Alt+N no quita las notas ($notes %)." }

# Fase de carriles: Pudge en medio y Lina abajo; Pudge desaparece y luego se le ve abajo.
$pudge = Enemy 'pudge' -698 -642
$lina = Enemy 'lina' 5690 -5150
# A esas horas no hay aviso de runas ni de stack: lo unico que cambia es la fila de Pudge.
foreach ($clock in 60, 66, 72, 78, 90, 105, 120, 125) { Send $clock '' -enemies "$pudge,$lina" }
$calm = Overlay 340
if ((Different $bare (Streaks)) -gt 5) { Fail 'rachas-pegadas' 'Las rachas no se quitan al empezar la partida.' }
Send 133 '' -enemies $lina
Send 141 '' -enemies $lina
for ($i = 0; $i -lt 10; $i++) {
    $missing = Different $calm (Overlay 340)
    if ($missing -ge 5) { break }
    Start-Sleep -Milliseconds 500
}
Shot '3c-falta-pudge'
Write-Host "Enemigo perdido: cambia el $missing % de la zona del aviso."
if ($missing -lt 5) { Fail 'no-falta' 'El aviso de enemigo perdido no se ve.' }
foreach ($clock in 142, 144, 145) { Send $clock '' -enemies "$lina,$(Enemy 'pudge' 5503 -5384)" }
Shot '3d-pudge-abajo'

Send 1100 '' -enemies $lina
Send 1101 '{"game_time":1370,"event_type":"roshan_killed","killed_by_team":"dire","killer_player_id":6}'
Send 1172 ''
Shot '4-partida'
$seen = Different $before (Overlay)
Write-Host "Aviso en pantalla: cambia el $seen % de su zona."
if ($seen -lt 60) { throw 'El aviso no se ve.' }

Send 1184 '' -enemies $lina
Shot '4b-stack'

Keys 0x12, 0x54   # Alt+T: rival perdido
Send 1201 ''
Shot '4c-rival-perdido'
Keys 0x12, 0x54

Keys 0x12, 0x4A   # Alt+J: Tormentor muerto
Keys 0x12, 0x48   # Alt+H: el mismo Roshan otra vez, no debe contar
Shot '5-atajos'

Send 1590 ''
Shot '6-roshan-puede-estar'

Send 1600 ((Generic 'CHAT_MESSAGE_GLYPH_USED' 3 1598) + ',' + (Generic 'CHAT_MESSAGE_GLYPH_USED' 2 1599) + ',' + (Generic 'CHAT_MESSAGE_BUYBACK' 7 1599))
Shot '6b-glifo-y-buyback'

# Con el rol en automatico ya no se dice lo que no toca: Muerta es carry o mid, y la runa de
# recompensa de los 28:00 no es cosa suya.
Click 451 20
Click 343 111
Shot '6b2-rol-automatico'
Send 1655 ''

# Una compra lo deja sin oro para el buyback y se queda sin TP; luego muere con oro encima.
Send 1820 '' -mine 2600 -tp 'item_tpscroll'
Send 1822 '' -mine 700 -tp 'empty'
Shot '6b3-sin-buyback'
foreach ($clock in 1835, 1850, 1865, 1880, 1890) { Send $clock '' -mine 700 -tp 'empty' }
Shot '6b4-sin-tp'
# Le llega para el siguiente objeto sin quedarse sin buyback.
Send 1900 '' -mine 7000 -tp 'item_tpscroll'
Send 1901 '' -mine 4500 -tp 'item_tpscroll' -deaths 4 -alive 'false'

Send 2400 '' 'POST_GAME' 'radiant' -deaths 4
Start-Sleep 1
Shot '6c-resumen'
$summary = Different $empty (Card)
Write-Host "Resumen al acabar: cambia el $summary % de su zona."
if ($summary -lt 60) { throw 'El resumen no se ve.' }

Click 542 20; Shot '6d-partidas'
$still = Inside 40 439 960 60
Click 200 220   # la partida: debajo salen sus muertes
Shot '6d2-muertes'
$deaths = Different $still (Inside 40 439 960 60)
Write-Host "Muertes de la partida: cambia el $deaths % de su zona."
if ($deaths -lt 1) { throw 'Las muertes no se ven.' }
Click 797 20; Shot '6d3-jugadores'
$team = @(Inside 90 275 380 270 | Sort-Object -Unique).Count
Write-Host "Pestana JUGADORES: $team colores en tu equipo."
if ($team -lt 15) { throw 'La pestana JUGADORES no ensena a tu equipo.' }
Click 630 20; Start-Sleep 1
$still = Inside 460 370 430 160
Keys 0x51; Keys 0x57; Keys 0x57; Keys 0x52   # Q W W R: invoca Tornado
Shot '6e-entrenador'
$orbs = Different $still (Inside 460 370 430 160)
Write-Host "Entrenador: cambia el $orbs % al invocar."
if ($orbs -lt 2) { throw 'El entrenador no atiende a las teclas.' }

Click 127 93   # Arc Warden: Flux, Spark Wraith y ataque
$still = Inside 490 250 370 80
Keys 0x51; Keys 0x45
Shot '6f-entrenador-arc'
$steps = Different $still (Inside 490 250 370 80)
Write-Host "Entrenador de Arc Warden: cambia el $steps % con dos pasos."
if ($steps -lt 30) { throw 'El combo de Arc Warden no avanza.' }
Keys 0x41
Shot '6g-entrenador-acabado'

# Con la ventana escondida, al empezar la seleccion se pone sola en DRAFT.
Keys 0x12, 0x24
Send 0 '' 'HERO_SELECTION'
Keys 0x12, 0x24
Start-Sleep 1
[Win]::SetForegroundWindow($window) | Out-Null
Shot '6h-draft'
$light = "TRAINER $(Lit 616), DRAFT $(Lit 706)"
Write-Host "Luz de las pestanas: $light."
if ((Lit 706) -le (Lit 616)) { Fail 'no-draft' 'No se puso en DRAFT al empezar la seleccion.' }
Click 962 575   # Descargar
$saved = Join-Path $local 'matchups.json'
for ($i = 0; $i -lt 60 -and -not (Test-Path $saved); $i++) { Start-Sleep 1 }
if (-not (Test-Path $saved)) { Fail 'no-descarga' 'No descargo los datos de heroes.' }
Write-Host "Datos de heroes: descargados en $i segundos."
Point 700 590
$still = Inside 648 100 366 440
Click 78 132   # Axe, del rival
[System.Windows.Forms.SendKeys]::SendWait('lina{ENTER}')
Point 700 590
Start-Sleep -Milliseconds 500
Shot '6i-draft-dos-rivales'
$draft = Different $still (Inside 648 100 366 440)
Write-Host "Draft: cambia el $draft % de la lista al marcar dos rivales."
if ($draft -lt 5) { throw 'La lista no cambia al marcar rivales.' }

# OBJETOS: Axe, y luego Sniper de rival con el boton derecho.
Click 885 20; Start-Sleep 1
Click 78 132; Start-Sleep 2
Point 640 590
Shot '6j-objetos'
$items = @(Inside 648 125 366 300 | Sort-Object -Unique).Count
Write-Host "Pestana OBJETOS: $items colores en el plan."
if ((Asked) -split "`n" | Where-Object { $_ -match 'purchase_log|benchmarks' -and $_ -match '1003|account' }) { Fail 'cuenta' 'Al buscar compras se mando la cuenta.' }
# Mirando solo algunos puntos salen unos 150 colores con los iconos y 59 con las iniciales.
if ($items -lt 100) { Fail 'no-objetos' 'La pestana OBJETOS no ensena el plan.' }

Click 25 20; Start-Sleep 2; Shot '7-ajustes'
$app.Refresh()
if ($app.HasExited) { throw 'El programa se cerro solo.' }

# Idioma: a ingles y de vuelta. Los botones estan en la ventana de ajustes.
function Language { if ((Get-Content (Join-Path $folder 'settings.json') -Raw) -match '"Language":"([a-z]*)"') { $Matches[1] } }
$main = $script:window
$script:window = [Win]::GetForegroundWindow()
if ($script:window -eq $main) { Fail 'no-ajustes' 'No se abrieron los ajustes.' }
Click 342 493
for ($i = 0; $i -lt 20 -and -not (Select-String (Join-Path $folder 'log.txt') -Pattern 'Voice: ' -Quiet); $i++) { Start-Sleep -Milliseconds 500 }
Start-Sleep 1; Shot '7b-ajustes-ingles'
if ((Language) -ne 'en') { Fail 'no-ingles' 'No cambio a ingles.' }
if (-not (Select-String (Join-Path $folder 'log.txt') -Pattern 'Voice: ' -Quiet)) { Fail 'no-voz' 'No cambio la voz a ingles.' }
Click 256 493; Shot '7c-ajustes'
if ((Language) -ne 'es') { Fail 'no-espanol' 'No volvio a espanol.' }
$script:window = $main

# Las voces nuevas de Windows, que .NET no ve: el mismo camino que usaria una voz en espanol.
$voiceType = [Reflection.Assembly]::LoadFrom((Resolve-Path $Exe)).GetType('Dota_HotKeys.Class.Voice')
$voice = [Activator]::CreateInstance($voiceType, $true)
$modern = $voiceType.GetMethod('SelectModern').Invoke($voice, @('en'))
Write-Host "Voz nueva en ingles: $modern $($voiceType.GetProperty('Name').GetValue($voice))"
Write-Host "Voz nueva en espanol: $($voiceType.GetMethod('SelectModern').Invoke($voice, @('es')))"
$voice.Dispose()

Click 357 20; Shot '8-registro'

Click 1020 20
if (-not $app.WaitForExit(8000)) { Shot 'no-cierra'; $app.Kill(); throw 'El programa no se cierra.' }

Stop-Process $service
$log = Get-Content (Join-Path $folder 'log.txt') -Encoding UTF8
$log | Write-Host
if ($log -match 'ERROR') { throw 'Hay errores en el registro.' }
$text = $log -join "`n"
if ($text -notmatch 'Roshan muerto \(lo dijo el juego\)') { throw 'No conto a Roshan.' }
if ($text -notmatch 'Tormentor muerto \(con el atajo\)') { throw 'El atajo del Tormentor no funciona.' }
if ($text -notmatch 'Runa de poder, runa de recompensa y catapulta en \d+ segundos') { throw 'No junto los avisos de los 20:00.' }
if ($text -notmatch 'Datos de h.roes: \d+ partidas de OpenDota') { throw 'No apunto la descarga.' }
if ($text -notmatch 'Tu rival lleva 15 segundos perdido') { throw 'No aviso del rival perdido.' }
if (([regex]::Matches($text, 'Falta Pudge en medio')).Count -ne 1) { throw 'No aviso una vez de que falta Pudge.' }
if ($text -notmatch 'Pudge sali. de medio y est. abajo') { throw 'No aviso de que Pudge salio de su carril.' }
if ($text -notmatch 'Ning.n enemigo a la vista') { throw 'No aviso de que no se ve a nadie.' }
if ($text -notmatch 'Prepara el stack') { throw 'No aviso para stackear.' }
if ($text -match 'Roshan muerto \(con el atajo\)') { throw 'Conto dos veces a Roshan.' }
if (([regex]::Matches($text, 'El enemigo us. el glifo')).Count -ne 1) { throw 'No conto bien el glifo enemigo.' }
if ($text -notmatch 'Buyback de un enemigo') { throw 'No conto el buyback.' }
if ($text -notmatch 'Conexi.n con Dota puesta al d.a' -or (Get-Content $cfg -Raw) -notmatch '"items"') { throw 'No puso al dia la conexion con Dota.' }
if ($text -notmatch 'Runa de poder en 2\d segundos') { throw 'No aviso de la runa de los 28:00 a un mid.' }
if ($text -match 'Runa de poder y runa de recompensa en 2') { throw 'Aviso de una runa que no es de su rol.' }
if (([regex]::Matches($text, 'Te quedaste sin oro para el buyback')).Count -ne 1) { throw 'No aviso una vez del buyback.' }
if (([regex]::Matches($text, 'No llevas TP')).Count -ne 1) { throw 'No aviso una vez de que falta el TP.' }
if ((Get-Content (Join-Path $folder 'matches.json') -Raw) -notmatch '"DeathLog":\[\{"At":1901') { throw 'No apunto la muerte.' }
if (([regex]::Matches($text, 'Rachas: 10 jugadores')).Count -ne 1) { throw 'No busco una vez las rachas de la partida.' }
if (Get-ChildItem $folder, $local -Recurse -File | Select-String -SimpleMatch $key -List) { throw 'La clave de Steam esta sin cifrar en un archivo.' }
if ($text -notmatch 'Objetos de Muerta: 60 partidas') { throw 'No busco que se compra con Muerta.' }
if (([regex]::Matches($text, 'Ya tienes oro para ')).Count -lt 1) { throw 'No aviso de que ya hay oro para un objeto.' }
if ($text -notmatch 'Fotos de los objetos sacadas de Dota: 2') { throw 'No saco las fotos de los objetos.' }
if ((Get-Content (Join-Path $folder 'matches.json') -Raw) -notmatch '"Score":\d+') { throw 'La partida no tiene nota.' }
if ($text -notmatch 'Victoria . Muerta') { throw 'No guardo la partida.' }
if ((Get-Content (Join-Path $folder 'matches.json') -Raw) -notmatch '"GoldPerMinute":588') { throw 'La partida no esta en matches.json.' }
if ((Get-Content (Join-Path $folder 'settings.json') -Raw) -notmatch '"arc_flux_spark":\d+') { throw 'No guardo el mejor tiempo del entrenador.' }
if ($text -notmatch 'sacadas de Dota: 3, con v.deo: 3') { throw 'No saco las fotos del juego.' }
if ($text -match 'falta WebView2') { Write-Host 'AVISO: aqui no hay WebView2; las fotos animadas quedan sin probar.' }
elseif ($moved -lt 3 -or $page -lt 3) { throw "Las fotos no se mueven (carta $moved %, pagina $page %)." }
Write-Host 'Todo bien.'
