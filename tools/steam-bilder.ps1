# Steam-Grafiken und Store-Texte prüfen (Plan 3.22). Gegenstück: tools/steam-bilder.sh. Aufruf und Optionen: tools/steam_bilder.py --help
# Zuerst den Python-Starter „py“: „python“ ist unter Windows oft nur der Store-Platzhalter.
$py = if (Get-Command py -ErrorAction SilentlyContinue) { "py" } else { "python" }
& $py (Join-Path $PSScriptRoot "steam_bilder.py") @args
exit $LASTEXITCODE
