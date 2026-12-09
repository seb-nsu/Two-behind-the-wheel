#!/usr/bin/env python3
"""
Strand-Requisiten (Grafikplan Schritt 3, 09.12.2026): die Teile, die am Strand noch Greybox-Grundkörper waren
(Sonnenschirme, Liegen, Buden, Bänke, Sandburg, Boote, Beachflags, Pavillons, Kühlbox, Wasserball, Laternen,
Mülleimer, Poller). Gleiche Technik wie strand_modelle.py: eine Textur (32-Farben-Palette), ein Palettenpixel je
Fläche, 16 Einheiten = 1 Meter, Boden bei y = 0, Vorderseite nach -Z. Die Größen folgen den Kollisionsformen in
game/src/World/ArenaBuilder.Beach.cs, damit Treffer und Bild zusammenpassen.

Farbvarianten heißen <name>_<farbe>; das Spiel wählt die Variante nach der Farbe, die die Greybox hatte.

Aufruf:  python3 tools/blockbench/strand_requisiten.py [ausgabeordner] [--glb=game/assets/modelle]
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from gegner_blockouts import (ROOT, cube, sym, model, glb, TINTE, SCHATTEN, ASPHALT, BETON, SAHNE, SCHOKO, HOLZ, WAFFEL,
                              SAND, HELLSAND, ERDBEERE, ERDBEERE_D, ERDBEERE_H, MEER, HIMMEL, GOLD, ZITRONE, SIGNAL)

BLAU, BLAU_D, HELLBLAU, DUNKELGRUEN, GRUEN, HELLGRUEN, BRAUN = "3f6fe0", "23306e", "9fc2ff", "2f5d2e", "6fae3a", "b8e07a", "b5762a"
TUERKIS = "2fa3a3"

# Farbvarianten (Name, Hauptfarbe, dunkle Stufe) passend zu den Greybox-Farben im Code.
SCHIRM = {"rot": (ERDBEERE, ERDBEERE_D), "blau": (BLAU, BLAU_D), "gelb": (GOLD, BRAUN), "gruen": (GRUEN, DUNKELGRUEN)}
STREIFEN = {"blau": (BLAU, BLAU_D), "rot": (ERDBEERE, ERDBEERE_D), "tuerkis": (TUERKIS, "145a63"), "gelb": (GOLD, BRAUN)}


def umbrella(main, dark):
    """Sonnenschirm: weiße Stange mit Fuß, Dach in drei Stufen mit Segmenten in Farbe und Sahne, Volant, Knauf."""
    c = [
        cube("fuss", BETON, [-4, 0, -4], [4, 2, 4]),
        cube("stange", SAHNE, [-0.75, 2, -0.75], [0.75, 38, 0.75]),
        cube("gelenk", BETON, [-1.25, 24, -1.25], [1.25, 26, 1.25]),
    ]
    # Dach: drei Stufen nach oben schmaler, jede Stufe aus 4 Segmenten im Wechsel (wie Stoffbahnen).
    for s, (r, y) in enumerate(((26, 36), (19, 39), (11, 42))):
        for q, (sx, sz) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
            col = main if (q + s) % 2 == 0 else SAHNE
            c.append(cube(f"dach{s}_{q}", col, [min(0, sx * r), y, min(0, sz * r)], [max(0, sx * r), y + 3, max(0, sz * r)]))
    c += [
        # Volant: Kante, die rundum etwas herabhängt.
        cube("volant_v", dark, [-26, 34, -26.5], [26, 36, -25.5]), cube("volant_h", dark, [-26, 34, 25.5], [26, 36, 26.5]),
        cube("volant_l", dark, [-26.5, 34, -26], [-25.5, 36, 26]), cube("volant_r", dark, [25.5, 34, -26], [26.5, 36, 26]),
        cube("knauf", dark, [-1.5, 45, -1.5], [1.5, 48, 1.5]),
    ]
    return c


def lounger(main, dark):
    """Liege: Gestell aus Rohr, Latten in Farbe, aufgestellte Rückenlehne als Stufen (Kopfende -Z)."""
    c = [
        *sym(cube("bein_vr", BETON, [5, 0, -15], [6.5, 4, -13.5]), cube("bein_hr", BETON, [5, 0, 13.5], [6.5, 4, 15])),
        *sym(cube("holm_r", BETON, [5, 4, -15], [6.5, 5.5, 16])),
    ]
    for k in range(7):  # Liegefläche: Latten quer
        c.append(cube(f"latte{k}", main if k % 2 == 0 else dark, [-6, 5.5, -2 + k * 2.6], [6, 6.5, 0.4 + k * 2.6]))
    for k in range(5):  # Rückenlehne als Treppe nach oben
        c.append(cube(f"lehne{k}", main if k % 2 == 0 else dark, [-6, 6 + k * 2.2, -4 - k * 2.4], [6, 8.2 + k * 2.2, -1.6 - k * 2.4]))
    c.append(cube("kissen", SAHNE, [-5, 17, -15], [5, 19, -12]))
    c.append(cube("handtuch", ERDBEERE_H, [-4.5, 6.5, 4], [4.5, 7, 14]))
    return c


def booth(wall, trim):
    """Strandbude (3 × 4 m, Klappe nach +X wie die Greybox): Wände mit Brettern, gestreifte Markise, Theke, Schild, Waren."""
    c = [
        cube("korpus", wall, [-24, 0, -32], [24, 38, 32]),
        *[cube(f"brett{k}", trim, [-24.5, 2 + k * 7, -32.5], [24.5, 3 + k * 7, 32.5]) for k in range(5)],
        cube("klappe", TINTE, [23.5, 14, -20], [24.5, 30, 20]),
        cube("theke", HOLZ, [24, 13, -22], [30, 15, 22]),
        cube("dach", trim, [-28, 38, -36], [28, 42, 36]),
        cube("schild", SAHNE, [-16, 42, -10], [16, 50, -9]),
        cube("schild_band", ERDBEERE, [-16, 45, -10.5], [16, 47, -10]),
    ]
    for k in range(8):  # Markise über der Klappe, gestreift, schräg als zwei Stufen
        col = ERDBEERE if k % 2 == 0 else SAHNE
        z0 = -28 + k * 7
        c.append(cube(f"markise{k}", col, [24, 34, z0], [34, 36, z0 + 7]))
        c.append(cube(f"markise_u{k}", col, [34, 31, z0], [38, 33, z0 + 7]))
    for k in range(5):  # Waren auf der Theke
        col = (ERDBEERE_H, GOLD, HIMMEL, HELLGRUEN, SAHNE)[k]
        c.append(cube(f"ware{k}", col, [25, 15, -18 + k * 8], [29, 19, -14 + k * 8]))
    return c


def bench():
    """Bank (0,7 × 2,2 m, Lehne bei -X): zwei Füße, drei Sitzlatten, zwei Lehnenlatten."""
    c = [cube("fuss_h", SCHATTEN, [-5, 0, 13], [5, 7, 15]), cube("fuss_v", SCHATTEN, [-5, 0, -15], [5, 7, -13])]
    c += [cube(f"sitz{k}", HOLZ if k % 2 == 0 else WAFFEL, [-5 + k * 3.4, 7, -17.5], [-2.2 + k * 3.4, 8.5, 17.5]) for k in range(3)]
    c += [cube("lehne_halter_v", SCHATTEN, [-6, 7, -14], [-4.5, 20, -12]), cube("lehne_halter_h", SCHATTEN, [-6, 7, 12], [-4.5, 20, 14])]
    c += [cube(f"lehne{k}", HOLZ, [-6.5, 12 + k * 4, -17.5], [-5, 15 + k * 4, 17.5]) for k in range(2)]
    return c


def sandcastle():
    """Sandburg (5 × 5 m): Sockel mit Mauer, vier Ecktürme mit Zinnen, Bergfried, Fähnchen, Muscheln, Graben."""
    c = [
        cube("graben", MEER, [-44, 0, -44], [44, 0.5, 44]),
        cube("sockel", SAND, [-38, 0, -38], [38, 10, 38]),
        cube("mauer", HELLSAND, [-32, 10, -32], [32, 22, 32]),
        cube("tor", WAFFEL, [-6, 10, -32.5], [6, 20, -32]),
    ]
    for k, (sx, sz) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        x, z = sx * 30, sz * 30
        c.append(cube(f"turm{k}", SAND, [x - 9, 10, z - 9], [x + 9, 36, z + 9]))
        c.append(cube(f"turm{k}_ring", WAFFEL, [x - 10, 30, z - 10], [x + 10, 32, z + 10]))
        for q, (qx, qz) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
            c.append(cube(f"zinne{k}_{q}", HELLSAND, [x + qx * 7 - 2, 36, z + qz * 7 - 2], [x + qx * 7 + 2, 40, z + qz * 7 + 2]))
    c += [
        cube("bergfried", HELLSAND, [-12, 22, -12], [12, 52, 12]),
        cube("bergfried_dach", SAND, [-8, 52, -8], [8, 60, 8]),
        cube("bergfried_spitze", WAFFEL, [-3, 60, -3], [3, 66, 3]),
        cube("mast", SAHNE, [-0.5, 66, -0.5], [0.5, 80, 0.5]),
        cube("fahne", ERDBEERE, [0.5, 72, -0.5], [9, 79, 0.5]),
        *[cube(f"muschel{k}", (SAHNE, ERDBEERE_H, ZITRONE)[k % 3], [-28 + k * 9, 22, -32.6], [-25 + k * 9, 25, -32]) for k in range(7)],
        cube("eimer", ERDBEERE, [40, 0, -12], [48, 9, -4]),
        cube("schaufel", GOLD, [40, 0, 6], [44, 1, 20]),
    ]
    return c


def boat(main, dark):
    """Ruderboot (1,8 × 4,2 m, Bug nach +Z): Rumpf in Stufen, Dollbord in Holz, zwei Bänke, Ruder."""
    c = [
        cube("kiel", dark, [-6, 0, -30], [6, 3, 30]),
        cube("rumpf", main, [-13, 3, -32], [13, 11, -6]),
        cube("rumpf_h", main, [-13, 3, -6], [13, 11, 22]),
        cube("bug", main, [-8, 4, 22], [8, 12, 32]),
        cube("bug_spitze", main, [-3, 6, 32], [3, 13, 38]),
        cube("streifen", SAHNE, [-13.3, 8, -32.3], [13.3, 9.5, 22]),
        *sym(cube("dollbord_r", HOLZ, [12, 11, -32], [14, 13, 22])),
        cube("heck", HOLZ, [-13, 11, -33], [13, 13, -31]),
        cube("innen", WAFFEL, [-11, 10.9, -30], [11, 11.1, 21]),
        cube("bank1", HOLZ, [-12, 11, -18], [12, 13, -13]),
        cube("bank2", HOLZ, [-12, 11, 6], [12, 13, 11]),
        *sym(cube("ruder_r", WAFFEL, [10, 13, -8], [12, 14, 26]), cube("ruderblatt_r", WAFFEL, [9, 13, 26], [13, 14, 34])),
    ]
    return c


def flag(main, dark):
    """Beachflag: Mast mit Bogen, hohes Segel an einer Seite (+Z), Fuß mit Kreuz."""
    c = [
        cube("fuss_x", SCHATTEN, [-6, 0, -1], [6, 1.5, 1]), cube("fuss_z", SCHATTEN, [-1, 0, -6], [1, 1.5, 6]),
        cube("mast", SAHNE, [-0.6, 0, -0.6], [0.6, 72, 0.6]),
        cube("bogen", SAHNE, [-0.6, 70, 0.6], [0.6, 72, 10]),
    ]
    # Segel: oben breit, unten schmal (Tropfenform in Stufen).
    for k, (y0, w) in enumerate(((24, 6), (34, 10), (44, 13), (54, 14), (64, 12))):
        c.append(cube(f"segel{k}", main, [-0.3, y0, 0.6], [0.3, y0 + 10, 0.6 + w]))
    c.append(cube("logo", SAHNE, [-0.5, 46, 4], [0.5, 54, 10]))
    c.append(cube("saum", dark, [-0.4, 24, 0.6], [0.4, 70, 1.6]))
    return c


def pavilion(main, dark):
    """Pavillon (4 × 4 m): vier Pfosten, Zeltdach in drei Stufen mit Bahnen, Volant mit Zacken."""
    c = [*[cube(f"pfosten{k}", SAHNE, [sx * 30 - 1, 0, sz * 30 - 1], [sx * 30 + 1, 40, sz * 30 + 1])
           for k, (sx, sz) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1)))]]
    for s, (r, y) in enumerate(((34, 40), (26, 44), (16, 48), (7, 52))):
        for q, (sx, sz) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
            col = main if (q + s) % 2 == 0 else SAHNE
            c.append(cube(f"dach{s}_{q}", col, [min(0, sx * r), y, min(0, sz * r)], [max(0, sx * r), y + 4, max(0, sz * r)]))
    for k in range(9):  # Zacken am Volant
        t = -32 + k * 8
        for side, (a, b) in enumerate((([t, 36, -34.5], [t + 4, 40, -33.5]), ([t, 36, 33.5], [t + 4, 40, 34.5]),
                                       ([-34.5, 36, t], [-33.5, 40, t + 4]), ([33.5, 36, t], [34.5, 40, t + 4]))):
            c.append(cube(f"zacke{k}_{side}", dark, a, b))
    c.append(cube("spitze", dark, [-2, 56, -2], [2, 60, 2]))
    return c


def cooler():
    """Kühlbox (1,1 × 0,7 m): blauer Kasten, weißer Deckel, Griff, Ablauf."""
    return [
        cube("kasten", BLAU, [-9, 0, -5.5], [9, 13, 5.5]),
        cube("rand", BLAU_D, [-9.2, 0, -5.7], [9.2, 2, 5.7]),
        cube("deckel", SAHNE, [-9.3, 13, -5.8], [9.3, 16, 5.8]),
        cube("griff", SAHNE, [-4, 16, -1], [4, 18, 1]),
        *sym(cube("griff_bein_r", SAHNE, [3, 16, -1], [4, 17, 1])),
        cube("schild", ERDBEERE, [-4, 6, -5.9], [4, 10, -5.5]),
        cube("ablauf", BETON, [7, 1, -6], [8, 2, -5.5]),
    ]


def beach_ball():
    """Wasserball (1,1 m): Voxel-Kugel mit Segmenten in Rot, Gelb, Blau und Sahne."""
    c = []
    cols = (ERDBEERE, GOLD, BLAU, SAHNE)
    for i, (h, r) in enumerate(((0, 5), (2, 7.5), (5, 8.8), (9, 8.8), (12, 7.5), (15, 5))):
        y0, y1 = h, (2, 5, 9, 12, 15, 17.6)[i]
        for q, (sx, sz) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
            c.append(cube(f"ring{i}_{q}", cols[(q + 2 * (i > 2)) % 4], [min(0, sx * r), y0, min(0, sz * r)], [max(0, sx * r), y1, max(0, sz * r)]))
    c.append(cube("ventil", SAHNE, [-1, 17.6, -1], [1, 18.4, 1]))
    return c


def lantern():
    """Promenaden-Laterne (4 m): Sockel, Mast, Kopf mit Glas, Kappe."""
    return [
        cube("sockel", SCHATTEN, [-3.5, 0, -3.5], [3.5, 6, 3.5]),
        cube("mast", SCHATTEN, [-1.2, 6, -1.2], [1.2, 54, 1.2]),
        cube("ring", ASPHALT, [-2.5, 30, -2.5], [2.5, 32, 2.5]),
        cube("kopf_u", SCHATTEN, [-4, 54, -4], [4, 56, 4]),
        cube("glas", ZITRONE, [-3.5, 56, -3.5], [3.5, 62, 3.5]),
        cube("kappe", SCHATTEN, [-5, 62, -5], [5, 64, 5]),
        cube("spitze", SCHATTEN, [-1.5, 64, -1.5], [1.5, 67, 1.5]),
    ]


def bin_():
    """Mülleimer (0,8 m): grüne Tonne mit Rand, Deckel mit Klappe, Aufkleber."""
    return [
        cube("tonne", GRUEN, [-6, 0, -6], [6, 15, 6]),
        cube("rand", DUNKELGRUEN, [-6.5, 15, -6.5], [6.5, 17, 6.5]),
        cube("deckel", DUNKELGRUEN, [-5.5, 17, -5.5], [5.5, 18, 5.5]),
        cube("klappe", TINTE, [-3, 13, -6.2], [3, 16, -6]),
        cube("aufkleber", SAHNE, [-2, 6, -6.2], [2, 10, -6]),
        cube("ring", DUNKELGRUEN, [-6.2, 5, -6.2], [6.2, 6, 6.2]),
    ]


def bollard():
    """Poller (1,2 m): gelb mit schwarzem Band und Kappe."""
    return [
        cube("koerper", GOLD, [-4.5, 0, -4.5], [4.5, 18, 4.5]),
        cube("band", TINTE, [-4.7, 12, -4.7], [4.7, 15, 4.7]),
        cube("kappe", GOLD, [-3.5, 18, -3.5], [3.5, 20, 3.5]),
        cube("fuss", BRAUN, [-5, 0, -5], [5, 1, 5]),
    ]


def towel(main, dark):
    """Handtuch (1 × 2 m), flach, mit Streifen und Fransen."""
    c = [cube("tuch", main, [-8, 0, -16], [8, 0.4, 16])]
    c += [cube(f"streifen{k}", SAHNE if k % 2 == 0 else dark, [-8, 0.4, -12 + k * 8], [8, 0.5, -9 + k * 8]) for k in range(4)]
    c += [cube(f"franse_v{k}", SAHNE, [-7 + k * 2.5, 0, -17], [-6 + k * 2.5, 0.3, -16]) for k in range(6)]
    return c


MODELS = {
    **{f"strand_schirm_{n}": umbrella(*cols) for n, cols in SCHIRM.items()},
    "strand_liege_weiss": lounger(SAHNE, BETON),
    "strand_liege_blau": lounger(HIMMEL, BLAU),
    "strand_bude_holz": booth(WAFFEL, HOLZ),
    "strand_bude_rosa": booth(ERDBEERE_H, ERDBEERE),
    "strand_bude_tuerkis": booth("8fe0d6", TUERKIS),
    "strand_bank": bench(),
    "strand_sandburg": sandcastle(),
    "strand_boot_weiss": boat(SAHNE, BETON),
    "strand_boot_rot": boat(ERDBEERE, ERDBEERE_D),
    "strand_boot_blau": boat(BLAU, BLAU_D),
    **{f"strand_flagge_{n}": flag(*cols) for n, cols in STREIFEN.items()},
    **{f"strand_pavillon_{n}": pavilion(*cols) for n, cols in STREIFEN.items()},
    "strand_kuehlbox": cooler(),
    "strand_wasserball": beach_ball(),
    "strand_laterne": lantern(),
    "strand_muelleimer": bin_(),
    "strand_poller": bollard(),
    "strand_handtuch_rosa": towel(ERDBEERE, ERDBEERE_D),
    "strand_handtuch_blau": towel(HIMMEL, BLAU),
    "strand_handtuch_gelb": towel(GOLD, BRAUN),
    "strand_handtuch_gruen": towel(HELLGRUEN, GRUEN),
    "strand_handtuch_orange": towel(SIGNAL, BRAUN),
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
