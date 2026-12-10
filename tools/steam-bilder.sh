#!/usr/bin/env bash
# Steam-Grafiken und Store-Texte prüfen (Plan 3.22). Gegenstück: tools/steam-bilder.ps1. Aufruf und Optionen: tools/steam_bilder.py --help
exec python3 "$(dirname "${BASH_SOURCE[0]}")/steam_bilder.py" "$@"
