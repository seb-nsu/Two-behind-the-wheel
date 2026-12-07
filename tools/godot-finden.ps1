# Findet Godot .NET für die Testskripte (wird von test.ps1, spieltests.ps1 und tests\bot\Window-Bot.ps1 per
# Punkt-Aufruf eingebunden). Gegenstück für Linux/Cloud: tools/godot-finden.sh.
#
#   . (Join-Path $PSScriptRoot 'godot-finden.ps1')
#   $godot = Find-Godot -Konsole      # Konsolenfassung (für Tests), sonst die Fensterfassung
#
# Reihenfolge: GODOT_MONO_BIN, GODOT_BIN, dann GODOT (CI), dann die Fassung laut .godot-version in der Spiele-Basis
# ($env:SPIELE_BASIS, Standard E:\Claude\Spiele-Basis, unter werkzeuge\godot\<Kennung>\), unter Linux zuletzt "godot" im PATH.
# Bot-Test 05.12.2026: GODOT_BIN zeigte systemweit auf die normale Godot-Fassung (für die GDScript-Projekte wie Max).
# Die lädt kein C#, Tests endeten mit "Failed to connect: Connection timeout". Ein Pfad ohne "mono" im Dateinamen
# gilt deshalb nicht und wird übergangen. Seit 07.12.2026 ohne Warnung: GODOT_BIN gehört auf Sebastians Rechner zu
# Max against the World (dessen einrichten.ps1 setzt sie auf die Fassung ohne .NET). Für .NET-Projekte gibt es
# GODOT_MONO_BIN, sonst reicht die Fassung laut .godot-version in der Spiele-Basis.

function Find-Godot([switch]$Konsole) {
    $root = Split-Path -Parent $PSScriptRoot
    foreach ($name in @('GODOT_MONO_BIN', 'GODOT_BIN', 'GODOT')) {
        $kandidat = [Environment]::GetEnvironmentVariable($name)
        if (-not $kandidat) { continue }
        if ((Split-Path -Leaf $kandidat) -notmatch 'mono') {
            Write-Verbose "$name ist keine .NET-Fassung von Godot ($kandidat), übergangen."
            continue
        }
        if (Test-Path $kandidat) { return (Resolve-Path $kandidat).Path }
        Write-Warning "$name zeigt auf eine fehlende Datei ($kandidat)."
    }

    $basis = if ($env:SPIELE_BASIS) { $env:SPIELE_BASIS } else { 'E:\Claude\Spiele-Basis' }
    $kennung = (Get-Content (Join-Path $root '.godot-version') -Raw).Trim()   # z. B. 4.7.2-stable-mono
    $version = $kennung.Split('-')[0]
    $ordner = Join-Path $basis "werkzeuge\godot\$kennung"
    # Nicht $konsole nennen: PowerShell unterscheidet keine Groß-/Kleinschreibung, das überschriebe den Schalter -Konsole.
    $konsolenExe = Join-Path $ordner "Godot_v$version-stable_mono_win64_console.exe"
    $fenster = Join-Path $ordner "Godot_v$version-stable_mono_win64.exe"
    $reihe = if ($Konsole) { @($konsolenExe, $fenster) } else { @($fenster, $konsolenExe) }
    $treffer = $reihe | Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($treffer) { return $treffer }

    if ($IsLinux) {
        $cmd = Get-Command godot -ErrorAction SilentlyContinue
        if ($cmd) {
            $ziel = (Get-Item $cmd.Source).ResolvedTarget
            if ($ziel) { return $ziel } else { return $cmd.Source }
        }
    }
    Write-Error 'Godot .NET nicht gefunden (Version laut .godot-version). GODOT_MONO_BIN auf die Godot-.NET-Datei setzen oder SPIELE_BASIS prüfen.'
    exit 1
}
