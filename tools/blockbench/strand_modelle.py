#!/usr/bin/env python3
"""
Strand-Modelle (06.12.2026, nach Sebastians Testlauf) als Blockbench-Dateien und glb, gleiche Technik wie
gegner_blockouts.py: eine Textur (32-Farben-Palette), ein Palettenpixel je Fläche, 16 Einheiten = 1 Meter,
Boden bei y = 0, Vorderseite nach -Z (im Spiel zum Meer gedreht).

Aufruf:  python3 tools/blockbench/strand_modelle.py [ausgabeordner] [--glb=game/assets/modelle]
Danach in Blockbench öffnen, prüfen, nacharbeiten und als glTF exportieren (docs/WERKZEUGE.md).
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from gegner_blockouts import (ROOT, cube, sym, model, glb, TINTE, SCHATTEN, BETON, SAHNE, SCHOKO, HOLZ, WAFFEL, SAND,
                              HELLSAND, ERDBEERE, ERDBEERE_D, MEER, GOLD, SIGNAL)

BLAU, HELLBLAU, DUNKELGRUEN, GRUEN, HELLGRUEN, GLAS, BRAUN = "3f6fe0", "9fc2ff", "2f5d2e", "6fae3a", "b8e07a", "6cc4f0", "b5762a"


def tower():
    """Schwimmmeister-Turm: vier Beine, rote Kabine mit Fenster zum Meer, weißes Dach, Leiter, Fahne, Rettungsring."""
    c = [
        *sym(cube("bein_vr", SAHNE, [16, 0, -19], [19, 48, -16]), cube("bein_hr", SAHNE, [16, 0, 16], [19, 48, 19])),
        *sym(cube("strebe_r", SAHNE, [16.5, 20, -16], [18.5, 22, 16])),
        cube("strebe_v", SAHNE, [-16, 20, -18.5], [16, 22, -16.5]),
        cube("boden", HOLZ, [-21, 46, -21], [21, 49, 21]),
        cube("kabine", ERDBEERE, [-20, 49, -18], [20, 73, 20]),
        cube("streifen", SAHNE, [-20.2, 58, -18.2], [20.2, 61, 20.2]),
        cube("fenster", GLAS, [-14, 62, -18.6], [14, 71, -18]),
        cube("rahmen", SAHNE, [-15, 61, -18.8], [15, 62, -18]),
        cube("dach", SAHNE, [-26, 73, -26], [26, 76, 26]),
        cube("dach_kante", ERDBEERE_D, [-26.5, 72, -26.5], [26.5, 73, 26.5]),
        cube("leiter_l", HOLZ, [-7, 0, -34], [-5, 48, -32]),
        cube("leiter_r", HOLZ, [5, 0, -34], [7, 48, -32]),
        *[cube(f"sprosse{k}", HOLZ, [-5, 4 + k * 8, -34], [5, 6 + k * 8, -32]) for k in range(6)],
        cube("mast", SAHNE, [-21, 76, 17], [-19, 118, 19]),
        cube("fahne", ERDBEERE, [-19, 104, 18], [-1, 116, 18.8]),
        cube("fahne_streifen", GOLD, [-19, 108, 17.9], [-1, 111, 18.9]),
        cube("ring_o", SIGNAL, [21, 60, -8], [22, 62, 8]),
        cube("ring_u", SIGNAL, [21, 48, -8], [22, 50, 8]),
        cube("ring_v", SIGNAL, [21, 50, -8], [22, 60, -6]),
        cube("ring_h", SIGNAL, [21, 50, 6], [22, 60, 8]),
        cube("schild", SAHNE, [-10, 38, -20], [10, 45, -19]),
        cube("kreuz_h", ERDBEERE, [-4, 41, -20.5], [4, 42.5, -20]),
        cube("kreuz_v", ERDBEERE, [-0.75, 39, -20.5], [0.75, 44.5, -20]),
    ]
    return c


def basket():
    """Strandkorb: Korb-Sitzkasten, blau-weiß gestreiftes Polster, gewölbte Haube, Fußstützen."""
    c = [
        cube("sockel", WAFFEL, [-13, 0, -9], [13, 16, 10]),
        cube("sockel_kante", HOLZ, [-13.5, 15, -9.5], [13.5, 17, 10.5]),
        cube("sitz", BLAU, [-11, 17, -8], [11, 19, 8]),
        cube("ruecken", WAFFEL, [-13, 17, 6], [13, 42, 11]),
        *sym(cube("wange_r", WAFFEL, [11, 17, -6], [13.5, 40, 10])),
        cube("haube", WAFFEL, [-13.5, 40, -8], [13.5, 45, 11]),
        *[cube(f"haube_streifen{k}", BLAU if k % 2 == 0 else SAHNE, [-13.5 + k * 5.4, 45, -8], [-8.1 + k * 5.4, 46.5, 11]) for k in range(5)],
        cube("haube_vorn", WAFFEL, [-13.5, 37, -10], [13.5, 41, -6]),
        *[cube(f"polster{k}", BLAU if k % 2 == 0 else SAHNE, [-11 + k * 4.4, 19, 5.5], [-6.6 + k * 4.4, 40, 6]) for k in range(5)],
        cube("polster_dach", BLAU, [-11, 39, -6], [11, 40, 6]),
        *sym(cube("armlehne_r", HOLZ, [9, 24, -8], [13, 26, 6])),
        cube("fussstuetze", HOLZ, [-10, 4, -15], [10, 6, -9]),
        cube("nummer", SAHNE, [-3, 30, 11], [3, 36, 11.5]),
    ]
    return c


def palm():
    """Palme: leicht schräger Stamm aus versetzten Ringen, Kreuzkrone mit hängenden Wedeln, Kokosnüsse."""
    c = []
    x = 0.0
    for k in range(13):
        w = 4.5 - k * 0.12
        col = HOLZ if k % 2 == 0 else BRAUN
        c.append(cube(f"stamm{k}", col, [x - w, k * 8, -w], [x + w, k * 8 + 8, w]))
        x += 0.6
    top = 104
    tx = x
    for name, d in (("w_o", (1, 0)), ("w_w", (-1, 0)), ("w_n", (0, -1)), ("w_s", (0, 1))):
        dx, dz = d
        if dx:
            c.append(cube(name, GRUEN, [tx + min(0, dx * 30), top, -3], [tx + max(0, dx * 30), top + 2, 3]))
            c.append(cube(name + "_spitze", DUNKELGRUEN, [tx + dx * 30 - (2 if dx > 0 else -2) - 6 * (dx < 0) + 0, top - 6, -2.5], [tx + dx * 30 + 6 * (dx > 0) - 2 * (dx > 0) + 2 * (dx < 0), top, 2.5]))
        else:
            c.append(cube(name, GRUEN, [tx - 3, top, min(0, dz * 30)], [tx + 3, top + 2, max(0, dz * 30)]))
            c.append(cube(name + "_spitze", DUNKELGRUEN, [tx - 2.5, top - 6, dz * 30 - (4 if dz > 0 else 0)], [tx + 2.5, top, dz * 30 + (0 if dz > 0 else 4)]))
    for name, (a, b) in (("w_no", (1, -1)), ("w_sw", (-1, 1)), ("w_nw", (-1, -1)), ("w_so", (1, 1))):
        c.append(cube(name, HELLGRUEN, [tx + min(0, a * 20), top + 2, min(0, b * 20)], [tx + max(0, a * 20), top + 3, max(0, b * 20)]))
    c.append(cube("herz", DUNKELGRUEN, [tx - 4, top - 1, -4], [tx + 4, top + 5, 4]))
    for k, (a, b) in enumerate(((3, 3), (-4, 2), (1, -4))):
        c.append(cube(f"nuss{k}", SCHOKO, [tx + a - 2, top - 6, b - 2], [tx + a + 2, top - 2, b + 2]))
    return c


def beach_bar():
    """Strandbar: Theke mit Brettern, vier Pfosten, dreistufiges Strohdach, Schild, Hocker vor der Theke (-Z)."""
    c = [
        cube("theke", HOLZ, [-64, 0, -20], [64, 18, 20]),
        cube("theke_platte", BRAUN, [-66, 18, -22], [66, 20, 22]),
        *[cube(f"brett{k}", WAFFEL, [-64 + k * 16, 2, -20.5], [-56 + k * 16, 16, -20]) for k in range(8)],
        *sym(cube("pfosten_vr", HOLZ, [58, 0, -38], [62, 58, -34]), cube("pfosten_hr", HOLZ, [58, 0, 34], [62, 58, 38])),
        cube("dach1", SAND, [-80, 58, -50], [80, 64, 50]),
        cube("dach1_rand", BRAUN, [-82, 56, -52], [82, 58, 52]),
        cube("dach2", HELLSAND, [-60, 64, -36], [60, 70, 36]),
        cube("dach3", SAND, [-36, 70, -20], [36, 76, 20]),
        cube("dach4", BRAUN, [-14, 76, -6], [14, 80, 6]),
        cube("schild", SAHNE, [-34, 44, -36.5], [34, 54, -35]),
        cube("schild_band", ERDBEERE, [-34, 47, -37], [34, 50, -36.5]),
        cube("regal", HOLZ, [-50, 26, 26], [50, 28, 30]),
        *[cube(f"flasche{k}", (GLAS, GOLD, ERDBEERE, MEER)[k % 4], [-46 + k * 9, 28, 27], [-43 + k * 9, 36, 29]) for k in range(11)],
        *[cube(f"hocker{k}", ERDBEERE if k % 2 else SAHNE, [-50 + k * 25 - 5, 0, -34], [-50 + k * 25 + 5, 12, -26]) for k in range(5)],
    ]
    return c


MODELS = {
    "strand_rettungsturm": tower(),
    "strand_strandkorb": basket(),
    "strand_palme": palm(),
    "strand_strandbar": beach_bar(),
}


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    glb_dir = next((Path(a[6:]) for a in sys.argv[1:] if a.startswith("--glb=")), None)
    out = Path(args[0]) if args else ROOT / "art" / "blockbench"
    out.mkdir(parents=True, exist_ok=True)
    for name, cubes in MODELS.items():
        (out / f"{name}.bbmodel").write_text(json.dumps(model(name, cubes), ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
        if glb_dir:
            glb_dir.mkdir(parents=True, exist_ok=True)
            (glb_dir / f"{name}.glb").write_bytes(glb(cubes))
        print(f"{name}: {len(cubes)} Würfel, {len(cubes) * 12} Dreiecke")


if __name__ == "__main__":
    main()
