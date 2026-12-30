# Headless-Spieltests (Review-Paket C-06): die Testskripte aus game\src\Testing\ der Reihe nach, jeweils mit
# Zeitlimit und Prüfung der OK-Zeile. Läuft gegen den Editor (Godot mit --path game) oder gegen einen exportierten Build.
# Gegenstück für Linux/Cloud und CI: tools/spieltests.sh.
#
#   powershell -ExecutionPolicy Bypass -File tools\spieltests.ps1                     # alle Tests mit Godot und game\
#   powershell -ExecutionPolicy Bypass -File tools\spieltests.ps1 smoke menue         # nur einzelne Tests
#   powershell -ExecutionPolicy Bypass -File tools\spieltests.ps1 -Exe build\windows\ZweiAmSteuer.console.exe
#
# Tests: smoke, hof, hof-ramme, ende, ende-wrack, ende-kunde, ende-finalboss, menue, texte, musik, replay, camping, garten, hafen, vulkan, boss, schicht, tipps, einstieg, foto, demo, beenden, friendspass, vollversion, muell, traktor, limo, pizza, feuerwehr, fahrschule, gamepad, renn, renn-koop, renn-split, zombiemeister, duell, duell-2v2, netz, netz-abbruch, netz-einstieg, netz-neustart, netz-neustart-host, beenden-netz, netz-zm, netz-duell, netz-duell-2v2, netz-renn, netz-renn-koop.
# Godot findet tools\godot-finden.ps1: GODOT_MONO_BIN oder GODOT_BIN (nur .NET-Fassung) oder die Fassung laut .godot-version in der Spiele-Basis.
# Logs landen in $env:SPIELTEST_LOGS (Standard spieltest-logs\).
# Voraussetzung mit Editor: einmal "--import" und "dotnet build game\ZweiAmSteuer.sln".
# PositionalBinding aus: sonst landet "smoke" in -Exe statt in der Testliste.
[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$Exe = '',
    [Parameter(ValueFromRemainingArguments = $true)][string[]]$Tests
)
$ErrorActionPreference = 'Stop'
# Godot schreibt UTF-8. Windows PowerShell 5.1 liest Dateien ohne BOM sonst als ANSI und zeigt „Ã¼“ statt „ü“
# (Befund 07.12.2026); die Konsole gibt dazu UTF-8 aus.
try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch { }
$root = Split-Path -Parent $PSScriptRoot
if (-not $Tests -or $Tests.Count -eq 0) {
    $Tests = @('smoke', 'hof', 'hof-ramme', 'ende', 'ende-wrack', 'ende-kunde', 'ende-finalboss', 'menue', 'texte', 'musik', 'replay', 'camping', 'garten', 'hafen', 'vulkan', 'boss', 'schicht', 'tipps', 'einstieg', 'foto', 'demo', 'beenden', 'friendspass', 'vollversion', 'muell', 'traktor', 'limo', 'pizza', 'feuerwehr', 'fahrschule', 'gamepad', 'renn', 'renn-koop', 'renn-split', 'zombiemeister', 'duell', 'duell-2v2', 'netz', 'netz-abbruch', 'netz-einstieg', 'netz-neustart', 'netz-neustart-host', 'beenden-netz', 'netz-zm', 'netz-duell', 'netz-duell-2v2', 'netz-renn', 'netz-renn-koop')
}

if ($Exe) {
    if (-not (Test-Path $Exe)) { Write-Error "Build nicht gefunden: $Exe"; exit 1 }
    $prog = (Resolve-Path $Exe).Path
    $basis = @('--headless')
} else {
    . (Join-Path $PSScriptRoot 'godot-finden.ps1')
    $prog = Find-Godot -Konsole
    $basis = @('--headless', '--path', (Join-Path $root 'game'))
}

$logs = if ($env:SPIELTEST_LOGS) { $env:SPIELTEST_LOGS } else { 'spieltest-logs' }
New-Item -ItemType Directory -Force -Path $logs | Out-Null
$fehler = New-Object System.Collections.Generic.List[string]

# Startet einen Prozess mit Zeitlimit; stdout und stderr landen in $log.
function Start-Lauf([string[]]$argumente, [string]$log) {
    $alle = $basis + @('--') + $argumente
    $p = Start-Process -FilePath $prog -ArgumentList $alle -NoNewWindow -PassThru `
        -RedirectStandardOutput $log -RedirectStandardError "$log.err"
    $null = $p.Handle # ohne diesen Zugriff liefert Windows PowerShell 5.1 später keinen ExitCode
    return $p
}

# Die Testskripte enden mit 0 oder 1. Alles andere ist ein Absturz (z. B. 0xC0000005), auch nach der OK-Zeile.
function Warte([System.Diagnostics.Process]$p, [int]$sekunden, [string]$name) {
    if (-not $p.WaitForExit($sekunden * 1000)) { $p.Kill(); Write-Host "   Zeitlimit $sekunden s überschritten"; return }
    if ($p.ExitCode -notin 0, 1) {
        Write-Host ('   Absturz (Rückgabewert 0x{0:X8})' -f $p.ExitCode)
        $fehler.Add($name)
    }
}

function Log-Text([string]$log) {
    $text = ''
    foreach ($f in @($log, "$log.err")) { if (Test-Path $f) { $text += (Get-Content $f -Raw -Encoding UTF8) } }
    return $text
}

function Einzeln([string]$name, [int]$limit, [string]$muster, [string[]]$argumente) {
    Write-Host ">> $name"
    $log = Join-Path $logs "$name.log"
    $p = Start-Lauf $argumente $log
    Warte $p $limit $name
    $text = Log-Text $log
    $zeile = ($text -split "`n") | Where-Object { $_ -match $muster } | Select-Object -Last 1
    if ($zeile) {
        Write-Host $zeile
        if ($Exe -and $text -match 'Failed to instantiate an autoload') { Write-Host '   Autoload im Export kaputt'; $fehler.Add($name) }
    } else {
        ($text -split "`n") | Select-Object -Last 20 | Write-Host
        $fehler.Add($name)
    }
}

function Netz([string]$name, [int]$port, [string[]]$extra) {
    Write-Host ">> $name"
    $logHost = Join-Path $logs "$name-host.log"
    $logGast = Join-Path $logs "$name-gast.log"
    $h = Start-Lauf (@('--net-smoke-host', '--host', "--port=$port", '--net-latency=100') + $extra) $logHost
    Start-Sleep -Seconds 2
    $g = Start-Lauf (@('--net-smoke-guest', '--join=127.0.0.1', "--port=$port", '--net-latency=100') + $extra) $logGast
    Warte $g 150 $name
    Warte $h 150 $name
    $mh = 'NET-SMOKE OK \[Host\]'
    $mg = 'NET-SMOKE OK \[Gast\]'
    if ($extra -match '^--net-drop=') { $mh += '.*wiederverbunden=1'; $mg += '.*wiederverbunden=1' }
    $th = Log-Text $logHost
    $tg = Log-Text $logGast
    (($th + "`n" + $tg) -split "`n") | Where-Object { $_ -match 'NET-SMOKE' } | Write-Host
    if (-not ($th -match $mh -and $tg -match $mg)) { $fehler.Add($name) }
}

# Zombiemeister online: Host fährt Runde 1, Gast Runde 2 (Seitentausch über Neustart).
function NetzZm([string]$name, [int]$port) {
    Write-Host ">> $name"
    $logHost = Join-Path $logs "$name-host.log"
    $logGast = Join-Path $logs "$name-gast.log"
    $h = Start-Lauf @('--zm-netz-host', '--zombiemeister', '--host', "--port=$port", '--net-latency=80') $logHost
    Start-Sleep -Seconds 2
    $g = Start-Lauf @('--zm-netz-gast', '--join=127.0.0.1', "--port=$port", '--net-latency=80') $logGast
    Warte $g 150 $name
    Warte $h 150 $name
    $th = Log-Text $logHost
    $tg = Log-Text $logGast
    (($th + "`n" + $tg) -split "`n") | Where-Object { $_ -match 'NET-ZM' } | Write-Host
    if (-not ($th -match 'NET-ZM OK \[Host\]' -and $tg -match 'NET-ZM OK \[Gast\]')) { $fehler.Add($name) }
}

# Duell online: Host Team Rosa, Gast Team Blau, je ein Bot am Steuer. $extra geht an beide (--zwei-gegen-zwei; der Gast prüft das Format aus dem Welcome).
function NetzDuell([string]$name, [int]$port, [string[]]$extra = @()) {
    Write-Host ">> $name"
    $logHost = Join-Path $logs "$name-host.log"
    $logGast = Join-Path $logs "$name-gast.log"
    $h = Start-Lauf (@('--duell-netz-host', "--port=$port", '--net-latency=80') + $extra) $logHost
    Start-Sleep -Seconds 2
    $g = Start-Lauf (@('--duell-netz-gast', '--join=127.0.0.1', "--port=$port", '--net-latency=80') + $extra) $logGast
    Warte $g 120 $name
    Warte $h 120 $name
    $th = Log-Text $logHost
    $tg = Log-Text $logGast
    (($th + "`n" + $tg) -split "`n") | Where-Object { $_ -match 'DUELL-NETZ' } | Write-Host
    if (-not ($th -match 'DUELL-NETZ OK \[Host\]' -and $tg -match 'DUELL-NETZ OK \[Gast\]')) { $fehler.Add($name) }
}

# Rennen online (Großer Preis), Bots an beiden Steuern; mit --ein-wagen sitzt der Gast am Turm.
function NetzRenn([string]$name, [int]$port, [string[]]$extra = @()) {
    Write-Host ">> $name"
    $logHost = Join-Path $logs "$name-host.log"
    $logGast = Join-Path $logs "$name-gast.log"
    $h = Start-Lauf (@('--renn-netz-host', "--port=$port", '--net-latency=80') + $extra) $logHost
    Start-Sleep -Seconds 2
    $g = Start-Lauf (@('--renn-netz-gast', '--join=127.0.0.1', "--port=$port", '--net-latency=80') + $extra) $logGast
    Warte $g 120 $name
    Warte $h 120 $name
    $th = Log-Text $logHost
    $tg = Log-Text $logGast
    (($th + "`n" + $tg) -split "`n") | Where-Object { $_ -match 'RENN-NETZ' } | Write-Host
    if (-not ($th -match 'RENN-NETZ OK \[Host\]' -and $tg -match 'RENN-NETZ OK \[Gast\]')) { $fehler.Add($name) }
}

# .NET räumt mit 256 MB Vorrat bis zum Schluss nicht auf (siehe "beenden" in spieltests.sh).
function Mit-Vorrat([scriptblock]$test) {
    $vorher = $env:DOTNET_GCgen0size
    $env:DOTNET_GCgen0size = '0x10000000'
    try { & $test } finally { $env:DOTNET_GCgen0size = $vorher }
}

foreach ($t in $Tests) {
    switch ($t) {
        'smoke'        { Einzeln 'smoke' 300 'SMOKE-TEST OK' @('--smoke-test') }
        'hof'          { Einzeln 'hof' 120 'HOF-TEST OK' @('--hof-test') }
        'hof-ramme'    { Einzeln 'hof-ramme' 120 'HOF-TEST OK' @('--hof-test', '--hof-ramme') }
        'ende'         { Einzeln 'ende' 120 'ENDE-TEST OK' @('--ende-test', '--testtasten') }
        'ende-wrack'   { Einzeln 'ende-wrack' 120 'ENDE-TEST OK' @('--ende-test', '--ende-wrack', '--testtasten') }
        'ende-kunde'   { Einzeln 'ende-kunde' 120 'ENDE-TEST OK' @('--ende-test', '--ende-kunde', '--testtasten') }
        'ende-finalboss' { Einzeln 'ende-finalboss' 120 'ENDE-TEST OK' @('--ende-test', '--ende-kunde', '--testtasten', '--biom=vulkan') }
        'menue'        { Einzeln 'menue' 120 'MENUE-TEST OK' @('--menue-test') }
        'texte'        { Einzeln 'texte' 120 'TEXTE-TEST OK' @('--texte-test') }
        'musik'        { Einzeln 'musik' 120 'MUSIK-TEST OK' @('--musik-test') }
        'replay'       { Einzeln 'replay' 180 'REPLAY-TEST OK' @('--replay-test') }
        'camping'      { Einzeln 'camping' 120 'CAMPING-TEST OK' @('--camping-test', '--biom=camping') }
        'garten'       { Einzeln 'garten' 120 'GARTEN-TEST OK' @('--garten-test', '--biom=garten') }
        'hafen'        { Einzeln 'hafen' 120 'HAFEN-TEST OK' @('--hafen-test', '--biom=hafen') }
        'vulkan'       { Einzeln 'vulkan' 120 'VULKAN-TEST OK' @('--vulkan-test', '--biom=vulkan') }
        'boss'         { Einzeln 'boss' 120 'BOSS-TEST OK' @('--boss-test') }
        # Nicht in der Standardliste: gibt eine Liste zum Ansehen aus, kein Urteil (docs/KOOP-TESTS.md).
        'bewegung'     { Einzeln 'bewegung' 150 'BEWEGUNG-TEST OK' @('--bewegung-test') }
        'schicht'      { Einzeln 'schicht' 120 'SCHICHT-TEST OK' @('--schicht-test', '--schicht=5') }
        'tipps'        { Einzeln 'tipps' 150 'TIPPS-TEST OK' @('--tipps-test') }
        'einstieg'     { Einzeln 'einstieg' 120 'EINSTIEG-TEST OK' @('--einstieg-test', '--einstieg=1') }
        'foto'         { Einzeln 'foto' 120 'FOTO-TEST OK' @('--foto-test') }
        'demo'         { Einzeln 'demo' 120 'VARIANTEN-TEST OK' @('--varianten-test', '--variante=demo', '--biom=vulkan', '--wagen=muell') }
        # Absturz beim Beenden erzwingen, Erklärung in spieltests.sh.
        'beenden'      { Mit-Vorrat { Einzeln 'beenden' 120 'VARIANTEN-TEST OK' @('--varianten-test', '--variante=demo', '--biom=vulkan', '--wagen=muell') } }
        'beenden-netz' { Mit-Vorrat { Netz 'beenden-netz' 24698 @() } }
        'friendspass'  { Einzeln 'friendspass' 120 'VARIANTEN-TEST OK' @('--varianten-test', '--variante=friendspass') }
        'vollversion'  { Einzeln 'vollversion' 120 'VARIANTEN-TEST OK' @('--varianten-test') }
        'muell'        { Einzeln 'muell' 120 'MUELL-TEST OK' @('--muell-test', '--wagen=muell') }
        'traktor'      { Einzeln 'traktor' 120 'TRAKTOR-TEST OK' @('--traktor-test', '--wagen=traktor') }
        'limo'         { Einzeln 'limo' 120 'LIMO-TEST OK' @('--limo-test', '--wagen=limo') }
        'pizza'        { Einzeln 'pizza' 120 'PIZZA-TEST OK' @('--pizza-test', '--wagen=pizza') }
        'feuerwehr'    { Einzeln 'feuerwehr' 120 'FEUERWEHR-TEST OK' @('--feuerwehr-test', '--wagen=feuerwehr') }
        'fahrschule'   { Einzeln 'fahrschule' 120 'FAHRSCHULE-TEST OK' @('--fahrschule-test', '--wagen=fahrschule') }
        'gamepad'      { Einzeln 'gamepad' 120 'GAMEPAD-TEST OK' @('--gamepad-test') }
        'renn'         { Einzeln 'renn' 240 'RENN-TEST OK' @('--renn-test', '--texte') }
        'renn-koop'    { Einzeln 'renn-koop' 180 'RENN-TEST OK' @('--renn-test', '--zu-zweit', '--strecke=Harbour') }
        'renn-split'   { Einzeln 'renn-split' 240 'RENN-TEST OK' @('--renn-test', '--zwei-wagen', '--grosser-preis', '--strecke=Camping') }
        'zombiemeister' { Einzeln 'zombiemeister' 120 'ZOMBIEMEISTER-TEST OK' @('--zombiemeister-test') }
        'duell'        { Einzeln 'duell' 240 'DUELL-TEST OK' @('--duell-test', '--texte') }
        'duell-2v2'    { Einzeln 'duell-2v2' 180 'DUELL-TEST OK' @('--duell-test', '--zwei-gegen-zwei', '--wagen=limo', '--wagen-b=fahrschule') }
        'netz'         { Netz 'netz' 24690 @() }
        'netz-abbruch' { Netz 'netz-abbruch' 24691 @('--net-drop=300') }
        'netz-einstieg' { Netz 'netz-einstieg' 24695 @('--einstieg=1') }
        # Neustart in den ersten 10 s, einmal durch den Gast, einmal durch den Host (docs/KOOP-TESTS.md, Fehler 1).
        'netz-neustart' { Netz 'netz-neustart' 24696 @('--net-neustart=300') }
        'netz-neustart-host' { Netz 'netz-neustart-host' 24697 @('--net-neustart=300', '--net-neustart-host') }
        'netz-zm'      { NetzZm 'netz-zm' 24692 }
        'netz-duell'   { NetzDuell 'netz-duell' 24693 }
        'netz-duell-2v2' { NetzDuell 'netz-duell-2v2' 24694 @('--zwei-gegen-zwei') }
        'netz-renn'    { NetzRenn 'netz-renn' 24699 }
        'netz-renn-koop' { NetzRenn 'netz-renn-koop' 24700 @('--ein-wagen') }
        default        { Write-Host "Unbekannter Test: $t"; $fehler.Add($t) }
    }
}

if ($fehler.Count -gt 0) {
    Write-Host "SPIELTESTS FEHLER: $($fehler -join ' ') (Logs in $logs\)"
    exit 1
}
Write-Host "SPIELTESTS OK: $($Tests -join ' ')"
