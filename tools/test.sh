#!/usr/bin/env bash
# Alle Tests: Core-Tests (xUnit, ohne Godot) und Godot-Tests (gdUnit4Net, game/test/).
# Gegenstück für Windows: tools/test.ps1.
#
#   bash tools/test.sh            # beides
#   bash tools/test.sh core       # nur Core-Tests
#   bash tools/test.sh godot      # nur Godot-Tests
#   bash tools/test.sh spiel      # nur Headless-Spieltests (tools/spieltests.sh)
#   bash tools/test.sh komplett   # alles wie in der CI: Core, Godot, Spieltests
#
# Godot findet tools/godot-finden.sh: GODOT_BIN, GODOT oder "godot" im PATH (setup-cloud.sh legt den Link an).
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
what="${1:-alle}"
case "$what" in
  alle|komplett|core|godot|spiel) ;;
  *) echo "Unbekannte Auswahl: $what (alle, komplett, core, godot, spiel)" >&2; exit 1 ;;
esac

if [[ "$what" =~ ^(alle|komplett|core)$ ]]; then
  echo ">> Core-Tests"
  dotnet test "$root/tests/ZweiAmSteuer.Core.Tests"
fi

if [[ "$what" =~ ^(alle|komplett|godot)$ ]]; then
  source "$root/tools/godot-finden.sh"
  GODOT_BIN="$(godot_finden)"
  export GODOT_BIN
  echo ">> Godot-Tests mit $GODOT_BIN"
  # Ohne Import kennt Godot die Addon-Klassen bei einem frischen Klon noch nicht
  [ -d "$root/game/.godot" ] || "$GODOT_BIN" --headless --path "$root/game" --import >/dev/null 2>&1 || true
  dotnet build "$root/game/ZweiAmSteuer.csproj" -c Debug
  status=0
  dotnet test "$root/game/ZweiAmSteuer.csproj" --no-build --settings "$root/game/.runsettings" || status=$?
  # Den Ordner legt der Test-Adapter bei jedem Lauf an; liegt er noch, meldet das Spiel im Debug-Build einen Ladefehler
  # (wie test.ps1 und die CI).
  rm -rf "$root"/game/gdunit4_testadapter*
  [ "$status" -eq 0 ] || exit "$status"
fi

if [[ "$what" =~ ^(komplett|spiel)$ ]]; then
  # Braucht den Debug-Build von oben (bei "spiel" allein: einmal "dotnet build game/ZweiAmSteuer.sln").
  bash "$root/tools/spieltests.sh"
fi
