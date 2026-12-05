# Alle Tests: Core-Tests (xUnit, ohne Godot) und Godot-Tests (gdUnit4Net, game\test\).
# Gegenstück für Linux/Cloud: tools/test.sh.
#
#   powershell -ExecutionPolicy Bypass -File tools\test.ps1            # beides
#   powershell -ExecutionPolicy Bypass -File tools\test.ps1 core       # nur Core-Tests
#   powershell -ExecutionPolicy Bypass -File tools\test.ps1 godot      # nur Godot-Tests
#   powershell -ExecutionPolicy Bypass -File tools\test.ps1 spiel      # nur Headless-Spieltests (tools\spieltests.ps1)
#   powershell -ExecutionPolicy Bypass -File tools\test.ps1 komplett   # alles wie in der CI: Core, Godot, Spieltests
#
# Godot findet tools\godot-finden.ps1: GODOT_BIN (nur .NET-Fassung), sonst die Fassung laut .godot-version
# in der Spiele-Basis ($env:SPIELE_BASIS, Standard E:\Claude\Spiele-Basis).
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$what = if ($args.Count -gt 0) { $args[0] } else { 'alle' }
if ($what -notin @('alle', 'komplett', 'core', 'godot', 'spiel')) {
    Write-Error "Unbekannte Auswahl: $what (alle, komplett, core, godot, spiel)"
    exit 1
}

function Run([string]$exe, [string[]]$arguments) {
    & $exe @arguments
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

if ($what -in @('alle', 'komplett', 'core')) {
    Write-Host '>> Core-Tests'
    Run 'dotnet' @('test', (Join-Path $root 'tests/ZweiAmSteuer.Core.Tests'))
}

if ($what -in @('alle', 'komplett', 'godot')) {
    . (Join-Path $PSScriptRoot 'godot-finden.ps1')
    $godot = Find-Godot -Konsole
    $env:GODOT_BIN = $godot
    Write-Host ">> Godot-Tests mit $godot"
    $game = Join-Path $root 'game'
    # Ohne Import kennt Godot die Addon-Klassen bei einem frischen Klon noch nicht
    # Windows PowerShell 5.1 macht aus stderr-Zeilen einer .exe bei 2>&1 Fehler, die mit 'Stop' das Skript beenden
    if (-not (Test-Path (Join-Path $game '.godot'))) {
        $vorher = $ErrorActionPreference
        $ErrorActionPreference = 'Continue'
        & $godot --headless --path $game --import 2>&1 | Out-Null
        $ErrorActionPreference = $vorher
    }
    Run 'dotnet' @('build', (Join-Path $game 'ZweiAmSteuer.csproj'), '-c', 'Debug')
    & dotnet test (Join-Path $game 'ZweiAmSteuer.csproj') --no-build --settings (Join-Path $game '.runsettings')
    $testExit = $LASTEXITCODE
    # Den Ordner legt der Test-Adapter bei jedem Lauf an. Bleibt er liegen, meldet das Spiel im Debug-Build beim Start
    # "No loader found for resource: res://gdunit4_testadapter_v5/GdUnit4TestRunnerScene.cs" (wie in der CI entfernen).
    Get-ChildItem $game -Directory -Filter 'gdunit4_testadapter*' | Remove-Item -Recurse -Force
    if ($testExit -ne 0) { exit $testExit }
}

if ($what -in @('komplett', 'spiel')) {
    # Braucht den Debug-Build von oben (bei "spiel" allein: einmal "dotnet build game\ZweiAmSteuer.sln").
    & (Join-Path $PSScriptRoot 'spieltests.ps1')
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
