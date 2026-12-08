#!/usr/bin/env bash
# Schriften für alle Sprachen neu schneiden (Plan 5.9): nach neuen Übersetzungen, wenn der Texte-Test fehlende Zeichen meldet.
# Holt Noto Sans CJK 2.004 (OFL) als Quelle nach tools/bin/noto (oder nimmt $SCHRIFT_QUELLE) und ruft tools/schriften.py auf.
# Gegenstück für Windows: tools/schriften.ps1. Braucht Python 3 mit fontTools (pip install fonttools).
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
quelle="${SCHRIFT_QUELLE:-$root/tools/bin/noto}"
mkdir -p "$quelle"

python3 -c "import fontTools" 2>/dev/null || pip install --quiet fonttools

if [ ! -f "$quelle/NotoSansCJK-Regular.ttc" ]; then
  echo ">> Noto Sans CJK 2.004 herunterladen"
  tmp="$(mktemp -d)"
  if curl -fsSL -o "$tmp/cjk.zip" "https://github.com/notofonts/noto-cjk/releases/download/Sans2.004/03_NotoSansCJK-OTC.zip"; then
    unzip -q -o "$tmp/cjk.zip" -d "$tmp"
    find "$tmp" -name "NotoSansCJK-Regular.ttc" -exec cp {} "$quelle/" \;
  else
    # Cloud ohne GitHub-Freigabe: dieselbe Version aus dem Ubuntu-Paket (fonts-noto-cjk 20230817 = Noto CJK 2.004).
    (cd "$tmp" && apt-get download fonts-noto-cjk >/dev/null 2>&1 && dpkg-deb -x fonts-noto-cjk_*.deb ex)
    cp "$tmp"/ex/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc "$quelle/"
  fi
  rm -rf "$tmp"
fi

python3 "$root/tools/schriften.py" --quelle "$quelle"
