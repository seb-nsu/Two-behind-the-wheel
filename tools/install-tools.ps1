# Installiert die Hilfswerkzeuge des Projekts nach tools\bin\ (Windows, Sebastians Rechner).
# Gegenstück für Linux/Cloud/CI: tools/install-tools.sh. Mehrfach ausführbar, lädt nur Fehlendes.
#
#   powershell -ExecutionPolicy Bypass -File tools\install-tools.ps1
#
# Derzeit: gltfpack (meshoptimizer) zum Verkleinern von Meshy-/Blockbench-Exporten. Liegt die passende Version
# schon in der Spiele-Basis ($env:SPIELE_BASIS, Standard E:\Claude\Spiele-Basis, unter werkzeuge\cli\), wird sie
# von dort kopiert statt heruntergeladen.
# Phantom Camera liegt fertig unter game\addons\, gdUnit4Net kommt per NuGet beim Build.
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'   # sonst ist Invoke-WebRequest in PowerShell 5.1 sehr langsam

$GltfpackVersion = if ($env:GLTFPACK_VERSION) { $env:GLTFPACK_VERSION } else { '1.3' }

$root = Split-Path -Parent $PSScriptRoot
$bin = Join-Path $root 'tools/bin'
New-Item -ItemType Directory -Force -Path $bin | Out-Null

$onLinux = ($IsLinux -eq $true)
$exe = if ($onLinux) { Join-Path $bin 'gltfpack' } else { Join-Path $bin 'gltfpack.exe' }
$zipName = if ($onLinux) { 'gltfpack-ubuntu.zip' } else { 'gltfpack-windows.zip' }

$basis = if ($env:SPIELE_BASIS) { $env:SPIELE_BASIS } else { 'E:\Claude\Spiele-Basis' }
$zentral = Join-Path $basis 'werkzeuge\cli\gltfpack.exe'

$current = ''
if (Test-Path $exe) { $current = (& $exe -v 2>&1 | Select-Object -First 1) -as [string] }

if ($current -eq "gltfpack $GltfpackVersion") {
    Write-Host ">> gltfpack $GltfpackVersion ist schon da"
} elseif (-not $onLinux -and (Test-Path $zentral) -and (((& $zentral -v 2>&1 | Select-Object -First 1) -as [string]) -eq "gltfpack $GltfpackVersion")) {
    Write-Host ">> gltfpack $GltfpackVersion aus der Spiele-Basis kopieren"
    Copy-Item $zentral $exe -Force
} else {
    Write-Host ">> gltfpack $GltfpackVersion herunterladen"
    $tmp = Join-Path ([System.IO.Path]::GetTempPath()) ("gltfpack-" + [guid]::NewGuid())
    New-Item -ItemType Directory -Path $tmp | Out-Null
    try {
        $zip = Join-Path $tmp $zipName
        Invoke-WebRequest -UseBasicParsing -Uri "https://github.com/zeux/meshoptimizer/releases/download/v$GltfpackVersion/$zipName" -OutFile $zip
        Expand-Archive -Path $zip -DestinationPath $tmp -Force
        Copy-Item (Join-Path $tmp (Split-Path -Leaf $exe)) $exe -Force
        if ($onLinux) { & chmod 755 $exe }
    } finally {
        Remove-Item -Recurse -Force $tmp
    }
}

Write-Host (">> Fertig: " + ((& $exe -v 2>&1 | Select-Object -First 1) -as [string]))
