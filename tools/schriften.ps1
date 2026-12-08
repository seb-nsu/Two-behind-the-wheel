# Schriften für alle Sprachen neu schneiden (Plan 5.9): nach neuen Übersetzungen, wenn der Texte-Test fehlende Zeichen meldet.
# Holt Noto Sans CJK 2.004 (OFL) als Quelle nach tools\bin\noto (oder nimmt $env:SCHRIFT_QUELLE) und ruft tools\schriften.py auf.
# Gegenstück für die Cloud: tools/schriften.sh. Braucht Python 3 mit fontTools (pip install fonttools).
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$quelle = if ($env:SCHRIFT_QUELLE) { $env:SCHRIFT_QUELLE } else { Join-Path $root 'tools\bin\noto' }
New-Item -ItemType Directory -Force -Path $quelle | Out-Null

& python -c "import fontTools" 2>$null
if ($LASTEXITCODE -ne 0) { & python -m pip install --quiet fonttools }

$ttc = Join-Path $quelle 'NotoSansCJK-Regular.ttc'
if (-not (Test-Path $ttc)) {
    Write-Host '>> Noto Sans CJK 2.004 herunterladen'
    $tmp = Join-Path ([System.IO.Path]::GetTempPath()) ([System.Guid]::NewGuid())
    New-Item -ItemType Directory -Path $tmp | Out-Null
    Invoke-WebRequest -Uri 'https://github.com/notofonts/noto-cjk/releases/download/Sans2.004/03_NotoSansCJK-OTC.zip' -OutFile (Join-Path $tmp 'cjk.zip')
    Expand-Archive -Path (Join-Path $tmp 'cjk.zip') -DestinationPath $tmp -Force
    Get-ChildItem -Path $tmp -Recurse -Filter 'NotoSansCJK-Regular.ttc' | Select-Object -First 1 | Copy-Item -Destination $ttc
    Remove-Item -Recurse -Force $tmp
}

& python (Join-Path $root 'tools\schriften.py') --quelle $quelle
exit $LASTEXITCODE
