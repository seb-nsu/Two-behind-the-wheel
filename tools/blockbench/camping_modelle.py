#!/usr/bin/env python3
"""
Campingplatz-Modelle (07.12.2026, Überarbeitung von Biom 2 nach dem Vorbild des Strands) als Blockbench-Dateien und glb,
gleiche Technik wie strand_modelle.py: eine Textur (32-Farben-Palette), ein Palettenpixel je Fläche, 16 Einheiten =
1 Meter, Boden bei y = 0. Wohnwagen liegen längs der X-Achse (Deichsel bei +X, Tür bei -Z), Zelte und Dixi-Klo haben
den Eingang bei -Z.

Aufruf:  python3 tools/blockbench/camping_modelle.py [ausgabeordner] [--glb=game/assets/modelle]
Danach in Blockbench öffnen, prüfen, nacharbeiten und als glTF exportieren (docs/WERKZEUGE.md).
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from gegner_blockouts import (ROOT, cube, sym, model, glb, TINTE, SCHATTEN, ASPHALT, BETON, SAHNE, SCHOKO, HOLZ, WAFFEL,
                              ERDBEERE, ERDBEERE_D, GOLD, SIGNAL)

BLAU, HELLBLAU, DUNKELGRUEN, GRUEN, HELLGRUEN, GLAS, BRAUN = "3f6fe0", "9fc2ff", "2f5d2e", "6fae3a", "b8e07a", "6cc4f0", "b5762a"
NACHT, HELLGRAU = "23306e", "e3dfe8"


def caravan(burnt=False):
    """Klassischer Wohnwagen (6 x 2,4 m): Kasten mit Zierstreifen, Fenster, Tür, Dachluke, Räder, Deichsel mit Gasflasche."""
    body = SCHATTEN if burnt else SAHNE
    stripe = SCHOKO if burnt else BLAU
    glass = TINTE if burnt else GLAS
    c = [
        cube("kasten", body, [-46, 8, -19], [44, 40, 19]),
        cube("dach", body if not burnt else TINTE, [-45, 40, -18], [43, 42, 18]),
        cube("bug", body, [44, 10, -17], [47, 36, 17]),
        cube("heck", body, [-48, 10, -17], [-46, 38, 17]),
        cube("streifen", stripe, [-46.3, 20, -19.3], [47.3, 23, 19.3]),
        cube("streifen_fein", stripe, [-46.3, 25, -19.3], [47.3, 26, 19.3]),
        cube("fenster_vl", glass, [-38, 27, -19.5], [-18, 36, -19]),
        cube("fenster_vr", glass, [16, 27, -19.5], [36, 36, -19]),
        cube("fenster_hl", glass, [-30, 27, 19], [-6, 36, 19.5]),
        cube("fenster_bug", glass, [47, 26, -12], [47.5, 34, 12]),
        cube("tuer", BETON if not burnt else TINTE, [-6, 9, -19.6], [6, 37, -19]),
        cube("griff", ASPHALT, [3, 21, -20], [5, 22, -19.6]),
        cube("luke", HELLGRAU if not burnt else ASPHALT, [-10, 42, -8], [10, 45, 8]),
        *sym(cube("rad_r", TINTE, [-6, 0, 17], [6, 12, 21])),
        *sym(cube("felge_r", ASPHALT if burnt else BETON, [-3, 3, 20.5], [3, 9, 21.5])),
        cube("deichsel_l", ASPHALT, [47, 6, -12], [64, 8, -9]),
        cube("deichsel_r", ASPHALT, [47, 6, 9], [64, 8, 12]),
        cube("deichsel_spitze", ASPHALT, [60, 6, -3], [66, 9, 3]),
        cube("stuetzrad", TINTE, [60, 0, -2], [63, 6, 2]),
        *sym(cube("stuetze_hr", ASPHALT, [-44, 0, 15], [-42, 8, 17]), cube("stuetze_vr", ASPHALT, [40, 0, 15], [42, 8, 17])),
    ]
    if burnt:
        # Rost, Ruß und ein eingebrochenes Dach statt Gasflasche und Markise.
        c += [
            cube("rost1", BRAUN, [-30, 12, -19.4], [-14, 20, -19.1]),
            cube("rost2", SIGNAL, [20, 30, 19.1], [30, 38, 19.4]),
            cube("russ", TINTE, [-46.4, 28, -10], [-46, 40, 10]),
            cube("loch", TINTE, [-28, 41, -12], [4, 42.5, 10]),
            cube("trumm", ASPHALT, [-22, 42, -6], [-8, 46, 4]),
        ]
    else:
        c += [
            cube("gasflasche", BETON, [50, 8, -4], [56, 20, 4]),
            cube("gas_ventil", ERDBEERE, [52, 20, -2], [54, 22, 2]),
            cube("markise", BLAU, [-40, 38, -26], [36, 40, -19]),
            cube("markise_kante", SAHNE, [-40, 36, -26.5], [36, 38, -25.5]),
            cube("trittstufe", ASPHALT, [-7, 4, -24], [7, 6, -19]),
        ]
    return c


def tent(main, dark):
    """Firstzelt (2,6 x 1,6 m): gestufte Dachflächen, dunkler Eingang bei -Z, Firststange, Heringe."""
    c = []
    for k in range(6):
        w = 20 - k * 3.4
        c.append(cube(f"plane{k}", main if k < 5 else dark, [-w, k * 4.2, -20], [w, k * 4.2 + 4.2, 20]))
    c += [
        cube("first", dark, [-1.5, 25, -21], [1.5, 26.5, 21]),
        cube("eingang", TINTE, [-6, 0, -20.4], [6, 13, -20]),
        cube("eingang_spitze", TINTE, [-3, 13, -20.4], [3, 18, -20]),
        cube("klappe", dark, [6, 0, -21], [9, 15, -20.2]),
        *sym(cube("hering_vr", HELLGRAU, [21, 0, -21], [23, 2, -19]), cube("hering_hr", HELLGRAU, [21, 0, 19], [23, 2, 21])),
        cube("stange_v", ASPHALT, [-0.5, 0, -21.5], [0.5, 26, -20.5]),
    ]
    return c


def toilet():
    """Dixi-Klo (1,4 x 2,4 m): blaue Kabine, weißes Dach mit Überstand, Tür mit Lüftungsschlitz und Belegt-Anzeige."""
    return [
        cube("kabine", BLAU, [-11, 0, -11], [11, 37, 11]),
        cube("sockel", NACHT, [-11.5, 0, -11.5], [11.5, 2, 11.5]),
        cube("dach", SAHNE, [-12, 37, -12], [12, 40, 12]),
        cube("dach_kuppe", HELLGRAU, [-8, 40, -8], [8, 41.5, 8]),
        cube("tuer", HELLBLAU, [-8, 2, -11.5], [8, 34, -11]),
        cube("schlitz", NACHT, [-5, 29, -11.8], [5, 31, -11.5]),
        cube("anzeige", ERDBEERE, [3, 20, -11.8], [6, 22, -11.5]),
        cube("griff", SAHNE, [-6, 16, -12], [-5, 20, -11.5]),
        cube("rohr", NACHT, [8, 37, 6], [10, 46, 8]),
    ]


def fir():
    """Tanne (ca. 8 m): Stamm und vier gestufte Nadel-Etagen, Spitze."""
    c = [cube("stamm", SCHOKO, [-3, 0, -3], [3, 32, 3])]
    for k, (w, y, col) in enumerate(((34, 18, DUNKELGRUEN), (27, 44, GRUEN), (20, 68, DUNKELGRUEN), (13, 90, GRUEN))):
        c.append(cube(f"etage{k}", col, [-w, y, -w], [w, y + 14, w]))
        c.append(cube(f"etage{k}_rand", DUNKELGRUEN if col == GRUEN else GRUEN, [-w + 4, y + 14, -w + 4], [w - 4, y + 18, w - 4]))
    c.append(cube("spitze", DUNKELGRUEN, [-4, 108, -4], [4, 126, 4]))
    return c


MODELS = {
    "camping_wohnwagen": caravan(),
    "camping_wohnwagen_ausgebrannt": caravan(burnt=True),
    "camping_zelt_orange": tent(SIGNAL, GOLD),
    "camping_zelt_gruen": tent(GRUEN, DUNKELGRUEN),
    "camping_zelt_rot": tent(ERDBEERE, ERDBEERE_D),
    "camping_zelt_blau": tent(BLAU, NACHT),
    "camping_dixi": toilet(),
    "camping_tanne": fir(),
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
