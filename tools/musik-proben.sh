#!/usr/bin/env bash
# ACE-Step-Proben als Platzhalter-Musik ins Spiel kopieren (Aufgabe 3.14). Gegenstück zu tools/musik-proben.ps1.
#
#   bash tools/musik-proben.sh <quellordner>
#
# Ziel: game/audio/music/<track-id>.ogg (nicht im Repo, siehe game/audio/music/.gitignore).
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
src="${1:-${SPIELE_BASIS:-}/assets/two-behind-the-wheel/generiert/ace-step}"
dst="$root/game/audio/music"
mkdir -p "$dst"
n=0
for paar in probe_menu_titel:menu_titel probe_b1_strand_stufe1:b1_strand_stufe1 probe_boss_krabbe:boss_krabbe; do
  von="$src/${paar%%:*}.ogg"; nach="$dst/${paar##*:}.ogg"
  if [ ! -f "$von" ]; then echo "fehlt: $von"; continue; fi
  if [ -f "$nach" ] && ! cmp -s "$von" "$nach"; then echo "bleibt (eigenes Stück): $nach"; continue; fi
  cp "$von" "$nach"; echo "kopiert: ${paar%%:*} -> ${paar##*:}.ogg"; n=$((n+1))
done
echo "$n Probe(n) in $dst."
