#!/usr/bin/env python3
"""Vorschau der Pixel-Symbole aus game/src/UI/PixelIcons.cs als Bogen (PNG).

Aufruf: python3 tools/ui/pixel_icons.py [ziel.png]  (braucht Pillow)
Prüft nebenbei, dass jedes Symbol 12 Zeilen zu 12 Zeichen hat.
"""
import re
import sys
from pathlib import Path

from PIL import Image, ImageDraw

QUELLE = Path(__file__).resolve().parents[2] / "game/src/UI/PixelIcons.cs"
text = QUELLE.read_text(encoding="utf-8")
palette = {k: v for k, v in re.findall(r"\['(.)'\] = Color\.FromHtml\(\"(#[0-9a-f]{6})\"\)", text)}
block = text.split("ICONS-BEGIN")[1].split("ICONS-END")[0]
icons = {}
for name, body in re.findall(r'\["(\w+)"\] = new\[\]\s*\{(.*?)\},', block, re.S):
    icons[name] = re.findall(r'"([^"]*)"', body)

fehler = [f"{n}: {len(r)} Zeilen / {[len(x) for x in r]}" for n, r in icons.items() if len(r) != 12 or any(len(x) != 12 for x in r)]
for f in fehler:
    print("FEHLER", f)

S, PAD, COLS = 6, 8, 8
rows = (len(icons) + COLS - 1) // COLS
img = Image.new("RGB", (COLS * (12 * S + PAD * 2), rows * (12 * S + PAD * 2 + 12)), "#2a2440")
d = ImageDraw.Draw(img)
for i, (name, art) in enumerate(icons.items()):
    ox = (i % COLS) * (12 * S + PAD * 2) + PAD
    oy = (i // COLS) * (12 * S + PAD * 2 + 12) + PAD
    for y, row in enumerate(art):
        for x, ch in enumerate(row):
            if ch in palette:
                d.rectangle([ox + x * S, oy + y * S, ox + x * S + S - 1, oy + y * S + S - 1], fill=palette[ch])
    d.text((ox, oy + 12 * S + 2), name, fill="#ffffff")
ziel = sys.argv[1] if len(sys.argv) > 1 else "pixel_icons.png"
img.save(ziel)
print(f"{len(icons)} Symbole -> {ziel}")
sys.exit(1 if fehler else 0)
