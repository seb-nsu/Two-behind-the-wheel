# Alle Tests: Core-Tests (xUnit, ohne Godot) und Godot-Tests (gdUnit4Net, game\test\).
# Gegenstück für Linux/Cloud: tools/test.sh.
#
#   powershell -ExecutionPolicy Bypass -File tools\test.ps1            # beides
#   powershell -ExecutionPolicy Bypass -File tools\test.ps1 core       # nur Core-Tests
#   powershell -ExecutionPolicy Bypass -File tools\test.ps1 godot      # nur Godot-Tests
#
# Godot wird über die Umgebungsvariable GODOT_BIN gefunden, sonst am üblichen Ort auf Sebastians Rechner.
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
    if (-not $godot) {
        $candidates = @(
            'E:\Game Engine\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe',
            'E:\Game Engine\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe'
        )
        $godot = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
        if (-not $godot -and $IsLinux) {
            $cmd = Get-Command godot -ErrorAction SilentlyContinue
            if ($cmd) { $godot = (Get-Item $cmd.Source).ResolvedTarget; if (-not $godot) { $godot = $cmd.Source } }
        }
    }
    if (-not $godot -or -not (Test-Path $godot)) {
        Write-Error 'Godot 4.7.2 .NET nicht gefunden. Umgebungsvariable GODOT_BIN auf die Godot-.exe setzen.'
        exit 1
    }
    $env:GODOT_BIN = $godot
    Write-Host ">> Godot-Tests mit $godot"
    $game = Join-Path $root 'game'
    # Ohne Import kennt Godot die Addon-Klassen (Phantom Camera) bei einem frischen Klon noch nicht
    if (-not (Test-Path (Join-Path $game '.godot'))) { & $godot --headless --path $game --import 2>&1 | Out-Null }
    Run 'dotnet' @('build', (Join-Path $game 'ZweiAmSteuer.csproj'), '-c', 'Debug')
    Run 'dotnet' @('test', (Join-Path $game 'ZweiAmSteuer.csproj'), '--no-build', '--settings', (Join-Path $game '.runsettings'))
}
