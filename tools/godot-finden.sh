#!/usr/bin/env bash
# Findet Godot .NET für die Testskripte (wird von test.sh und spieltests.sh per "source" eingebunden).
# Gegenstück für Windows: tools/godot-finden.ps1.
#
#   source "$(dirname "${BASH_SOURCE[0]}")/godot-finden.sh"; godot="$(godot_finden)" || exit 1
#
# Reihenfolge: GODOT_MONO_BIN, GODOT_BIN, dann GODOT (CI), dann "godot" im PATH (setup-cloud.sh legt den Link an).
# Ein Pfad ohne "mono" im Dateinamen ist die normale Godot-Fassung ohne C# und wird still übergangen (Bot-Test 05.12.2026;
# GODOT_BIN kann anderen GDScript-Projekten gehören, deshalb seit 07.12.2026 ohne Warnung).
godot_finden() {
  local name kandidat
  for name in GODOT_MONO_BIN GODOT_BIN GODOT; do
    kandidat="${!name:-}"
    [ -n "$kandidat" ] || continue
    case "$(basename "$kandidat")" in
      *mono*) ;;
      *) continue ;;
    esac
    if [ -x "$kandidat" ]; then echo "$kandidat"; return 0; fi
    echo "Warnung: $name zeigt auf eine fehlende Datei ($kandidat)" >&2
  done
  if command -v godot >/dev/null; then
    kandidat="$(readlink -f "$(command -v godot)")"
    case "$(basename "$kandidat")" in
      *mono*) echo "$kandidat"; return 0 ;;
      *) echo "Warnung: godot im PATH ist keine .NET-Fassung ($kandidat)" >&2 ;;
    esac
  fi
  echo "Godot .NET nicht gefunden: GODOT_MONO_BIN setzen oder tools/setup-cloud.sh ausführen" >&2
  return 1
}
