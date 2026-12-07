#!/usr/bin/env python3
"""
Hafen-Modelle (07.12.2026, Biom 4 Seebrücke und Hafen nach dem Vorbild von Strand, Campingplatz und Kleingarten) als
Blockbench-Dateien und glb, gleiche Technik wie garten_modelle.py: eine Textur (32-Farben-Palette), ein Palettenpixel
je Fläche, 16 Einheiten = 1 Meter, Boden bei y = 0, Vorderseite (Tür, Bug) bei -Z.

Die Maße folgen den Kollisionskörpern in game/src/World/ArenaBuilder.Harbour.cs (Container 12,4 x 2,6 x 2,8 m längs X,
Kran mit Beinen bei x = ±6 m, Leuchtturm 14 m).

Aufruf:  python3 tools/blockbench/hafen_modelle.py [ausgabeordner] [--glb=game/assets/modelle]
Danach in Blockbench öffnen, prüfen, nacharbeiten und als glTF exportieren (docs/WERKZEUGE.md).
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from gegner_blockouts import (ROOT, cube, sym, model, glb, TINTE, SCHATTEN, ASPHALT, BETON, SAHNE, SCHOKO, HOLZ, WAFFEL,
                              ERDBEERE_D, ERDBEERE, GOLD, ZITRONE, SIGNAL, MEER, HIMMEL, HIMMEL_H)

BLAU, HELLBLAU, DUNKELGRUEN, GRUEN, NACHT, HELLGRAU, PETROL = "3f6fe0", "9fc2ff", "2f5d2e", "6fae3a", "23306e", "e3dfe8", "145a63"


def container(wall, rib):
    """Seecontainer 12,4 x 2,6 x 2,8 m längs X: Rahmen, Sicken an den Längsseiten, Doppeltür mit Riegeln an +X."""
    hx, h, hz = 99.2, 41.6, 22.4
    c = [
        cube("kasten", wall, [-hx + 1, 1, -hz + 0.6], [hx - 1, h - 1, hz - 0.6]),
        cube("rahmen_unten", SCHATTEN, [-hx, 0, -hz], [hx, 2, hz]),
        cube("rahmen_oben", SCHATTEN, [-hx, h - 2, -hz], [hx, h, hz]),
    ]
    for sx in (-1, 1):
        for sz in (-1, 1):
            c.append(cube(f"ecke_{sx}_{sz}", SCHATTEN, [sx * hx - (2 if sx > 0 else 0), 0, sz * hz - (2 if sz > 0 else 0)],
                          [sx * hx + (0 if sx > 0 else 2), h, sz * hz + (0 if sz > 0 else 2)]))
    for k in range(11):
        x = -88 + k * 16
        c.append(cube(f"sicke_v{k}", rib, [x, 3, -hz], [x + 6, h - 3, -hz + 0.6]))
        c.append(cube(f"sicke_h{k}", rib, [x, 3, hz - 0.6], [x + 6, h - 3, hz]))
    c += [
        cube("tuerspalt", TINTE, [hx - 1, 3, -0.4], [hx, h - 3, 0.4]),
        cube("riegel1", HELLGRAU, [hx - 0.6, 4, -10], [hx + 0.4, h - 4, -8.6]),
        cube("riegel2", HELLGRAU, [hx - 0.6, 4, -3], [hx + 0.4, h - 4, -1.6]),
        cube("riegel3", HELLGRAU, [hx - 0.6, 4, 1.6], [hx + 0.4, h - 4, 3]),
        cube("riegel4", HELLGRAU, [hx - 0.6, 4, 8.6], [hx + 0.4, h - 4, 10]),
        cube("schild", SAHNE, [-60, 26, -hz - 0.2], [-30, 34, -hz + 0.2]),
    ]
    return c


def small_crate():
    """Kleiner Container am Kranhaken (werfbar) 2,4 x 2,2 x 1,6 m: orange, Sicken, Hebeöse oben."""
    hx, h, hz = 19.2, 35.2, 12.8
    c = [
        cube("kasten", SIGNAL, [-hx + 1, 1, -hz + 0.5], [hx - 1, h - 1, hz - 0.5]),
        cube("rahmen_unten", SCHATTEN, [-hx, 0, -hz], [hx, 1.5, hz]),
        cube("rahmen_oben", SCHATTEN, [-hx, h - 1.5, -hz], [hx, h, hz]),
        cube("oese_r", GOLD, [-1, h, -1], [1, h + 4, 1]),
        cube("warnung", ZITRONE, [-8, 12, -hz - 0.2], [8, 20, -hz + 0.2]),
        cube("warnung_mitte", TINTE, [-1, 13, -hz - 0.3], [1, 19, -hz + 0.1]),
    ]
    for k in range(4):
        x = -15 + k * 9
        c.append(cube(f"sicke_v{k}", ERDBEERE, [x, 3, -hz], [x + 3, h - 3, -hz + 0.5]))
        c.append(cube(f"sicke_h{k}", ERDBEERE, [x, 3, hz - 0.5], [x + 3, h - 3, hz]))
    return c


def harbour_office():
    """Hafenmeisterei 12 x 5 x 8 m: weißes Haus, blaues Flachdach, Turm mit Rundumblick, Uhr, Fahnenmast."""
    hx, h, hz = 96, 80, 64
    c = [
        cube("wand", SAHNE, [-hx, 0, -hz], [hx, h - 6, hz]),
        cube("sockel", BETON, [-hx - 1, 0, -hz - 1], [hx + 1, 4, hz + 1]),
        cube("dach", BLAU, [-hx - 3, h - 6, -hz - 3], [hx + 3, h - 2, hz + 3]),
        cube("tuer", NACHT, [-10, 0, -hz - 0.5], [10, 36, -hz]),
        cube("vordach", BLAU, [-18, 38, -hz - 14], [18, 41, -hz]),
        cube("turm", SAHNE, [40, h - 2, -20], [80, h + 34, 20]),
        cube("turm_glas", HIMMEL, [38, h + 14, -22], [82, h + 30, 22]),
        cube("turm_dach", BLAU, [36, h + 34, -24], [84, h + 38, 24]),
        cube("uhr", SAHNE, [-14, h - 26, -hz - 1.5], [14, h - 10, -hz]),
        cube("uhr_zeiger", TINTE, [-1, h - 24, -hz - 2], [1, h - 16, -hz - 1.5]),
        cube("mast", HELLGRAU, [-80, h - 2, -40], [-78, h + 70, -38]),
        cube("fahne", ERDBEERE, [-78, h + 54, -39.6], [-56, h + 68, -38.4]),
    ]
    for k, x in enumerate((-80, -56, 36, 60)):
        c.append(cube(f"fenster_v{k}", HIMMEL, [x, 30, -hz - 0.5], [x + 18, 52, -hz]))
        c.append(cube(f"fenster_h{k}", HIMMEL, [x, 30, hz], [x + 18, 52, hz + 0.5]))
    return c


def fish_stall():
    """Fischstand 4 x 2,6 x 3 m: Theke mit Eisbett und Fischen vorn, gestreifte Markise, Rückwand."""
    hx, hz = 32, 24
    c = [
        cube("theke", HELLGRAU, [-hx, 0, -hz], [hx, 16, -6]),
        cube("eisbett", HIMMEL_H, [-hx + 2, 16, -hz + 2], [hx - 2, 18, -8]),
        cube("rueckwand", HOLZ, [-hx, 0, hz - 3], [hx, 38, hz]),
        cube("pfosten_r", HOLZ, [hx - 3, 0, -hz], [hx, 38, -hz + 3]),
        cube("schild", SAHNE, [-20, 30, hz - 4], [20, 37, hz - 3]),
    ]
    c += sym(cube("pfosten_r", HOLZ, [hx - 3, 0, -hz], [hx, 38, -hz + 3]))[1:]
    for k in range(8):
        col = ERDBEERE if k % 2 == 0 else SAHNE
        x = -hx - 2 + k * 8.5
        c.append(cube(f"markise{k}", col, [x, 38, -hz - 6], [x + 8.5, 41.6, hz]))
    for k, (x, z) in enumerate(((-24, -20), (-12, -15), (0, -20), (12, -14), (22, -19))):
        c.append(cube(f"fisch{k}", HELLBLAU if k % 2 else BETON, [x - 4, 18, z - 1.5], [x + 4, 20, z + 1.5]))
        c.append(cube(f"schwanz{k}", ASPHALT, [x + 4, 18, z - 1.2], [x + 6, 20.5, z + 1.2]))
    return c


def warehouse():
    """Lagerhalle 14 x 7 x 36 m: Wellblech, flaches Satteldach (gestuft), zwei Rolltore an der Ostseite (+X), Rampe."""
    hx, h, hz = 112, 112, 288
    c = [
        cube("halle", ERDBEERE_D, [-hx, 0, -hz], [hx, h - 16, hz]),
        cube("dach1", ASPHALT, [-hx - 3, h - 16, -hz - 3], [hx + 3, h - 8, hz + 3]),
        cube("dach2", ASPHALT, [-hx + 30, h - 8, -hz - 3], [hx - 30, h, hz + 3]),
        cube("rampe", BETON, [hx, 0, -200], [hx + 20, 12, 200]),
    ]
    for k, z in enumerate((-150, 60)):
        c.append(cube(f"rolltor{k}", HELLGRAU, [hx, 12, z], [hx + 0.6, 80, z + 90]))
        c.append(cube(f"rolltor_rahmen{k}", GOLD, [hx, 80, z - 3], [hx + 1, 84, z + 93]))
    for k in range(9):
        z = -270 + k * 64
        c.append(cube(f"sicke_o{k}", ERDBEERE, [hx, 84, z], [hx + 0.5, h - 18, z + 6]))
        c.append(cube(f"sicke_w{k}", ERDBEERE, [-hx - 0.5, 4, z], [-hx, h - 18, z + 6]))
    c.append(cube("schrift", SAHNE, [hx, 86, -40], [hx + 0.8, 92, 40]))
    return c


def boat_on_trailer():
    """Motorboot auf Hänger 2,2 x 2,2 x 6 m: Hänger mit Rädern, Rumpf mit spitzem Bug (-Z), Windschutzscheibe."""
    c = [
        cube("haenger", SCHATTEN, [-12, 4, -44], [12, 7, 44]),
        cube("deichsel", SCHATTEN, [-1.5, 4, -56], [1.5, 7, -44]),
        cube("rumpf", SAHNE, [-17.6, 8, -36], [17.6, 24, 46]),
        cube("bug1", SAHNE, [-13, 10, -44], [13, 24, -36]),
        cube("bug2", SAHNE, [-7, 13, -50], [7, 24, -44]),
        cube("streifen", BLAU, [-17.8, 16, -36], [17.8, 19, 46]),
        cube("deck", HOLZ, [-15, 24, -30], [15, 25, 40]),
        cube("scheibe", HIMMEL, [-14, 25, -12], [14, 33, -10]),
        cube("motor", TINTE, [-4, 14, 46], [4, 30, 52]),
    ]
    c += sym(cube("rad_r", TINTE, [12, 0, -6], [16, 10, 6]))
    return c


def lighthouse():
    """Leuchtturm 3 m breit, 14 m hoch: weiß-rot geringelt, gestuft schmaler, Galerie, Laterne, rote Haube."""
    c = []
    y = 0
    for k, (w, col) in enumerate(((24, SAHNE), (22.4, ERDBEERE), (20.8, SAHNE), (19.2, ERDBEERE), (17.6, SAHNE), (16, ERDBEERE), (14.4, SAHNE))):
        c.append(cube(f"ring{k}", col, [-w, y, -w], [w, y + 32, w]))
        y += 32
    c += [
        cube("tuer", NACHT, [-5, 0, -24.4], [5, 22, -24]),
        cube("galerie", SCHATTEN, [-22, y, -22], [22, y + 3, 22]),
        cube("laterne", ZITRONE, [-11, y + 3, -11], [11, y + 22, 11]),
        cube("haube", ERDBEERE_D, [-13, y + 22, -13], [13, y + 28, 13]),
        cube("spitze", TINTE, [-2, y + 28, -2], [2, y + 36, 2]),
    ]
    for k in range(3):
        c.append(cube(f"fenster{k}", NACHT, [-3, 50 + k * 60, -24.6 + k * 1.6], [3, 60 + k * 60, -23.6 + k * 1.6]))
    return c


def cutter():
    """Fischkutter 4 x 2,4 x 10 m (Bug -Z): Rumpf, Ruderhaus hinten, Mast mit Ausleger und Netzen, Rettungsring."""
    c = [
        cube("rumpf", PETROL, [-32, 0, -64], [32, 26, 80]),
        cube("bug1", PETROL, [-24, 4, -76], [24, 28, -64]),
        cube("bug2", PETROL, [-12, 8, -84], [12, 30, -76]),
        cube("wasserlinie", ERDBEERE_D, [-32.4, 0, -64], [32.4, 6, 80]),
        cube("reling", SAHNE, [-32.4, 26, -64], [32.4, 30, 80]),
        cube("deck", HOLZ, [-30, 26, -62], [30, 27, 78]),
        cube("ruderhaus", SAHNE, [-18, 27, 30], [18, 58, 70]),
        cube("fenster", NACHT, [-14, 44, 29.4], [14, 52, 30]),
        cube("ruderhaus_dach", ERDBEERE, [-20, 58, 28], [20, 61, 72]),
        cube("mast", HOLZ, [-1.5, 27, -24], [1.5, 110, -21]),
        cube("ausleger", HOLZ, [-46, 80, -24], [46, 83, -21]),
        cube("ring", SIGNAL, [32.4, 34, 40], [33.2, 46, 52]),
        cube("kiste", HELLBLAU, [-20, 27, -50], [-6, 35, -38]),
    ]
    c += sym(cube("netz_r", DUNKELGRUEN, [40, 40, -23], [44, 80, -22]))
    return c


def bollard():
    """Poller 0,7 x 0,9 m: schwarzer Pilz mit breitem Kopf, gelbe Bauchbinde."""
    return [
        cube("fuss", TINTE, [-6.4, 0, -6.4], [6.4, 2, 6.4]),
        cube("schaft", TINTE, [-5.2, 2, -5.2], [5.2, 12, 5.2]),
        cube("binde", GOLD, [-5.4, 6, -5.4], [5.4, 8, 5.4]),
        cube("kopf", SCHATTEN, [-8, 12, -8], [8, 16, 8]),
    ]


def crane():
    """Portalkran: Beine bei x = ±6 m (12 m hoch, gelb), Brücke 14 m, Katze mit Seil und Haken, Führerhaus."""
    c = sym(
        cube("bein_r", GOLD, [86.4, 0, -9.6], [105.6, 192, 9.6]),
        cube("fuss_r", SCHATTEN, [82, 0, -28], [110, 8, 28]),
        cube("strebe_r", GOLD, [90, 60, -6], [102, 66, 6]),
        cube("warnung_r", TINTE, [86.2, 8, -9.8], [105.8, 20, 9.8]),
    )
    c += [
        cube("bruecke", GOLD, [-112, 190, -12.8], [112, 213, 12.8]),
        cube("bruecke_kante", SIGNAL, [-112.4, 206, -13.2], [112.4, 209, 13.2]),
        cube("katze", SCHATTEN, [-12, 180, -10], [12, 190, 10]),
        cube("seil1", TINTE, [-3, 60, -0.8], [-1.4, 180, 0.8]),
        cube("seil2", TINTE, [1.4, 60, -0.8], [3, 180, 0.8]),
        cube("haken", HELLGRAU, [-8, 52, -4], [8, 60, 4]),
        cube("kabine", SAHNE, [60, 160, -16], [84, 190, 16]),
        cube("kabine_glas", HIMMEL, [59.6, 166, -14], [84.4, 184, 14]),
        cube("lampe", SIGNAL, [-4, 213, -4], [4, 218, 4]),
    ]
    return c


def fish_barrel():
    """Fischfass 0,9 x 1,1 m: blaues Fass, Reifen, Deckel schief, Fischschwanz schaut heraus."""
    return [
        cube("fass", BLAU, [-7.2, 0, -7.2], [7.2, 17.6, 7.2]),
        cube("reif_unten", SCHATTEN, [-7.6, 3, -7.6], [7.6, 5, 7.6]),
        cube("reif_oben", SCHATTEN, [-7.6, 12.6, -7.6], [7.6, 14.6, 7.6]),
        cube("deckel", HELLBLAU, [-6, 17.6, -6], [7, 19, 6]),
        cube("schwanz", BETON, [-4, 19, -1], [-1, 24, 1]),
        cube("flosse", HELLGRAU, [-6, 23, -1], [1, 26, 1]),
        cube("etikett", SAHNE, [-4, 7, -7.6], [4, 11, -7.2]),
    ]


MODELS = {
    "hafen_container_rot": container(ERDBEERE_D, ERDBEERE),
    "hafen_container_blau": container(NACHT, BLAU),
    "hafen_container_gruen": container(DUNKELGRUEN, GRUEN),
    "hafen_container_orange": container(SIGNAL, GOLD),
    "hafen_kiste": small_crate(),
    "hafen_hafenmeisterei": harbour_office(),
    "hafen_fischstand": fish_stall(),
    "hafen_lagerhalle": warehouse(),
    "hafen_boot": boat_on_trailer(),
    "hafen_leuchtturm": lighthouse(),
    "hafen_kutter": cutter(),
    "hafen_poller": bollard(),
    "hafen_kran": crane(),
    "hafen_fischfass": fish_barrel(),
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
