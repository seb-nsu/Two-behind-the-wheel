# ACE-Step-Proben als Platzhalter-Musik ins Spiel kopieren (Aufgabe 3.14), bis die 13 Demo-Stücke fertig sind.
# Gegenstück für Linux/Cloud: tools/musik-proben.sh (gleiche Bedienung).
#
#   powershell -ExecutionPolicy Bypass -File tools\musik-proben.ps1 [quellordner]
#
# Standard-Quelle: <Spiele-Basis>\assets\two-behind-the-wheel\generiert\ace-step\ (SPIELE_BASIS überschreibt die Spiele-Basis).
# Ziel: game\audio\music\<track-id>.ogg. Vorhandene fertige Stücke werden nicht überschrieben.
# Die Proben sind nicht im Repo (game/audio/music/.gitignore); der Musik-Spieler nimmt sie, sobald sie da liegen.
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$basis = if ($env:SPIELE_BASIS) { $env:SPIELE_BASIS } else { 'E:\Claude\Spiele-Basis' }
$src = if ($args.Count -gt 0) { $args[0] } else { Join-Path $basis 'assets\two-behind-the-wheel\generiert\ace-step' }
$dst = Join-Path $root 'game\audio\music'
New-Item -ItemType Directory -Force -Path $dst | Out-Null

# Probe -> Track-ID (wie MusicCatalog.Probes)
$proben = [ordered]@{
    'probe_menu_titel'       = 'menu_titel'
    'probe_b1_strand_stufe1' = 'b1_strand_stufe1'
    'probe_boss_krabbe'      = 'boss_krabbe'
}
$kopiert = 0
foreach ($p in $proben.Keys) {
    $von = Join-Path $src "$p.ogg"
    $nach = Join-Path $dst "$($proben[$p]).ogg"
    if (-not (Test-Path $von)) { Write-Host "fehlt: $von"; continue }
    if ((Test-Path $nach) -and -not (Get-Item $nach).Name.StartsWith('probe')) {
        if ((Get-FileHash $von).Hash -ne (Get-FileHash $nach).Hash) { Write-Host "bleibt (eigenes Stück): $nach"; continue }
    }
    Copy-Item -Force $von $nach
    Write-Host "kopiert: $p -> $($proben[$p]).ogg"
    $kopiert++
}
Write-Host "$kopiert Probe(n) in $dst. Einmal 'godot --headless --path game --import', damit der Export sie mitnimmt."
