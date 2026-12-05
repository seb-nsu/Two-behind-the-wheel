# Headless-Spieltests (Review-Paket C-06): die Testskripte aus game\src\Testing\ der Reihe nach, jeweils mit
# Zeitlimit und Prüfung der OK-Zeile. Läuft gegen den Editor (Godot mit --path game) oder gegen einen exportierten Build.
# Gegenstück für Linux/Cloud und CI: tools/spieltests.sh.
#
#   powershell -ExecutionPolicy Bypass -File tools\spieltests.ps1                     # alle Tests mit Godot und game\
#   powershell -ExecutionPolicy Bypass -File tools\spieltests.ps1 smoke menue         # nur einzelne Tests
#   powershell -ExecutionPolicy Bypass -File tools\spieltests.ps1 -Exe build\windows\ZweiAmSteuer.console.exe
#
# Tests: smoke, hof, hof-ramme, ende, ende-wrack, menue, gamepad, netz, netz-abbruch.
# Godot wie in tools\test.ps1: GODOT_BIN (nur .NET-Fassung) oder die Fassung laut .godot-version in der Spiele-Basis.
# Logs landen in $env:SPIELTEST_LOGS (Standard spieltest-logs\).
# Voraussetzung mit Editor: einmal "--import" und "dotnet build game\ZweiAmSteuer.sln".
param(
    [string]$Exe = '',
    [Parameter(ValueFromRemainingArguments = $true)][string[]]$Tests
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $Tests -or $Tests.Count -eq 0) {
    $Tests = @('smoke', 'hof', 'hof-ramme', 'ende', 'ende-wrack', 'menue', 'gamepad', 'netz', 'netz-abbruch')
}

if ($Exe) {
    if (-not (Test-Path $Exe)) { Write-Error "Build nicht gefunden: $Exe"; exit 1 }
    $prog = (Resolve-Path $Exe).Path
    $basis = @('--headless')
} else {
    $prog = $env:GODOT_BIN
    if ($prog -and -not $IsLinux -and (Split-Path -Leaf $prog) -notmatch 'mono') { $prog = $null }
    if (-not $prog) {
        $sb = if ($env:SPIELE_BASIS) { $env:SPIELE_BASIS } else { 'E:\Claude\Spiele-Basis' }
        $kennung = (Get-Content (Join-Path $root '.godot-version') -Raw).Trim()
        $version = $kennung.Split('-')[0]
        $ordner = Join-Path $sb "werkzeuge\godot\$kennung"
        $prog = @(
            (Join-Path $ordner "Godot_v$version-stable_mono_win64_console.exe"),
            (Join-Path $ordner "Godot_v$version-stable_mono_win64.exe")
        ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    }
    if (-not $prog -or -not (Test-Path $prog)) {
        Write-Error 'Godot .NET nicht gefunden (Version laut .godot-version). GODOT_BIN auf die Godot-.exe setzen.'
        exit 1
    }
    $basis = @('--headless', '--path', (Join-Path $root 'game'))
}

$logs = if ($env:SPIELTEST_LOGS) { $env:SPIELTEST_LOGS } else { 'spieltest-logs' }
New-Item -ItemType Directory -Force -Path $logs | Out-Null
$fehler = New-Object System.Collections.Generic.List[string]

# Startet einen Prozess mit Zeitlimit; stdout und stderr landen in $log.
function Start-Lauf([string[]]$argumente, [string]$log) {
    $alle = $basis + @('--') + $argumente
    return Start-Process -FilePath $prog -ArgumentList $alle -NoNewWindow -PassThru `
        -RedirectStandardOutput $log -RedirectStandardError "$log.err"
}

function Warte([System.Diagnostics.Process]$p, [int]$sekunden) {
    if (-not $p.WaitForExit($sekunden * 1000)) { $p.Kill(); Write-Host "   Zeitlimit $sekunden s überschritten" }
}

function Log-Text([string]$log) {
    $text = ''
    foreach ($f in @($log, "$log.err")) { if (Test-Path $f) { $text += (Get-Content $f -Raw) } }
    return $text
}

function Einzeln([string]$name, [int]$limit, [string]$muster, [string[]]$argumente) {
    Write-Host ">> $name"
    $log = Join-Path $logs "$name.log"
    $p = Start-Lauf $argumente $log
    Warte $p $limit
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
    Warte $g 150
    Warte $h 150
    $mh = 'NET-SMOKE OK \[Host\]'
    $mg = 'NET-SMOKE OK \[Gast\]'
    if ($extra -match '^--net-drop=') { $mh += '.*wiederverbunden=1'; $mg += '.*wiederverbunden=1' }
    $th = Log-Text $logHost
    $tg = Log-Text $logGast
    (($th + "`n" + $tg) -split "`n") | Where-Object { $_ -match 'NET-SMOKE' } | Write-Host
    if (-not ($th -match $mh -and $tg -match $mg)) { $fehler.Add($name) }
}

foreach ($t in $Tests) {
    switch ($t) {
        'smoke'        { Einzeln 'smoke' 300 'SMOKE-TEST OK' @('--smoke-test') }
        'hof'          { Einzeln 'hof' 120 'HOF-TEST OK' @('--hof-test') }
        'hof-ramme'    { Einzeln 'hof-ramme' 120 'HOF-TEST OK' @('--hof-test', '--hof-ramme') }
        'ende'         { Einzeln 'ende' 120 'ENDE-TEST OK' @('--ende-test', '--testtasten') }
        'ende-wrack'   { Einzeln 'ende-wrack' 120 'ENDE-TEST OK' @('--ende-test', '--ende-wrack', '--testtasten') }
        'menue'        { Einzeln 'menue' 120 'MENUE-TEST OK' @('--menue-test') }
        'gamepad'      { Einzeln 'gamepad' 120 'GAMEPAD-TEST OK' @('--gamepad-test') }
        'netz'         { Netz 'netz' 24690 @() }
        'netz-abbruch' { Netz 'netz-abbruch' 24691 @('--net-drop=300') }
        default        { Write-Host "Unbekannter Test: $t"; $fehler.Add($t) }
    }
}

if ($fehler.Count -gt 0) {
    Write-Host "SPIELTESTS FEHLER: $($fehler -join ' ') (Logs in $logs\)"
    exit 1
}
Write-Host "SPIELTESTS OK: $($Tests -join ' ')"
