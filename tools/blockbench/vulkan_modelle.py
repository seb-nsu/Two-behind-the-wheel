#!/usr/bin/env python3
"""
Vulkan-Freizeitpark-Modelle (07.12.2026, Biom 5 nach dem Vorbild der anderen Biome) als Blockbench-Dateien und glb,
gleiche Technik wie hafen_modelle.py: eine Textur (32-Farben-Palette), ein Palettenpixel je Fläche, 16 Einheiten =
1 Meter, Boden bei y = 0, Vorderseite bei -Z.

Die Maße folgen den Kollisionskörpern in game/src/World/ArenaBuilder.Volcano.cs.

Aufruf:  python3 tools/blockbench/vulkan_modelle.py [ausgabeordner] [--glb=game/assets/modelle]
Danach in Blockbench öffnen, prüfen, nacharbeiten und als glTF exportieren (docs/WERKZEUGE.md).
"""
import json
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from gegner_blockouts import (ROOT, cube, sym, model, glb, TINTE, SCHATTEN, ASPHALT, BETON, SAHNE, SCHOKO, HOLZ, WAFFEL,
                              ERDBEERE_D, ERDBEERE, ERDBEERE_H, GOLD, ZITRONE, SIGNAL, HIMMEL, VEILCHEN, VEILCHEN_H)

BLAU, HELLBLAU, DUNKELGRUEN, GRUEN, HELLGRUEN, NACHT, HELLGRAU = "3f6fe0", "9fc2ff", "2f5d2e", "6fae3a", "b8e07a", "23306e", "e3dfe8"


def entrance_pillar():
    """Eingangssäule 2,4 x 8 m: Basaltblöcke, Lava-Fugen, Fackelschale oben."""
    c = []
    for k in range(6):
        w = 19.2 - (k % 2) * 1.2
        c.append(cube(f"block{k}", SCHATTEN if k % 2 else ASPHALT, [-w, k * 20, -w], [w, k * 20 + 19, w]))
        c.append(cube(f"fuge{k}", SIGNAL, [-w + 1, k * 20 + 19, -w + 1], [w - 1, k * 20 + 20, w - 1]))
    c += [
        cube("schale", SCHATTEN, [-16, 120, -16], [16, 128, 16]),
        cube("flamme", SIGNAL, [-10, 128, -10], [10, 140, 10]),
        cube("flamme_kern", ZITRONE, [-5, 130, -5], [5, 146, 5]),
    ]
    return c


def carousel():
    """Karussell Ø 12 m, 6 m hoch: Plattform, Mittelsäule, gestuftes Dach, Pferde (Lava-Drachen) an Stangen."""
    c = [
        cube("plattform", HOLZ, [-96, 0, -96], [96, 8, 96]),
        cube("rand", GOLD, [-97, 6, -97], [97, 9, 97]),
        cube("saeule", ERDBEERE_H, [-10, 8, -10], [10, 80, 10]),
        cube("dach1", ERDBEERE, [-100, 76, -100], [100, 84, 100]),
        cube("dach2", SAHNE, [-72, 84, -72], [72, 90, 72]),
        cube("dach3", ERDBEERE, [-44, 90, -44], [44, 96, 44]),
        cube("spitze", GOLD, [-6, 96, -6], [6, 110, 6]),
    ]
    for k in range(8):
        a = k * math.pi / 4
        x, z = 70 * math.cos(a), 70 * math.sin(a)
        col = (SIGNAL, VEILCHEN_H, HIMMEL, GRUEN)[k % 4]
        c.append(cube(f"stange{k}", GOLD, [x - 1, 8, z - 1], [x + 1, 76, z + 1]))
        c.append(cube(f"drache{k}", col, [x - 5, 24 + (k % 2) * 8, z - 10], [x + 5, 36 + (k % 2) * 8, z + 10]))
        c.append(cube(f"kopf{k}", col, [x - 3, 34 + (k % 2) * 8, z - 14], [x + 3, 42 + (k % 2) * 8, z - 8]))
    return c


def ferris_wheel():
    """Riesenrad 14 x 22 x 4 m: zwei A-Böcke, Rad als Achteck-Ring mit Speichen, acht Gondeln."""
    cy, r = 192, 150
    c = sym(
        cube("bein_v_r", HELLGRAU, [70, 0, -28], [80, 200, -20]),
        cube("bein_h_r", HELLGRAU, [70, 0, 20], [80, 200, 28]),
        cube("fuss_r", BETON, [60, 0, -32], [100, 6, 32]),
    )
    c.append(cube("achse", SCHATTEN, [-6, cy - 6, -30], [6, cy + 6, 30]))
    for k in range(8):
        a = k * math.pi / 4
        x, y = r * math.cos(a), cy + r * math.sin(a)
        for j in range(3):
            b = a + j * math.pi / 12
            rx, ry = r * math.cos(b), cy + r * math.sin(b)
            c.append(cube(f"ring{k}_{j}", GOLD, [rx - 7, ry - 7, -4], [rx + 7, ry + 7, 4]))
        mx, my = r * 0.5 * math.cos(a), cy + r * 0.5 * math.sin(a)
        c.append(cube(f"speiche{k}", HELLGRAU, [mx - 2, my - 2, -2], [mx + 2, my + 2, 2]))
        col = (ERDBEERE, BLAU, GRUEN, SIGNAL)[k % 4]
        c.append(cube(f"gondel{k}", col, [x - 12, y - 26, -14], [x + 12, y - 8, 14]))
        c.append(cube(f"gondel_dach{k}", SAHNE, [x - 13, y - 8, -15], [x + 13, y - 5, 15]))
    return c


def bumper_hall():
    """Autoscooter-Halle 20 x 5 x 16 m: offene Front (-Z), Dach mit Lichterkante, drei Scooter drin."""
    hx, h, hz = 160, 80, 128
    c = [
        cube("boden", SCHATTEN, [-hx, 0, -hz], [hx, 3, hz]),
        cube("rueckwand", BLAU, [-hx, 0, hz - 6], [hx, h, hz]),
        cube("dach", BLAU, [-hx - 6, h, -hz - 6], [hx + 6, h + 8, hz + 6]),
        cube("lichter", ZITRONE, [-hx - 6, h - 3, -hz - 7], [hx + 6, h, -hz - 6]),
        cube("schild", SAHNE, [-70, h + 8, -hz - 2], [70, h + 26, -hz + 2]),
        cube("schild_rand", ERDBEERE, [-72, h + 6, -hz - 1], [72, h + 8, -hz + 1]),
    ]
    c += sym(cube("seite_r", BLAU, [hx - 6, 0, -hz], [hx, h, hz]), cube("pfosten_r", HELLGRAU, [hx - 50, 0, -hz], [hx - 44, h, -hz + 6]))
    for k, (x, z, col) in enumerate(((-80, -40, ERDBEERE), (10, 20, GOLD), (90, -60, GRUEN))):
        c.append(cube(f"scooter{k}", col, [x - 16, 3, z - 20], [x + 16, 15, z + 20]))
        c.append(cube(f"stange{k}", HELLGRAU, [x - 1, 15, z + 12], [x + 1, h, z + 14]))
    return c


def stage():
    """Maskottchen-Bühne 14 x 4 x 10 m: Podest, roter Vorhang hinten, Lautsprecher, Magmi als Pappfigur."""
    hx, hz = 112, 80
    c = [
        cube("podest", HOLZ, [-hx, 0, -hz], [hx, 16, hz]),
        cube("rand", GOLD, [-hx - 1, 14, -hz - 1], [hx + 1, 17, -hz]),
        cube("rueckwand", ERDBEERE_D, [-hx, 16, hz - 8], [hx, 64, hz]),
        cube("bogen", SIGNAL, [-hx, 64, hz - 10], [hx, 72, hz]),
        cube("magmi", SIGNAL, [-20, 16, 40], [20, 56, 56]),
        cube("magmi_kopf", ZITRONE, [-14, 56, 44], [14, 66, 54]),
        cube("auge_r", TINTE, [4, 48, 39.6], [10, 54, 40]),
        cube("auge_l", TINTE, [-10, 48, 39.6], [-4, 54, 40]),
    ]
    c += sym(cube("box_r", TINTE, [hx - 20, 16, -hz + 4], [hx - 4, 44, -hz + 20]), cube("vorhang_r", ERDBEERE, [hx - 24, 16, hz - 10], [hx, 64, hz - 8]))
    return c


def dino():
    """Dino-Figur 3 x 6 x 7 m: Kopf vorn (-Z), Schwanz hinten, kräftige Beine, kleine Arme, Rückenplatten."""
    c = [
        cube("bauch", GRUEN, [-20, 36, -20], [20, 72, 28]),
        cube("brust", HELLGRUEN, [-14, 36, -22], [14, 64, -20]),
        cube("hals", GRUEN, [-12, 64, -32], [12, 84, -12]),
        cube("kopf", GRUEN, [-14, 80, -56], [14, 96, -20]),
        cube("maul", DUNKELGRUEN, [-12, 76, -54], [12, 82, -26]),
        cube("zaehne", SAHNE, [-11, 81, -53], [11, 83, -40]),
        cube("schwanz1", GRUEN, [-14, 40, 28], [14, 62, 44]),
        cube("schwanz2", GRUEN, [-8, 36, 44], [8, 52, 56]),
        cube("sockel", ASPHALT, [-24, 0, -40], [24, 6, 56]),
    ]
    c += sym(
        cube("bein_r", DUNKELGRUEN, [10, 6, -6], [22, 44, 14]),
        cube("arm_r", DUNKELGRUEN, [14, 52, -26], [18, 58, -18]),
        cube("auge_r", ZITRONE, [13.6, 88, -46], [14.4, 92, -40]),
    )
    for k in range(4):
        c.append(cube(f"platte{k}", SIGNAL, [-2, 72, -12 + k * 10], [2, 80 - k, -4 + k * 10]))
    return c


def stall():
    """Bude 3 x 2,8 x 3 m: Theke vorn, gestreifte Markise, Schild (Lava-Lollis, Vulkan-Pommes)."""
    c = [
        cube("korpus", SAHNE, [-24, 0, -18], [24, 36, 24]),
        cube("theke", HOLZ, [-24, 14, -24], [24, 17, -18]),
        cube("fenster", TINTE, [-20, 17, -18.4], [20, 32, -18]),
        cube("dach", ERDBEERE_D, [-26, 36, -26], [26, 40, 26]),
        cube("schild", ZITRONE, [-16, 40, -20], [16, 48, -18]),
    ]
    for k in range(6):
        col = SIGNAL if k % 2 == 0 else SAHNE
        x = -24 + k * 8
        c.append(cube(f"markise{k}", col, [x, 32, -32], [x + 8, 35, -18]))
    return c


def queue_fence():
    """Warteschlangen-Gitter 4,6 m: Pfosten und zwei Rohre."""
    c = [
        cube("rohr_oben", HELLGRAU, [-36.8, 15, -0.8], [36.8, 16.6, 0.8]),
        cube("rohr_unten", HELLGRAU, [-36.8, 7, -0.8], [36.8, 8.6, 0.8]),
    ]
    for k, x in enumerate((-36, 0, 36)):
        c.append(cube(f"pfosten{k}", SCHATTEN, [x - 1.6, 0, -1.6], [x + 1.6, 17.6, 1.6]))
        c.append(cube(f"fuss{k}", ASPHALT, [x - 3, 0, -3], [x + 3, 1, 3]))
    return c


def lava_rock():
    """Lavafels 2 x 1,6 x 2 m: zerklüftete Blöcke, glühende Risse."""
    return [
        cube("unten", SCHATTEN, [-16, 0, -14], [15, 14, 16]),
        cube("mitte", ASPHALT, [-12, 12, -12], [12, 22, 10]),
        cube("spitze", SCHATTEN, [-6, 20, -8], [7, 25.6, 4]),
        cube("buckel", ASPHALT, [6, 4, -16], [16, 12, -6]),
        cube("riss1", SIGNAL, [-16.4, 4, -2], [-15.6, 12, 2]),
        cube("riss2", SIGNAL, [-3, 14, -12.4], [3, 15, -11.6]),
        cube("riss3", ZITRONE, [15.2, 6, 4], [15.6, 10, 10]),
    ]


def magma_barrel():
    """Magma-Fass 1 x 1,2 m: dunkles Stahlfass, glühende Bänder, Warnschild, offener Deckel mit Glut."""
    return [
        cube("fass", SCHATTEN, [-8, 0, -8], [8, 19.2, 8]),
        cube("band1", SIGNAL, [-8.4, 4, -8.4], [8.4, 6, 8.4]),
        cube("band2", SIGNAL, [-8.4, 13, -8.4], [8.4, 15, 8.4]),
        cube("glut", ZITRONE, [-6, 19.2, -6], [6, 20, 6]),
        cube("schild", GOLD, [-4, 8, -8.6], [4, 12, -8.2]),
        cube("schild_zeichen", TINTE, [-1, 8.6, -8.8], [1, 11.4, -8.6]),
    ]


def pinata():
    """Piñata „Magmi“ 2,6 x 3,6 m: Lava-Klecks aus Papierfransen in Streifen, Kulleraugen, Vulkan-Hütchen, Schnur."""
    c = []
    cols = (SIGNAL, ERDBEERE_H, ZITRONE, VEILCHEN_H, HIMMEL, SIGNAL)
    for k, col in enumerate(cols):
        w = 20.8 - abs(k - 2) * 3
        c.append(cube(f"fransen{k}", col, [-w, k * 8, -w], [w, k * 8 + 8, w]))
    c += [
        cube("kopf", SIGNAL, [-12, 48, -12], [12, 54, 12]),
        cube("huetchen", SCHATTEN, [-6, 54, -6], [6, 60, 6]),
        cube("huetchen_glut", ZITRONE, [-3, 60, -3], [3, 61, 3]),
        cube("schnur", SAHNE, [-0.5, 61, -0.5], [0.5, 72, 0.5]),
        cube("mund", TINTE, [-6, 20, -18.6], [6, 23, -18]),
    ]
    c += sym(
        cube("auge_r", SAHNE, [4, 30, -19], [12, 40, -18]),
        cube("pupille_r", TINTE, [6, 32, -19.4], [10, 37, -19]),
        cube("fuss_r", SIGNAL, [6, 0, -22], [14, 4, -14]),
    )
    return c


MODELS = {
    "vulkan_eingang_saeule": entrance_pillar(),
    "vulkan_karussell": carousel(),
    "vulkan_riesenrad": ferris_wheel(),
    "vulkan_autoscooter": bumper_hall(),
    "vulkan_buehne": stage(),
    "vulkan_dino": dino(),
    "vulkan_bude": stall(),
    "vulkan_gitter": queue_fence(),
    "vulkan_fels": lava_rock(),
    "vulkan_magmafass": magma_barrel(),
    "vulkan_pinata": pinata(),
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
