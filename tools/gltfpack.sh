#!/usr/bin/env bash
# Meshy-/Blockbench-Export für Godot verkleinern (gltfpack, meshoptimizer).
# Gegenstück für Windows: tools/gltfpack.ps1 (gleiche Bedienung).
#
#   bash tools/gltfpack.sh <eingabe.glb|ordner> <ausgabe.glb|ordner> [gltfpack-Optionen]
#
# Beispiele:
#   bash tools/gltfpack.sh art/meshy/eiswagen.glb game/assets/models/eiswagen.glb
#   bash tools/gltfpack.sh art/meshy/eiswagen.glb game/assets/models/eiswagen.glb -si 0.3    # auf 30 % der Dreiecke
#   bash tools/gltfpack.sh art/meshy/ game/assets/models/ -si 0.5 -tw -tl 512              # ganzer Ordner, WebP, max. 512 px
#
# Immer gesetzt: -noq. Godot 4.7 kann KHR_mesh_quantization nicht importieren (geprüft 04.12.2026),
# deshalb bleiben die Vertex-Daten in float. Ebenso kein -c/-cc (EXT_meshopt_compression kennt Godot auch nicht).
# Getestet in Godot 4.7.2: -si, -tw (WebP), -tc (KTX2/BasisU), -tl, Animationen bleiben erhalten.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
gp="$root/tools/bin/gltfpack"
[ -x "$gp" ] || bash "$root/tools/install-tools.sh" >/dev/null

if [ $# -lt 2 ]; then
  sed -n '2,12p' "$0" | sed 's/^# \{0,1\}//'
  exit 1
fi
in="$1"; out="$2"; shift 2
for a in "$@"; do
  case "$a" in
    -c|-cc|-cz) echo "Fehler: $a erzeugt EXT_meshopt_compression, das Godot nicht lesen kann." >&2; exit 1 ;;
  esac
done

pack() {
  local src="$1" dst="$2"
  mkdir -p "$(dirname "$dst")"
  "$gp" -i "$src" -o "$dst" -noq "${@:3}"
  local a b; a=$(stat -c %s "$src"); b=$(stat -c %s "$dst")
  echo "$(basename "$src"): $((a / 1024)) KB -> $((b / 1024)) KB"
}

if [ -d "$in" ]; then
  shopt -s nullglob nocaseglob
  files=("$in"/*.glb "$in"/*.gltf)
  [ ${#files[@]} -gt 0 ] || { echo "Keine .glb/.gltf in $in" >&2; exit 1; }
  for f in "${files[@]}"; do
    name="$(basename "${f%.*}").glb"
    pack "$f" "$out/$name" "$@"
  done
else
  pack "$in" "$out" "$@"
fi
