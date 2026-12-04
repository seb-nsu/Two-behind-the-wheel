# Meshy-/Blockbench-Export für Godot verkleinern (gltfpack, meshoptimizer).
# Gegenstück für Linux/Cloud: tools/gltfpack.sh (gleiche Bedienung).
#
#   powershell -ExecutionPolicy Bypass -File tools\gltfpack.ps1 <eingabe.glb|ordner> <ausgabe.glb|ordner> [gltfpack-Optionen]
#
# Beispiele:
#   tools\gltfpack.ps1 art\meshy\eiswagen.glb game\assets\models\eiswagen.glb
#   tools\gltfpack.ps1 art\meshy\eiswagen.glb game\assets\models\eiswagen.glb -si 0.3    # auf 30 % der Dreiecke
#   tools\gltfpack.ps1 art\meshy\ game\assets\models\ -si 0.5 -tw -tl 512              # ganzer Ordner, WebP, max. 512 px
#
# Immer gesetzt: -noq. Godot 4.7 kann KHR_mesh_quantization nicht importieren (geprüft 04.12.2026),
# deshalb bleiben die Vertex-Daten in float. Ebenso kein -c/-cc (EXT_meshopt_compression kennt Godot auch nicht).
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$onLinux = ($IsLinux -eq $true)
$gp = if ($onLinux) { Join-Path $root 'tools/bin/gltfpack' } else { Join-Path $root 'tools/bin/gltfpack.exe' }
if (-not (Test-Path $gp)) { & (Join-Path $PSScriptRoot 'install-tools.ps1') | Out-Null }

if ($args.Count -lt 2) {
    Get-Content $PSCommandPath | Select-Object -First 10 | ForEach-Object { $_ -replace '^# ?', '' }
    exit 1
}
$in = $args[0]
$out = $args[1]
$extra = @()
if ($args.Count -gt 2) { $extra = $args[2..($args.Count - 1)] }
foreach ($a in $extra) {
    if (@('-c', '-cc', '-cz') -contains $a) {
        Write-Error "$a erzeugt EXT_meshopt_compression, das Godot nicht lesen kann."
        exit 1
    }
}

function Pack([string]$src, [string]$dst) {
    $dir = Split-Path -Parent $dst
    if ($dir) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
    & $gp -i $src -o $dst -noq @extra
    if ($LASTEXITCODE -ne 0) { throw "gltfpack ist bei $src fehlgeschlagen" }
    $a = [int]((Get-Item $src).Length / 1024)
    $b = [int]((Get-Item $dst).Length / 1024)
    Write-Host "$(Split-Path -Leaf $src): $a KB -> $b KB"
}

if (Test-Path $in -PathType Container) {
    $files = @(Get-ChildItem -Path $in -File | Where-Object { @('.glb', '.gltf') -contains $_.Extension.ToLower() })
    if ($files.Count -eq 0) { Write-Error "Keine .glb/.gltf in $in"; exit 1 }
    foreach ($f in $files) { Pack $f.FullName (Join-Path $out ($f.BaseName + '.glb')) }
} else {
    Pack $in $out
}
