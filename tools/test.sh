#!/usr/bin/env bash
# Alle Tests: Core-Tests (xUnit, ohne Godot) und Godot-Tests (gdUnit4Net, game/test/).
# Gegenstück für Windows: tools/test.ps1.
#
#   bash tools/test.sh            # beides
#   bash tools/test.sh core       # nur Core-Tests
#   bash tools/test.sh godot      # nur Godot-Tests
#
# Godot wird über GODOT_BIN gefunden, sonst über "godot" im PATH (setup-cloud.sh legt den Link an).
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
what="${1:-alle}"

if [ "$what" = "alle" ] || [ "$what" = "core" ]; then
  echo ">> Core-Tests"
  dotnet test "$root/tests/ZweiAmSteuer.Core.Tests"
fi

if [ "$what" = "alle" ] || [ "$what" = "godot" ]; then
  if [ -z "${GODOT_BIN:-}" ]; then
    command -v godot >/dev/null || { echo "Godot nicht gefunden: GODOT_BIN setzen oder tools/setup-cloud.sh ausführen" >&2; exit 1; }
    GODOT_BIN="$(readlink -f "$(command -v godot)")"
  fi
  export GODOT_BIN
  echo ">> Godot-Tests mit $GODOT_BIN"
  # Ohne Import kennt Godot die Addon-Klassen (Phantom Camera) bei einem frischen Klon noch nicht
  [ -d "$root/game/.godot" ] || "$GODOT_BIN" --headless --path "$root/game" --import >/dev/null 2>&1 || true
  dotnet build "$root/game/ZweiAmSteuer.csproj" -c Debug
  dotnet test "$root/game/ZweiAmSteuer.csproj" --no-build --settings "$root/game/.runsettings"
fi
