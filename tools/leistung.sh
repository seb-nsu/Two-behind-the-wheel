#!/usr/bin/env bash
# Leistungsmessung je Biom (Leistungsrunde 10.12.2026): --benchmark mit 300 Gegnern in jedem Biom, mit Fenster
# (nicht headless, sonst wird nichts gezeichnet). Ergebnis als Tabelle in leistung-<datum>.csv und auf der Konsole.
# Gegenstück für Windows: tools/leistung.ps1 (das ist die Messung, die zählt: echte Grafikkarte).
# In der Cloud zeichnet lavapipe in Software: Bildzeiten sind dort nur relativ vergleichbar, Zeichenaufrufe und
# Szenenzahlen stimmen aber.
#
#   bash tools/leistung.sh                 # alle fünf Biome
#   bash tools/leistung.sh garten vulkan   # nur einzelne
#   bash tools/leistung.sh hafen --gpu-index=1   # andere Grafikkarte (z. B. die im Prozessor), Reihenfolge wie Godot sie nennt
#   bash tools/leistung.sh hafen --effekte=alle [--sekunden=8] [--versuch=glow]   # Kosten einzelner Effekte (Grafikkarte)
# Alles mit -- geht an das Spiel weiter. Ohne VSync, sonst misst man nur die Bildwiederholrate; --vsync lässt ihn an.
set -uo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
source "$root/tools/godot-finden.sh"
GODOT_BIN="$(godot_finden)" || exit 1
biome=(); weiter=(); vsync=(--disable-vsync); karte=()
for a in "$@"; do
  case "$a" in --vsync) vsync=() ;; --gpu-index=*) karte=(--gpu-index "${a#*=}") ;; --*) weiter+=("$a") ;; *) biome+=("$a") ;; esac
done
[ ${#biome[@]} -eq 0 ] && biome=(strand camping garten hafen vulkan)
csv="$root/leistung-$(date +%Y-%m-%d_%H%M).csv"
vor=()
# Ohne Bildschirm (Cloud): virtueller X-Server und lavapipe.
if [ -z "${DISPLAY:-}" ] && command -v xvfb-run >/dev/null; then
  [ -f /opt/lavapipe/lvp_icd.json ] && export VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json
  vor=(xvfb-run -a -s "-screen 0 1280x720x24")
fi
for b in "${biome[@]}"; do
  echo ">> $b"
  ${vor[@]+"${vor[@]}"} "$GODOT_BIN" --path "$root/game" ${vsync[@]+"${vsync[@]}"} ${karte[@]+"${karte[@]}"} -- --benchmark "--biom=$b" "--csv=$csv" ${weiter[@]+"${weiter[@]}"} 2>&1 | grep -E "^(BENCHMARK|LEISTUNG)"
done
echo "Tabelle: $csv"
command -v column >/dev/null && column -s ';' -t "$csv"
