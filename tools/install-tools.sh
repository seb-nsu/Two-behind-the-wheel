#!/usr/bin/env bash
# Installiert die Hilfswerkzeuge des Projekts nach tools/bin/ (Linux, Cloud und CI).
# Gegenstück für Windows: tools/install-tools.ps1. Mehrfach ausführbar, lädt nur Fehlendes.
#
#   bash tools/install-tools.sh
#
# Derzeit: gltfpack (meshoptimizer) zum Verkleinern von Meshy-/Blockbench-Exporten.
# Phantom Camera liegt fertig unter game/addons/, gdUnit4Net kommt per NuGet beim Build.
set -euo pipefail

GLTFPACK_VERSION="${GLTFPACK_VERSION:-1.3}"

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
bin="$root/tools/bin"
mkdir -p "$bin"

have_version() { [ -x "$bin/gltfpack" ] && "$bin/gltfpack" -v 2>/dev/null | grep -q "gltfpack $GLTFPACK_VERSION"; }

if have_version; then
  echo ">> gltfpack $GLTFPACK_VERSION ist schon da"
else
  echo ">> gltfpack $GLTFPACK_VERSION herunterladen"
  tmp="$(mktemp -d)"
  curl -sSL --fail -o "$tmp/gltfpack.zip" \
    "https://github.com/zeux/meshoptimizer/releases/download/v${GLTFPACK_VERSION}/gltfpack-ubuntu.zip"
  unzip -q -o "$tmp/gltfpack.zip" -d "$tmp"
  install -m 755 "$tmp/gltfpack" "$bin/gltfpack"
  rm -rf "$tmp"
fi

echo ">> Fertig: $("$bin/gltfpack" -v 2>&1 | head -1)"
