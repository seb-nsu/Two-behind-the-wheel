# Leistungsmessung je Biom (Leistungsrunde 10.12.2026): --benchmark mit 300 Gegnern in jedem Biom, im Fenster
# auf der echten Grafikkarte. Ergebnis als Tabelle in leistung-<datum>.csv und auf der Konsole.
# Gegenstück für Linux/Cloud: tools/leistung.sh.
#
#   powershell -ExecutionPolicy Bypass -File tools\leistung.ps1                 # alle fünf Biome
#   powershell -ExecutionPolicy Bypass -File tools\leistung.ps1 garten vulkan   # nur einzelne
#   ... -VSync                                                                   # mit VSync (Standard: aus, sonst misst man nur die Bildwiederholrate)
#   ... hafen -Effekte alle -Sekunden 8                                          # Kosten einzelner Effekte (Grafikkarte)
#   ... hafen -Grafikkarte 1                                                     # andere Grafikkarte, z. B. die im Prozessor
#   ... hafen -Versuch glow -Effekte glow                                        # Bildversuch einschalten und messen
param([switch]$VSync, [string[]]$Effekte, [string[]]$Versuch, [int]$Sekunden, [int]$Grafikkarte = -1, [Parameter(ValueFromRemainingArguments = $true)][string[]]$Biome)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'godot-finden.ps1')
$godot = Find-Godot -Konsole
if (-not $Biome -or $Biome.Count -eq 0) { $Biome = @('strand', 'camping', 'garten', 'hafen', 'vulkan') }
$csv = Join-Path $root ("leistung-{0}.csv" -f (Get-Date -Format 'yyyy-MM-dd_HHmm'))
foreach ($b in $Biome) {
    Write-Host ">> $b"
    $argumente = @('--path', (Join-Path $root 'game'))
    if (-not $VSync) { $argumente += @('--disable-vsync') }
    if ($Grafikkarte -ge 0) { $argumente += @('--gpu-index', "$Grafikkarte") }
    $argumente += @('--', '--benchmark', "--biom=$b", "--csv=$csv")
    if ($Effekte) { $argumente += "--effekte=$($Effekte -join ',')" }
    if ($Versuch) { $argumente += "--versuch=$($Versuch -join ',')" }
    if ($Sekunden) { $argumente += "--sekunden=$Sekunden" }
    # Godot schreibt Warnungen auf stderr; mit 'Stop' bricht Windows PowerShell 5.1 sonst beim ersten Biom ab.
    $ErrorActionPreference = 'Continue'
    & $godot @argumente 2>&1 | ForEach-Object { "$_" } | Where-Object { $_ -match '^(BENCHMARK|LEISTUNG)' }
    $ErrorActionPreference = 'Stop'

}
Write-Host "Tabelle: $csv"
if (Test-Path $csv) { Import-Csv $csv -Delimiter ';' | Format-Table -AutoSize }
