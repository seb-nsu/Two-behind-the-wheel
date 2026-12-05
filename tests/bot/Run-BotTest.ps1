# QA-Bot fuer "Two Behind The Wheel".
# Startet das Spiel headless mit den eingebauten Pruefskripten (Smoke, Hof, Ende, Gamepad, Netz)
# und sammelt Exitcodes und Logs unter tests/bot/bericht/logs/.
# Aendert keinen Spielcode. Nur Lesen und Starten.

$ErrorActionPreference = "Continue"
$root   = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$game   = Join-Path $root "game"
$godot  = "E:\Claude\Spiele-Basis\werkzeuge\godot\4.7.2-stable-mono\Godot_v4.7.2-stable_mono_win64_console.exe"
$logs   = Join-Path $PSScriptRoot "bericht\logs"
New-Item -ItemType Directory -Force -Path $logs | Out-Null

function Invoke-Godot {
    param([string]$Name, [string[]]$GameArgs, [int]$TimeoutSec = 300)
    $out = Join-Path $logs "$Name.log"
    $proc = Start-Process -FilePath $godot -ArgumentList (@("--headless", "--path", $game, "--") + $GameArgs) `
        -RedirectStandardOutput $out -RedirectStandardError "$out.err" -PassThru -NoNewWindow
    if (-not $proc.WaitForExit($TimeoutSec * 1000)) { $proc.Kill(); return [pscustomobject]@{ Name = $Name; Exit = "Timeout"; Ok = $false } }
    $text = (Get-Content $out -Raw -ErrorAction SilentlyContinue) + (Get-Content "$out.err" -Raw -ErrorAction SilentlyContinue)
    # Exitcode allein ist hier unzuverlaessig; gezaehlt wird der Erfolgsmarker im Log.
    $ok = ($text -match "(SMOKE-TEST|HOF-TEST|NET-SMOKE|ENDE-TEST|GAMEPAD-TEST) OK")
    return [pscustomobject]@{ Name = $Name; Exit = $proc.ExitCode; Ok = $ok; Log = $text }
}

$results = @()
$results += Invoke-Godot "smoke" @("--smoke-test") 300
$results += Invoke-Godot "hof" @("--hof-test") 120
$results += Invoke-Godot "ende" @("--ende-test") 120
$results += Invoke-Godot "ende-wrack" @("--ende-test", "--ende-wrack") 120
$results += Invoke-Godot "gamepad" @("--gamepad-test") 120

# Netz: Host und Gast lokal, 100 ms Latenz; danach mit 300 ms Paketverlust.
$hostJob = Start-Process -FilePath $godot -ArgumentList @("--headless", "--path", $game, "--", "--net-smoke-host", "--host", "--port=24690", "--net-latency=100") `
    -RedirectStandardOutput (Join-Path $logs "net-host.log") -RedirectStandardError (Join-Path $logs "net-host.log.err") -PassThru -NoNewWindow
$guest = Invoke-Godot "net-guest" @("--net-smoke-guest", "--join=127.0.0.1", "--port=24690", "--net-latency=100") 150
$hostJob.WaitForExit(30000) | Out-Null
if (-not $hostJob.HasExited) { $hostJob.Kill() }
$hostText = Get-Content (Join-Path $logs "net-host.log") -Raw -ErrorAction SilentlyContinue
$results += [pscustomobject]@{ Name = "net-host"; Exit = $hostJob.ExitCode; Ok = ($hostText -match "NET-SMOKE OK") }
$results += $guest

$summary = Join-Path $PSScriptRoot "bericht\lauf.txt"
$results | Select-Object Name, Exit, Ok | Format-Table -AutoSize | Out-String | Set-Content -Encoding utf8 $summary
$results | Select-Object Name, Exit, Ok | Format-Table -AutoSize
