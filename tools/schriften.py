#!/usr/bin/env python3
"""Schriften für alle Sprachen bauen (Umsetzungsplan 5.9).

Lateinisch, Griechisch und Kyrillisch deckt Noto Sans ab (ganz übernommen). Für Chinesisch (vereinfacht) und
Japanisch wird aus Noto Sans CJK genau die Zeichenmenge geschnitten, die in game/locale/*.csv vorkommt (dazu Sonderzeichen
aus Zeichenketten in game/src wie ▶ ✓ und Pfeile), dazu Kana,
CJK-Satzzeichen und Vollbreiten-Formen. Eine Schrift reicht für beide Sprachen: Die japanischen Zeichenformen
stecken als OpenType-Merkmal „locl“ in derselben Datei, Godot wählt sie über die Sprache des Textes.

Aufruf (besorgt die Quelle selbst: tools/schriften.sh bzw. tools/schriften.ps1):
    python3 tools/schriften.py --quelle <ordner mit NotoSansCJK-<Schnitt>.ttc, optional NotoSans-<Schnitt>.ttf>
Ohne NotoSans-<Schnitt>.ttf in der Quelle bleibt die Datei im Repo, wie sie ist. Nach jeder neuen Übersetzung
erneut ausführen; der Texte-Test (--texte-test) meldet fehlende Zeichen.
"""
import argparse
import csv
import glob
import os
import re
import shutil
import sys

from fontTools import subset
from fontTools.ttLib import TTCollection, TTFont

WURZEL = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ZIEL = os.path.join(WURZEL, "game", "assets", "schriften")
# Gesicht im TTC: 0 JP, 1 KR, 2 SC, 3 TC, 4 HK. SC als Grundform, JP-Formen über locl.
CJK_GESICHT = 2


def zeichen_aus_texten():
    zeichen = set()
    for pfad in glob.glob(os.path.join(WURZEL, "game", "locale", "*.csv")):
        with open(pfad, encoding="utf-8", newline="") as f:
            zeilen = list(csv.reader(f))
        kopf = zeilen[0]
        spalten = [i for i, k in enumerate(kopf) if i > 0 and not k.startswith("_")]
        for z in zeilen[1:]:
            for i in spalten:
                if i < len(z):
                    zeichen.update(z[i])
    return zeichen


def zeichen_aus_code():
    """Sonderzeichen aus Zeichenketten im Code (▶ ◀ ✓ ★ Pfeile …): Menümarken und HUD-Symbole stehen nicht in den CSVs."""
    zeichen = set()
    for pfad in glob.glob(os.path.join(WURZEL, "game", "src", "**", "*.cs"), recursive=True):
        with open(pfad, encoding="utf-8") as f:
            for zeile in f:
                if zeile.lstrip().startswith("//"):
                    continue
                for lit in re.findall(r'"((?:[^"\\]|\\.)*)"', zeile):
                    zeichen.update(c for c in lit if ord(c) > 0x7F and not c.isalpha())
    return zeichen


def ist_cjk(c):
    o = ord(c)
    return (0x2E80 <= o <= 0x9FFF or 0xF900 <= o <= 0xFAFF or 0xFF00 <= o <= 0xFFEF
            or 0x3000 <= o <= 0x30FF or 0x20000 <= o <= 0x2FFFF)


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--quelle", required=True, help="Ordner mit den vollständigen Noto-Schriften")
    p.add_argument("--schnitt", default="Regular", help="Regular oder Bold")
    a = p.parse_args()

    latein = os.path.join(a.quelle, f"NotoSans-{a.schnitt}.ttf")
    cjk = os.path.join(a.quelle, f"NotoSansCJK-{a.schnitt}.ttc")
    if not os.path.isfile(cjk):
        sys.exit(f"Quelle fehlt: {cjk}")
    os.makedirs(ZIEL, exist_ok=True)

    if os.path.isfile(latein):
        shutil.copyfile(latein, os.path.join(ZIEL, "NotoSans.ttf"))
    latein_cmap = TTFont(os.path.join(ZIEL, "NotoSans.ttf")).getBestCmap()

    zeichen = zeichen_aus_texten() | zeichen_aus_code()
    feste = set(chr(c) for r in ((0x20, 0x7E), (0x3000, 0x303F), (0x3040, 0x30FF), (0xFF01, 0xFF5E)) for c in range(r[0], r[1] + 1))
    # Alles, was Noto Sans nicht hat (CJK, aber auch ♪ oder −), kommt aus der CJK-Schrift.
    cjk_zeichen = {c for c in zeichen if not c.isspace() and (ist_cjk(c) or ord(c) not in latein_cmap)} | feste

    font = TTCollection(cjk).fonts[CJK_GESICHT]
    optionen = subset.Options()
    optionen.layout_features = ["*"]  # locl (JP-Formen), vert, Kerning
    optionen.name_IDs = ["*"]
    optionen.name_languages = ["*"]
    optionen.notdef_outline = True
    optionen.hinting = False
    s = subset.Subsetter(optionen)
    s.populate(unicodes=[ord(c) for c in cjk_zeichen])
    s.subset(font)
    font.recalcTimestamp = False  # gleiche Eingabe, gleiche Datei: kein Git-Rauschen
    font.save(os.path.join(ZIEL, "NotoSansCJK-Teilmenge.otf"))
    cjk_cmap = font.getBestCmap()

    fehlen = sorted(c for c in zeichen if not c.isspace() and ord(c) not in latein_cmap and ord(c) not in cjk_cmap)
    groesse = os.path.getsize(os.path.join(ZIEL, "NotoSansCJK-Teilmenge.otf")) // 1024
    print(f"CJK-Teilmenge: {len(cjk_zeichen)} Zeichen, {groesse} KB")
    if fehlen:
        print("Keine Schrift für: " + " ".join(f"{c} (U+{ord(c):04X})" for c in fehlen))
        sys.exit(1)


if __name__ == "__main__":
    main()
