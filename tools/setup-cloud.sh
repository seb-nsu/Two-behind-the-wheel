#!/usr/bin/env bash
# Setup-Skript für die Claude-Code-Cloud-Umgebung (Ubuntu 24.04).
# Installiert .NET 8 SDK und Godot .NET (headless nutzbar), optional die Export-Vorlagen.
# Die Godot-Version steht nur in .godot-version (z. B. "4.7.2-stable-mono"), wie in projekte/_vorlage-dotnet
# der Spiele-Basis; GODOT_VERSION=4.7.2 überschreibt sie.
# In den Umgebungs-Einstellungen als Setup-Skript eintragen oder manuell ausführen:
#   bash tools/setup-cloud.sh            # Engine + SDK
#   WITH_TEMPLATES=1 bash tools/setup-cloud.sh   # zusätzlich Export-Vorlagen (~1,2 GB Download)
# Benötigte Netzwerkfreigaben: Ubuntu-Paketquellen, github.com + objects.githubusercontent.com, api.nuget.org.
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."
KENNUNG="$(tr -d '[:space:]' < .godot-version 2>/dev/null || echo "4.7.2-stable-mono")"
GODOT_VERSION="${GODOT_VERSION:-${KENNUNG%%-*}}"
GODOT_DIR="/opt/Godot_v${GODOT_VERSION}-stable_mono_linux_x86_64"
GODOT_BIN="${GODOT_DIR}/Godot_v${GODOT_VERSION}-stable_mono_linux.x86_64"

SUDO=""
if [ "$(id -u)" -ne 0 ]; then SUDO="sudo"; fi

if ! command -v dotnet >/dev/null 2>&1; then
  echo ">> .NET 8 SDK installieren (Ubuntu-Paket)"
  $SUDO apt-get update -qq
  $SUDO apt-get install -y -qq dotnet-sdk-8.0 unzip
fi
if ! command -v ffmpeg >/dev/null 2>&1; then
  echo ">> FFmpeg installieren"
  $SUDO apt-get install -y -qq ffmpeg || echo "   (FFmpeg übersprungen, erst ab Phase 2 nötig)"
fi

if [ ! -x "$GODOT_BIN" ]; then
  echo ">> Godot ${GODOT_VERSION} .NET herunterladen"
  tmp="$(mktemp -d)"
  curl -sSL -o "$tmp/godot.zip" \
    "https://github.com/godotengine/godot/releases/download/${GODOT_VERSION}-stable/Godot_v${GODOT_VERSION}-stable_mono_linux_x86_64.zip"
  $SUDO unzip -q -o "$tmp/godot.zip" -d /opt
  rm -rf "$tmp"
fi
$SUDO ln -sf "$GODOT_BIN" /usr/local/bin/godot

if [ "${WITH_TEMPLATES:-0}" = "1" ]; then
  dest="$HOME/.local/share/godot/export_templates/${GODOT_VERSION}.stable.mono"
  if [ ! -f "$dest/version.txt" ]; then
    echo ">> Export-Vorlagen herunterladen (Desktop-Plattformen)"
    tmp="$(mktemp -d)"
    curl -sSL -o "$tmp/tpl.tpz" \
      "https://github.com/godotengine/godot/releases/download/${GODOT_VERSION}-stable/Godot_v${GODOT_VERSION}-stable_mono_export_templates.tpz"
    unzip -q "$tmp/tpl.tpz" -d "$tmp"
    mkdir -p "$dest"
    mv "$tmp"/templates/version.txt "$tmp"/templates/linux_*x86_64 "$tmp"/templates/windows_*x86_64*.exe "$dest/"
    rm -rf "$tmp"
  fi
fi

# Projekt-Werkzeuge (gltfpack) nach tools/bin/
bash tools/install-tools.sh

echo ">> Fertig: $(dotnet --version) / $(godot --version 2>/dev/null | tail -1)"
