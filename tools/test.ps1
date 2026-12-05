# Alle Tests: Core-Tests (xUnit, ohne Godot) und Godot-Tests (gdUnit4Net, game\test\).
# Gegenstück für Linux/Cloud: tools/test.sh.
#
#   powershell -ExecutionPolicy Bypass -File tools\test.ps1            # beides
#   powershell -ExecutionPolicy Bypass -File tools\test.ps1 core       # nur Core-Tests
#   powershell -ExecutionPolicy Bypass -File tools\test.ps1 godot      # nur Godot-Tests
#
# Godot wird über die Umgebungsvariable GODOT_BIN gefunden, sonst in der Spiele-Basis:
#   $env:SPIELE_BASIS (Standard E:\Claude\Spiele-Basis)\werkzeuge\godot\<Inhalt von .godot-version>\
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$what = if ($args.Count -gt 0) { $args[0] } else { 'alle' }

function Run([string]$exe, [string[]]$arguments) {
    & $exe @arguments
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

if ($what -eq 'alle' -or $what -eq 'core') {
    Write-Host '>> Core-Tests'
    Run 'dotnet' @('test', (Join-Path $root 'tests/ZweiAmSteuer.Core.Tests'))
}

if ($what -eq 'alle' -or $what -eq 'godot') {
    $godot = $env:GODOT_BIN
    # Bot-Test 05.12.2026: GODOT_BIN zeigte systemweit auf die normale Godot-Fassung (für die GDScript-Projekte).
    # Die kann kein C# laden, der Testlauf endete dann mit "Failed to connect: Connection timeout".
    # Ohne "mono" im Dateinamen gilt GODOT_BIN hier nicht, dann zählt die Fassung laut .godot-version.
    if ($godot -and -not $IsLinux -and (Split-Path -Leaf $godot) -notmatch 'mono') {
        Write-Warning "GODOT_BIN ist keine .NET-Fassung ($godot), nehme die Fassung laut .godot-version."
        $godot = $null
    }
    if (-not $godot) {
        $basis = if ($env:SPIELE_BASIS) { $env:SPIELE_BASIS } else { 'E:\Claude\Spiele-Basis' }
        $kennung = (Get-Content (Join-Path $root '.godot-version') -Raw).Trim()   # z. B. 4.7.2-stable-mono
        $version = $kennung.Split('-')[0]
        $ordner = Join-Path $basis "werkzeuge\godot\$kennung"
        $candidates = @(
            (Join-Path $ordner "Godot_v$version-stable_mono_win64_console.exe"),
            (Join-Path $ordner "Godot_v$version-stable_mono_win64.exe")
        )
        $godot = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
        if (-not $godot -and $IsLinux) {
            $cmd = Get-Command godot -ErrorAction SilentlyContinue
            if ($cmd) { $godot = (Get-Item $cmd.Source).ResolvedTarget; if (-not $godot) { $godot = $cmd.Source } }
        }
    }
    if (-not $godot -or -not (Test-Path $godot)) {
        Write-Error 'Godot .NET nicht gefunden (Version laut .godot-version). Umgebungsvariable GODOT_BIN auf die Godot-.exe setzen.'
        exit 1
    }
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
