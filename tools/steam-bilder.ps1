# Steam-Grafiken und Store-Texte prüfen (Plan 3.22). Gegenstück: tools/steam-bilder.sh. Aufruf und Optionen: tools/steam_bilder.py --help
$py = if (Get-Command python -ErrorAction SilentlyContinue) { "python" } else { "py" }
& $py (Join-Path $PSScriptRoot "steam_bilder.py") @args
exit $LASTEXITCODE
