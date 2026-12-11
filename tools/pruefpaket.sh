#!/usr/bin/env bash
# Baut das Prüfpaket für externe KI-Gutachter als ZIP: Texte aus docs/pruefpaket, Bilder aus dem Transfer-Ordner.
# Aufruf: bash tools/pruefpaket.sh [TRANSFER-ORDNER] [ZIEL.zip]
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
TRANSFER="${1:-/mnt/project-files/transfer}"
ZIEL="${2:-$ROOT/pruefpaket.zip}"
TMP="$(mktemp -d)"; trap 'rm -rf "$TMP"' EXIT
P="$TMP/pruefpaket-zwei-am-steuer"; mkdir -p "$P/bilder"

# Zielname -> Quelle im Transfer-Ordner
while read -r name quelle; do
  [ -z "$name" ] && continue
  cp "$TRANSFER/$quelle" "$P/bilder/$name"
done <<'LISTE'
01_hud_strand.png hud-karten-1012/verkleinert_01_hud.png
02_kartenwahl.png hud-karten-1012/vergleich_03_karten_veto.png
03_boss_krabbe.png hud-karten-1012/verkleinert_04_boss.png
04_einsteiger_tipp.png hud-karten-1012/verkleinert_05_tipp.png
05_biom_strand.png grafik-0912/vergleich_strand.png
06_biom_camping.png grafik-0912/vergleich_camping.png
07_biom_garten.png grafik-0912/vergleich_garten.png
08_biom_hafen.png grafik-0912/vergleich_hafen.png
09_biom_vulkan.png grafik-0912/vergleich_vulkan.png
10_abschlussbosse.png bosse-0812/bosse-uebersicht.png
11_finalboss_kunde.png kunde-1012/kunde_posen.png
12_wagen_trophaeen.png wagen-0712/01_wagen_trophaeen_vorn.png
13_muellwagen.png wagen-modelle-0712/muellwagen.png
14_traktor.png wagen-modelle-0712/traktor.png
15_limousine.png wagen-modelle-0712/limousine.png
16_pizzaroller.png pizza-feuerwehr-0812/01_pizzaroller.png
17_feuerwehr.png pizza-feuerwehr-0812/02_feuerwehr.png
18_fahrschule.png fahrschule-0812/01_schild_links.png
19_bimmel.png bimmel-0712/01_bimmel_welle.png
20_nachtschicht.png schichten-1012/nachtschicht.png
21_zombiemeister.png zm-duell-0712/zombiemeister_210.png
22_duell.png zm-duell-0712/01_duell_02s.png
23_rennen_bruecke.png rennen-hoehe-1012/ThemePark_06_bruecke.png
24_rennen_rampe.png rennen-hoehe-1012/Promenade_06_ramp.png
25_hauptmenue.png testrunde-0712/02_hauptmenue.png
LISTE

D="$ROOT/docs/pruefpaket"
cp "$D"/0*.md "$D/README.md" "$P/"
{ for f in 00-PROMPT 01-SPIEL 02-STAND 03-BEWERTUNGSBOGEN 04-BILDER; do cat "$D/$f.md"; printf '\n\n---\n\n'; done; } > "$P/PRUEFPAKET-KOMPLETT.md"
rm -f "$ZIEL"
(cd "$TMP" && zip -qr "$ZIEL" pruefpaket-zwei-am-steuer)
echo "$ZIEL ($(du -h "$ZIEL" | cut -f1))"
