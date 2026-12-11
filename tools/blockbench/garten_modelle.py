#!/usr/bin/env python3
"""
Kleingarten-Modelle (07.12.2026, Biom 3 Kleingartenkolonie nach dem Vorbild von Strand und Campingplatz) als
Blockbench-Dateien und glb, gleiche Technik wie camping_modelle.py: eine Textur (32-Farben-Palette), ein Palettenpixel
je Fläche, 16 Einheiten = 1 Meter, Boden bei y = 0, Vorderseite (Tür, Gesicht) bei -Z.

Hecke und Zaun sind 5 m lang (längs X); das Spiel streckt sie auf die Länge des Wandstücks.

Aufruf:  python3 tools/blockbench/garten_modelle.py [ausgabeordner] [--glb=game/assets/modelle]
Danach in Blockbench öffnen, prüfen, nacharbeiten und als glTF exportieren (docs/WERKZEUGE.md).
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from gegner_blockouts import (ROOT, cube, sym, model, glb, TINTE, SCHATTEN, ASPHALT, BETON, SAHNE, SCHOKO, HOLZ, WAFFEL,
                              HAUT, ERDBEERE_D, ERDBEERE, ERDBEERE_H, GOLD, ZITRONE, SIGNAL, HELLSAND, HIMMEL_H)

BLAU, HELLBLAU, DUNKELGRUEN, GRUEN, HELLGRUEN, GLAS, BRAUN = "3f6fe0", "9fc2ff", "2f5d2e", "6fae3a", "b8e07a", "6cc4f0", "b5762a"
NACHT, HELLGRAU = "23306e", "e3dfe8"


def hedge(variant=0):
    """Heckenstück 5 x 1,8 x 1,1 m, gewachsen statt gezogen: Krone in Buckeln verschieden hoch, Büsche wölben sich
    unterschiedlich weit vor, Enden schmaler, ein paar hellere Triebe und dunkle Löcher. Drei Varianten (0, 1, 2),
    damit nebeneinander stehende Stücke nicht gleich aussehen; das Spiel mischt sie und spiegelt sie zufällig.
    Der Grundkörper bleibt 1,1 m tief (Kollision im Spiel), nur Büsche und Triebe stehen bis 15 cm darüber hinaus."""
    rnd = [0.37, 0.71, 0.13, 0.89, 0.52, 0.28, 0.64, 0.05, 0.93, 0.44, 0.19, 0.81, 0.58, 0.33, 0.76, 0.09]
    r = lambda k: rnd[(k * 5 + variant * 7) % len(rnd)]
    c = [cube("block", DUNKELGRUEN, [-37, 0, -8.4], [37, 22, 8.4])]
    # Enden schmaler und etwas niedriger: so wirkt die Reihe nicht wie ein durchgezogenes Band.
    c += [cube("ende_l", DUNKELGRUEN, [-40, 0, -7.8], [-37, 21 + 2 * r(1), 7.8]),
          cube("ende_r", DUNKELGRUEN, [37, 0, -7.8], [40, 21 + 2 * r(2), 7.8]),
          cube("ende_l_krone", GRUEN, [-40, 21, -7.2], [-37, 24 + 2 * r(1), 7.2]),
          cube("ende_r_krone", GRUEN, [37, 21, -7.2], [40, 24 + 2 * r(2), 7.2])]
    # Krone: fünf Buckel verschiedener Höhe und Breite, ein Grünton (heller nur die Triebe, sonst wirkt es gestapelt).
    x = -37.0
    for k in range(5):
        w = 13 + 5 * r(k + 3) if k < 4 else 37 - x
        top = 26 + 4 * r(k + 9)
        d = 7.8 + 0.9 * r(k + 4)
        c.append(cube(f"buckel{k}", GRUEN, [x, 21, -d], [min(37, x + w), top, d]))
        x += w
        if x >= 37:
            break
    # Büsche vorn und hinten: unterschiedlich groß, wölben sich 0,5 bis 1,5 Pixel vor.
    for k in range(4):
        bx = -30 + 19 * k + 8 * (r(k + 6) - 0.5)
        bw = 7 + 7 * r(k + 1)
        by = 3 + 12 * r(k + 11)
        bh = 6 + 6 * r(k + 2)
        out = 0.6 + 1.6 * r(k + 7)
        bx = max(-39 + bw / 2, min(39 - bw / 2, bx))
        c.append(cube(f"busch_v{k}", GRUEN, [bx - bw / 2, by, -8.4 - out], [bx + bw / 2, by + bh, -8.4]))
        hx = max(-39 + bw / 2, min(39 - bw / 2, -bx + 6 * (r(k + 13) - 0.5)))
        c.append(cube(f"busch_h{k}", GRUEN, [hx - bw / 2, by + 2, 8.4], [hx + bw / 2, by + 2 + bh, 8.4 + out]))
    # Ein paar hellere Triebe, die oben herausstehen (nicht geschnitten).
    for k in range(2 + variant % 2):
        tx = -28 + 26 * k + 10 * r(k + 5)
        c.append(cube(f"trieb{k}", HELLGRUEN, [tx, 26 + 4 * r(k), -2 + 3 * r(k + 8)], [tx + 2, 31 + 3 * r(k + 1), 1 + 3 * r(k + 8)]))
    # Dunkle Löcher, wo die Hecke dünn ist.
    c += [cube("loch1", TINTE, [-22 + 18 * r(3), 4, -8.6], [-18 + 18 * r(3), 8, -8.4]),
          cube("loch2", TINTE, [4 + 10 * r(6), 13, 8.4], [8 + 10 * r(6), 16, 8.6])]
    return c


def bush(variant=0):
    """Einzelner Strauch (ohne Kollision) vor Hecken und an Toren, ca. 1,4 m: gestufte runde Form, zwei Grüntöne;
    Variante 1 blüht (Rosen), Variante 2 ist ein flacher Bodendecker."""
    if variant == 2:
        return [cube("fuss", DUNKELGRUEN, [-12, 0, -10], [12, 6, 10]), cube("decke", GRUEN, [-9, 6, -8], [9, 9, 8]),
                cube("decke2", HELLGRUEN, [-4, 9, -3], [5, 11, 4])]
    c = [cube("fuss", DUNKELGRUEN, [-9, 0, -9], [9, 8, 9]), cube("mitte", GRUEN, [-11, 6, -10], [11, 16, 10]),
         cube("kuppe", GRUEN, [-8, 16, -7], [8, 22, 7]), cube("spitze", HELLGRUEN, [-4, 22, -3], [4, 25, 4])]
    if variant == 1:
        for k, (x, y, z) in enumerate(((-9, 12, -10.6), (6, 17, -7.6), (10, 9, 4), (-3, 20, 7), (-11.6, 10, 3))):
            c.append(cube(f"bluete{k}", ERDBEERE, [x - 1.5, y - 1.5, z - 0.6], [x + 1.5, y + 1.5, z + 0.6]))
    return c


def fence():
    """Jägerzaun-artiger Lattenzaun 5 x 0,9 m: zwei Querlatten, spitze Latten alle 50 cm."""
    c = [
        cube("latte_oben", SAHNE, [-40, 10, -1], [40, 12, 1]),
        cube("latte_unten", SAHNE, [-40, 3, -1], [40, 5, 1]),
    ]
    for k in range(10):
        x = -38 + k * 8.4
        c.append(cube(f"latte{k}", SAHNE, [x, 0, -1.4], [x + 3, 13, -0.6]))
        c.append(cube(f"spitze{k}", HELLGRAU, [x + 0.7, 13, -1.3], [x + 2.3, 14.5, -0.7]))
    return c


def arbour(small):
    """Gartenlaube: Holzhaus mit Satteldach (gestuft), Tür und Fenster vorn, Blumenkasten. Groß mit Veranda."""
    w, d, h = (28.8, 24, 41.6) if small else (36.8, 28.8, 48)
    hw, hd = w / 2, d / 2
    wall = HOLZ if small else WAFFEL
    roof = DUNKELGRUEN if small else ERDBEERE_D
    c = [
        cube("wand", wall, [-hw, 0, -hd], [hw, h, hd]),
        cube("sockel", ASPHALT, [-hw - 0.5, 0, -hd - 0.5], [hw + 0.5, 2, hd + 0.5]),
        cube("tuer", SCHOKO, [-5, 0, -hd - 0.4], [5, 30, -hd]),
        cube("griff", GOLD, [2.5, 14, -hd - 0.8], [3.5, 16, -hd - 0.4]),
        *sym(cube("fenster_r", GLAS, [7.5, 16, -hd - 0.3], [hw - 3, 28, -hd])),
        *sym(cube("laden_r", GRUEN, [hw - 3, 15, -hd - 0.5], [hw - 1.5, 29, -hd])),
        cube("blumenkasten", BRAUN, [-hw + 3, 13, -hd - 2.5], [-7.5, 15.5, -hd]),
        cube("blumen", ERDBEERE, [-hw + 3.5, 15.5, -hd - 2.2], [-8, 17.5, -hd - 0.3]),
    ]
    for k in range(5):
        dw = hw + 3 - k * (hw + 3) / 5
        c.append(cube(f"dach{k}", roof if k % 2 == 0 else SCHATTEN if small else ERDBEERE, [-dw, h + k * 3, -hd - 3], [dw, h + k * 3 + 3, hd + 3]))
    c.append(cube("first", TINTE, [-2, h + 15, -hd - 3.5], [2, h + 16.5, hd + 3.5]))
    if not small:
        c += [
            cube("veranda", HOLZ, [-hw - 2, 0, -hd - 26], [hw + 2, 2, -hd]),
            *sym(cube("pfosten_r", SCHOKO, [hw - 1, 2, -hd - 25], [hw + 1.5, 36, -hd - 22.5])),
            cube("vordach", roof, [-hw - 2, 36, -hd - 26], [hw + 2, 38, -hd]),
            cube("stuhl", SAHNE, [8, 2, -hd - 14], [14, 10, -hd - 8]),
            cube("wimpel", ZITRONE, [-hw, 34, -hd - 25.5], [hw, 35, -hd - 25]),
        ]
    return c


def gnome_statue(hat=ERDBEERE, coat=BLAU):
    """Gartenzwerg aus Ton (0,95 m mit Mütze) auf einem Sockel, mit Schaufel; glänzend lackiert."""
    return [
        cube("sockel", BETON, [-5, 0, -5], [5, 2, 5]),
        *sym(cube("stiefel_r", TINTE, [0.5, 2, -3.5], [4, 4.5, 2.5])),
        cube("hose", SCHOKO, [-4, 4.5, -2.5], [4, 7, 2.5]),
        cube("kittel", coat, [-4.5, 7, -3], [4.5, 12.5, 3]),
        cube("guertel", SCHOKO, [-4.8, 8.5, -3.3], [4.8, 9.5, 3.3]),
        cube("schnalle", GOLD, [-1, 8.4, -3.6], [1, 9.6, -3.3]),
        cube("kopf", HAUT, [-3.5, 12.5, -3.5], [3.5, 17.5, 3.5]),
        cube("bart", SAHNE, [-3.8, 10.5, -4], [3.8, 15, -3]),
        cube("nase", ERDBEERE_H, [-0.8, 14.5, -4.4], [0.8, 16, -3.5]),
        *sym(cube("auge_r", TINTE, [1, 15.8, -3.7], [2.2, 16.8, -3.5])),
        cube("muetze1", hat, [-3.8, 17.5, -3.8], [3.8, 19.5, 3.8]),
        cube("muetze2", hat, [-2.8, 19.5, -2.8], [2.8, 21.5, 2.8]),
        cube("muetze3", hat, [-1.8, 21.5, -1.8], [1.8, 23.5, 1.8]),
        cube("muetze4", hat, [-0.8, 23.5, -0.8], [0.8, 25, 0.8]),
        cube("schaufel_stiel", HOLZ, [4.5, 4, -1], [5.5, 14, 0]),
        cube("schaufel_blatt", ASPHALT, [4, 2, -1.5], [6, 5, 0.5]),
    ]


def sprinkler():
    """Rasensprenger: Fuß, Drehkreuz mit zwei Armen und Düsen, Schlauchanschluss."""
    return [
        cube("fuss", ZITRONE, [-4, 0, -4], [4, 2, 4]),
        cube("saeule", GOLD, [-1, 2, -1], [1, 6, 1]),
        cube("arm", ZITRONE, [-10, 6, -0.8], [10, 7.5, 0.8]),
        *sym(cube("duese_r", BLAU, [9, 7.5, -1], [10.5, 9, 1])),
        cube("schlauch", GRUEN, [-1, 0, 4], [1, 1.5, 16]),
    ]


def hydrant():
    """Überflurhydrant: roter Körper, Kappe, seitliche Abgänge, weißer Ring."""
    return [
        cube("fuss", ERDBEERE_D, [-5, 0, -5], [5, 2, 5]),
        cube("koerper", ERDBEERE, [-3.5, 2, -3.5], [3.5, 15, 3.5]),
        cube("ring", SAHNE, [-3.8, 11, -3.8], [3.8, 12.5, 3.8]),
        cube("kappe", ERDBEERE_D, [-4.5, 15, -4.5], [4.5, 17, 4.5]),
        cube("kuppe", ERDBEERE, [-2.5, 17, -2.5], [2.5, 19, 2.5]),
        cube("mutter", ASPHALT, [-1, 19, -1], [1, 20.5, 1]),
        *sym(cube("abgang_r", ERDBEERE_D, [3.5, 7, -1.8], [6.5, 10, 1.8])),
        cube("abgang_v", ERDBEERE_D, [-1.8, 6, -6], [1.8, 9.5, -3.5]),
    ]


def fertilizer():
    """Düngersack (1 x 0,7 m, liegend): gelber Sack mit grünem Etikett und Warnzeichen, umgeschlagene Ecken."""
    return [
        cube("sack", ZITRONE, [-8, 0, -5.6], [8, 7, 5.6]),
        cube("bauch", ZITRONE, [-7, 7, -4.6], [7, 9, 4.6]),
        cube("etikett", GRUEN, [-5, 9, -3], [5, 9.3, 3]),
        cube("warnung", SIGNAL, [-1.5, 9.3, -1.5], [1.5, 9.5, 1.5]),
        *sym(cube("zipfel_r", GOLD, [8, 2, -5], [9.5, 6, -2])),
        cube("naht", GOLD, [-8.2, 6, -5.8], [8.2, 7, 5.8]),
    ]


def greenhouse():
    """Gewächshaus 6 x 3,6 x 2,8 m: Glasflächen in Alurahmen, gestuftes Glasdach, Tür vorn, Tomaten drinnen."""
    hw, hd, h = 48, 28.8, 32
    c = [
        cube("glas", GLAS, [-hw + 0.5, 0.5, -hd + 0.5], [hw - 0.5, h, hd - 0.5]),
        cube("sockel", BETON, [-hw, 0, -hd], [hw, 3, hd]),
        cube("rahmen_oben", HELLGRAU, [-hw, h - 1, -hd], [hw, h, hd]),
        cube("tuer", HIMMEL_H, [-6, 3, -hd - 0.3], [6, 28, -hd]),
    ]
    for k in range(5):
        x = -hw + k * hw / 2
        c.append(cube(f"steher_v{k}", HELLGRAU, [x - 0.6, 0, -hd - 0.2], [x + 0.6, h, -hd + 0.6]))
        c.append(cube(f"steher_h{k}", HELLGRAU, [x - 0.6, 0, hd - 0.6], [x + 0.6, h, hd + 0.2]))
    for k in range(4):
        dw = hd - k * hd / 4
        c.append(cube(f"dach{k}", GLAS if k % 2 == 0 else HIMMEL_H, [-hw, h + k * 3, -dw], [hw, h + k * 3 + 3, dw]))
    c.append(cube("first", HELLGRAU, [-hw, h + 12, -1], [hw, h + 13, 1]))
    c += [cube(f"tomate{k}", ERDBEERE, [-36 + k * 18, 8, 8], [-32 + k * 18, 20, 12]) for k in range(5)]
    return c


def scarecrow():
    """Vogelscheuche 2,2 m: Pfahl, Querholz, kariertes Hemd, Strohhut, Sackgesicht."""
    return [
        cube("pfahl", HOLZ, [-1, 0, -1], [1, 34, 1]),
        cube("arme", HOLZ, [-14, 25, -0.8], [14, 27, 0.8]),
        cube("hemd", ERDBEERE, [-6, 14, -3], [6, 27, 3]),
        cube("karo", ERDBEERE_D, [-6.2, 18, -3.2], [6.2, 20, 3.2]),
        *sym(cube("aermel_r", ERDBEERE, [6, 23, -2.5], [12, 28, 2.5]), cube("stroh_r", GOLD, [12, 23, -2], [15, 26, 2])),
        cube("kopf", HELLSAND, [-4, 27, -3.5], [4, 34, 3.5]),
        *sym(cube("auge_r", TINTE, [1, 31, -3.7], [2.5, 32.5, -3.5])),
        cube("mund", TINTE, [-2, 28.5, -3.7], [2, 29.3, -3.5]),
        cube("hut_krempe", GOLD, [-7, 34, -7], [7, 35, 7]),
        cube("hut", GOLD, [-4, 35, -4], [4, 39, 4]),
        cube("hutband", ERDBEERE_D, [-4.2, 35, -4.2], [4.2, 36, 4.2]),
    ]


def compost():
    """Komposter 2 x 2 m: Holzlatten-Kasten, oben Grünschnitt und Erde."""
    c = [cube("erde", SCHOKO, [-15, 0, -15], [15, 14, 15]), cube("gruen", GRUEN, [-13, 14, -13], [13, 17, 13]),
         cube("schale", ZITRONE, [-4, 17, 2], [2, 18, 8])]
    for k in range(4):
        y = k * 4
        c += [cube(f"latte_v{k}", HOLZ, [-16, y, -16], [16, y + 3, -15]), cube(f"latte_h{k}", HOLZ, [-16, y, 15], [16, y + 3, 16]),
              cube(f"latte_l{k}", HOLZ, [-16, y, -15], [-15, y + 3, 15]), cube(f"latte_r{k}", HOLZ, [15, y, -15], [16, y + 3, 15])]
    return c


def fruit_tree():
    """Apfelbaum (5 m bei Maßstab 1): Stamm, gestufte Krone, rote Äpfel, Stütze."""
    c = [cube("stamm", SCHOKO, [-3, 0, -3], [3, 36, 3]), cube("ast_r", SCHOKO, [2, 28, -1.5], [12, 31, 1.5])]
    for k, (w, y, col) in enumerate(((30, 34, DUNKELGRUEN), (36, 42, GRUEN), (30, 56, GRUEN), (20, 68, HELLGRUEN))):
        c.append(cube(f"krone{k}", col, [-w, y, -w], [w, y + 14, w]))
    for k, (x, y, z) in enumerate(((-30, 48, -10), (22, 44, -36), (8, 62, 31), (-18, 72, 12), (34, 52, 14), (-6, 40, -36))):
        c.append(cube(f"apfel{k}", ERDBEERE, [x - 2, y - 2, z - 2], [x + 2, y + 2, z + 2]))
    c.append(cube("stuetze", HOLZ, [8, 0, -1], [10, 30, 1]))
    return c


def clubhouse():
    """Vereinsheim 14 x 9 x 4 m: Klinkerbau mit rotem Dach, Fenster, Doppeltür, Vereinswappen, Bierwerbung."""
    hw, hd, h = 112, 72, 64
    c = [
        cube("wand", SAHNE, [-hw, 0, -hd], [hw, h, hd]),
        cube("sockel", SCHATTEN, [-hw - 1, 0, -hd - 1], [hw + 1, 6, hd + 1]),
        cube("tuer_l", SCHOKO, [-14, 0, -hd - 0.5], [0, 38, -hd]),
        cube("tuer_r", SCHOKO, [0, 0, -hd - 0.5], [14, 38, -hd]),
        cube("wappen", GRUEN, [-10, 44, -hd - 0.6], [10, 58, -hd]),
        cube("wappen_zwerg", ERDBEERE, [-3, 47, -hd - 0.9], [3, 55, -hd - 0.6]),
        cube("werbung", ZITRONE, [50, 44, -hd - 0.6], [98, 56, -hd]),
    ]
    for k, x in enumerate((-96, -64, -36, 30, 62)):
        c.append(cube(f"fenster{k}", GLAS, [x, 18, -hd - 0.4], [x + 20, 38, -hd]))
        c.append(cube(f"bank{k}", BETON, [x - 1, 16, -hd - 2], [x + 21, 18, -hd]))
    for k in range(6):
        dw = hd + 8 - k * (hd + 8) / 6
        c.append(cube(f"dach{k}", ERDBEERE_D if k % 2 == 0 else ERDBEERE, [-hw - 8, h + k * 6, -dw], [hw + 8, h + k * 6 + 6, dw]))
    c += [cube("schornstein", SCHATTEN, [60, h + 10, 10], [72, h + 46, 22])]
    return c


def festival_tent():
    """Festzelt 14 x 8 m: weiße Planen mit roten Streifen, gestuftes Dach, offene Front mit Theke."""
    hw, hd, h = 112, 64, 48
    c = [
        cube("hinten", SAHNE, [-hw, 0, hd - 2], [hw, h, hd]),
        cube("links", SAHNE, [-hw, 0, -hd], [-hw + 2, h, hd]),
        cube("rechts", SAHNE, [hw - 2, 0, -hd], [hw, h, hd]),
        cube("theke", HOLZ, [-60, 0, -hd + 6], [60, 18, -hd + 14]),
        cube("zapfhahn", GOLD, [-4, 18, -hd + 8], [4, 24, -hd + 12]),
        cube("girlande", ZITRONE, [-hw, h - 4, -hd - 1], [hw, h - 2, -hd]),
    ]
    for k, x in enumerate((-hw, -hw / 2, 0, hw / 2, hw - 3)):
        c.append(cube(f"mast{k}", HELLGRAU, [x, 0, -hd - 1], [x + 3, h, -hd + 2]))
    for k in range(6):
        dw = hd + 4 - k * (hd + 4) / 6
        c.append(cube(f"dach{k}", SAHNE if k % 2 == 0 else ERDBEERE, [-hw - 4, h + k * 7, -dw], [hw + 4, h + k * 7 + 7, dw]))
    return c


MODELS = {
    "garten_hecke": hedge(0),
    "garten_hecke_b": hedge(1),
    "garten_hecke_c": hedge(2),
    "garten_busch": bush(0),
    "garten_busch_rose": bush(1),
    "garten_busch_flach": bush(2),
    "garten_zaun": fence(),
    "garten_laube_klein": arbour(True),
    "garten_laube": arbour(False),
    "garten_zwergstatue": gnome_statue(),
    "garten_zwergstatue_blau": gnome_statue(hat=BLAU, coat=ERDBEERE),
    "garten_rasensprenger": sprinkler(),
    "garten_hydrant": hydrant(),
    "garten_duenger": fertilizer(),
    "garten_gewaechshaus": greenhouse(),
    "garten_vogelscheuche": scarecrow(),
    "garten_kompost": compost(),
    "garten_obstbaum": fruit_tree(),
    "garten_vereinsheim": clubhouse(),
    "garten_festzelt": festival_tent(),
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
