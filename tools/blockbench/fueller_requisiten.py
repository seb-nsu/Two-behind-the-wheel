#!/usr/bin/env python3
"""
Füllobjekte für Campingplatz, Kleingarten, Hafen und Vulkan (Grafikplan Schritt 3, 09.12.2026): die Teile, die dort
noch Greybox-Grundkörper waren (Vorzelte, Wohnmobile, Picknicktische, Gasflaschen, Baumstämme, Lagerfeuer,
Gartenzäune, Wäscheleinen, Spielplatz, Bierbänke, Fischkisten) und Kleinkram, der die Flächen belebt (Gießkanne,
Schubkarre, Blumenkübel, Boje, Fischernetz, Warnschild). Gleiche Technik wie strand_requisiten.py: eine Textur
(32-Farben-Palette), 16 Einheiten = 1 Meter, Boden bei y = 0, Vorderseite nach -Z. Größen folgen den Kollisionsformen
in game/src/World/ArenaBuilder.*.cs.

Aufruf:  python3 tools/blockbench/fueller_requisiten.py [ausgabeordner] [--glb=game/assets/modelle]
"""
import json
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from gegner_blockouts import (ROOT, cube, sym, model, glb, TINTE, SCHATTEN, ASPHALT, BETON, SAHNE, SCHOKO, HOLZ, WAFFEL,
                              SAND, HELLSAND, ERDBEERE, ERDBEERE_D, ERDBEERE_H, MEER, HIMMEL, GOLD, ZITRONE, SIGNAL)

BLAU, BLAU_D, HELLBLAU, DUNKELGRUEN, GRUEN, HELLGRUEN, BRAUN = "3f6fe0", "23306e", "9fc2ff", "2f5d2e", "6fae3a", "b8e07a", "b5762a"
HELLGRAU, TUERKIS_D = "e3dfe8", "145a63"

# Vorzelt-Farben in der Reihenfolge von AwningColors (Camping): blau, orange, grün, beige.
VORZELT = {"blau": (HIMMEL, BLAU), "orange": (SIGNAL, BRAUN), "gruen": (GRUEN, DUNKELGRUEN), "beige": (HELLSAND, WAFFEL)}


def awning(main, dark):
    """Vorzelt am Wohnwagen (4,5 × 2,6 m, längs X): Dach, Seitenwände, Front mit Fenstern und offener Tür, Abspannung."""
    c = [
        cube("dach", main, [-36, 32, -21], [36, 36, 21]),
        cube("dach_kante", dark, [-36.5, 30, -21.5], [36.5, 32, -20.5]),
        cube("wand_l", main, [-36, 0, -20], [-35, 32, 20]),
        cube("wand_r", main, [35, 0, -20], [36, 32, 20]),
        cube("front_l", main, [-36, 0, -21], [-8, 32, -20]),
        cube("front_r", main, [8, 0, -21], [36, 32, -20]),
        cube("front_oben", main, [-8, 26, -21], [8, 32, -20]),
        cube("fenster_l", HELLBLAU, [-30, 14, -21.5], [-14, 24, -21]),
        cube("fenster_r", HELLBLAU, [14, 14, -21.5], [30, 24, -21]),
        cube("rahmen_l", dark, [-31, 13, -21.6], [-13, 14, -21]),
        cube("rahmen_r", dark, [13, 13, -21.6], [31, 14, -21]),
        cube("tuer_innen", SCHATTEN, [-8, 0, -19], [8, 26, -18]),
        cube("tuerband", dark, [-8.5, 0, -21.2], [-7.5, 26, -20.5]),
        cube("teppich", ASPHALT, [-30, 0, -19], [30, 0.4, 19]),
        *sym(cube("stange_vr", BETON, [35, 0, -22], [36, 34, -21])),
        *sym(cube("leine_r", SAHNE, [36, 0, -24], [37, 1, -23])),
    ]
    return c


def motorhome(stripe, dark):
    """Wohnmobil (7 × 2,5 m, längs X, Fahrerhaus bei +X): Aufbau, Alkoven, Fenster, Zierstreifen, Räder, Leiter."""
    c = [
        cube("aufbau", SAHNE, [-56, 6, -20], [36, 46, 20]),
        cube("fahrerhaus", SAHNE, [36, 6, -19], [56, 30, 19]),
        cube("alkoven", SAHNE, [28, 30, -19], [50, 46, 19]),
        cube("frontscheibe", HELLBLAU, [52, 18, -17], [56.3, 29, 17]),
        cube("haube", HELLGRAU, [50, 6, -18], [56.5, 17, 18]),
        cube("stossstange", ASPHALT, [55, 4, -19], [57, 8, 19]),
        *sym(cube("licht_r", ZITRONE, [56.3, 10, 13], [56.6, 13, 17])),
        cube("streifen", stripe, [-56.3, 18, -20.3], [50, 22, 20.3]),
        cube("streifen2", dark, [-56.3, 15, -20.3], [44, 17, 20.3]),
        *[cube(f"fenster{k}_r", SCHATTEN, [-46 + k * 26, 26, 20], [-32 + k * 26, 36, 20.4]) for k in range(3)],
        *[cube(f"fenster{k}_l", SCHATTEN, [-46 + k * 26, 26, -20.4], [-32 + k * 26, 36, -20]) for k in range(2)],
        cube("tuer", HELLGRAU, [6, 6, -20.5], [18, 40, -20]),
        cube("tuergriff", ASPHALT, [15, 20, -21], [17, 21, -20.5]),
        cube("dachluke", HELLGRAU, [-24, 46, -6], [-12, 49, 6]),
        cube("leiter", ASPHALT, [-56.6, 10, 8], [-56, 46, 14]),
        cube("rueckleuchte", ERDBEERE, [-56.4, 8, -18], [-56, 12, -14]),
        cube("unterboden", TINTE, [-54, 3, -18], [54, 6, 18]),
    ]
    for x in (-36, 34):  # Räder
        c += sym(cube(f"rad{x}_r", TINTE, [x - 6, 0, 17], [x + 6, 11, 21]), cube(f"felge{x}_r", BETON, [x - 2, 4, 21], [x + 2, 7, 21.3]))
    return c


def picnic_table():
    """Campingtisch mit zwei Bänken (2,2 × 1,2 m, längs X)."""
    c = [
        cube("platte", HOLZ, [-17.6, 11.5, -6], [17.6, 13, 6]),
        *[cube(f"fuge{k}", SCHOKO, [-17.6, 12.9, -6 + k * 3], [17.6, 13.1, -5.7 + k * 3]) for k in range(1, 4)],
        *sym(cube("bein_r", SCHOKO, [12, 0, -5], [14, 11.5, 5])),
        *sym(cube("bank_r", HOLZ, [-17.6, 6.5, 6.5], [17.6, 7.5, 9.6])),
        *sym(cube("bankfuss_r", SCHOKO, [12, 0, 7], [14, 6.5, 9])),
    ]
    # Bank auf der anderen Seite (sym spiegelt nur X).
    c += [cube("bank_v", HOLZ, [-17.6, 6.5, -9.6], [17.6, 7.5, -6.5]),
          cube("bankfuss_vr", SCHOKO, [12, 0, -9], [14, 6.5, -7]), cube("bankfuss_vl", SCHOKO, [-14, 0, -9], [-12, 6.5, -7]),
          cube("tischdecke", ERDBEERE_H, [-8, 13, -6.2], [8, 13.3, 6.2]),
          cube("becher", SAHNE, [3, 13.3, -2], [4.5, 15.5, -0.5])]
    return c


def propane():
    """Gasflasche (Ø 0,6 m, 1,1 m hoch): grauer Körper als Achteck aus zwei Würfeln, rote Schulter, Ventil."""
    return [
        cube("koerper_a", BETON, [-4.8, 1, -3.4], [4.8, 15, 3.4]),
        cube("koerper_b", BETON, [-3.4, 1, -4.8], [3.4, 15, 4.8]),
        cube("fussring", ASPHALT, [-4, 0, -4], [4, 1, 4]),
        cube("schulter", ERDBEERE, [-3.6, 15, -3.6], [3.6, 17.6, 3.6]),
        cube("ventil", GOLD, [-1, 17.6, -1], [1, 19.5, 1]),
        cube("griff", ERDBEERE_D, [-3, 19.5, -0.5], [3, 21, 0.5]),
        cube("etikett", SAHNE, [-2.5, 8, -4.9], [2.5, 12, -4.8]),
    ]


def log():
    """Baumstamm zum Sitzen (2,2 m, längs X), Rinde dunkel, Stirnseiten mit Jahresringen."""
    return [
        cube("stamm_a", SCHOKO, [-17.6, 0.6, -3], [17.6, 7.4, 3]),
        cube("stamm_b", SCHOKO, [-17.6, 1.5, -4], [17.6, 6.5, 4]),
        cube("rinde", HOLZ, [-12, 7.4, -1.5], [6, 7.8, 1.5]),
        *sym(cube("stirn_r", WAFFEL, [17.6, 1.5, -2.5], [17.9, 6.5, 2.5]), cube("ring_r", HOLZ, [17.9, 3, -1], [18, 5, 1])),
        cube("ast", SCHOKO, [2, 6, -5.5], [4, 8, -3.5]),
    ]


def campfire():
    """Lagerfeuer: Steinkreis (Ø 2,2 m), Scheite als Zelt, Flammen in Stufen, Glut."""
    c = []
    for k in range(8):
        a = k * math.tau / 8
        x, z = math.cos(a) * 17.6, math.sin(a) * 17.6
        c.append(cube(f"stein{k}", ASPHALT if k % 2 else BETON, [x - 3.6, 0, z - 3.6], [x + 3.6, 4.8, z + 3.6]))
    c += [
        cube("asche", SCHATTEN, [-12, 0, -12], [12, 0.5, 12]),
        cube("scheit_a", SCHOKO, [-9, 0.5, -1.5], [9, 3, 1.5]),
        cube("scheit_b", HOLZ, [-1.5, 3, -9], [1.5, 5.5, 9]),
        cube("glut", SIGNAL, [-5, 0.5, -5], [5, 1.5, 5]),
        cube("flamme1", SIGNAL, [-4.5, 3, -4.5], [4.5, 8, 4.5]),
        cube("flamme2", GOLD, [-3, 8, -3], [3, 12, 3]),
        cube("flamme3", ZITRONE, [-1.5, 12, -1.5], [1.5, 15, 1.5]),
        cube("funke", ZITRONE, [3, 14, 1], [4, 15, 2]),
    ]
    return c


def picket():
    """Weißer Gartenzaun (1,4 m, längs X): Latten mit Spitzen, zwei Querriegel."""
    c = [cube("riegel_u", SAHNE, [-11.2, 3, -0.4], [11.2, 4.5, 0.4]), cube("riegel_o", SAHNE, [-11.2, 9, -0.4], [11.2, 10.5, 0.4])]
    for k in range(6):
        x = -10 + k * 4
        c += [cube(f"latte{k}", SAHNE, [x, 0, -1.2], [x + 2.4, 11.5, -0.4]), cube(f"spitze{k}", HELLGRAU, [x + 0.6, 11.5, -1.2], [x + 1.8, 12.8, -0.4])]
    return c


def washing_line():
    """Wäscheleine zwischen zwei Pfosten (5 m, längs X), Wäsche in Kinderfarben, ohne Pfosten (die sind eigene Requisiten)."""
    c = [cube("leine", SAHNE, [-40, 27, -0.2], [40, 27.4, 0.2])]
    teile = [(ERDBEERE_H, 6, 9), (HIMMEL, 8, 7), (SAHNE, 5, 11), (GOLD, 7, 8), (HELLGRUEN, 6, 10), (SIGNAL, 4, 6)]
    x = -34
    for k, (col, w, h) in enumerate(teile):
        c.append(cube(f"waesche{k}", col, [x, 27 - h, -0.4], [x + w, 27, 0.4]))
        c.append(cube(f"klammer{k}", HOLZ, [x + 1, 27, -0.6], [x + 2, 28.2, 0.6]))
        x += w + 4
    return c


def swing():
    """Schaukelgerüst (5,3 m breit, Ursprung Mitte des Balkens): A-Böcke, Balken, zwei Sitze an Ketten."""
    c = [cube("balken", ERDBEERE, [-42.4, 40, -2], [42.4, 44, 2])]
    for s in (-1, 1):
        x = s * 40
        c += [
            cube(f"bock_v{s}", ERDBEERE_D, [x - 2, 0, -12], [x + 2, 42, -8]),
            cube(f"bock_h{s}", ERDBEERE_D, [x - 2, 0, 8], [x + 2, 42, 12]),
            cube(f"bock_m{s}", ERDBEERE_D, [x - 2, 34, -8], [x + 2, 40, 8]),
            cube(f"anker{s}", ASPHALT, [x - 3, 0, -13], [x + 3, 1, 13]),
        ]
    for k, col in enumerate((GOLD, HIMMEL)):
        x = -19 + k * 38
        c += [
            cube(f"kette_l{k}", BETON, [x - 6, 12, -0.3], [x - 5.4, 40, 0.3]),
            cube(f"kette_r{k}", BETON, [x + 5.4, 12, -0.3], [x + 6, 40, 0.3]),
            cube(f"sitz{k}", col, [x - 6.5, 10.5, -3], [x + 6.5, 12, 3]),
        ]
    return c


def play_tower():
    """Spielturm (1,4 × 1,4 m) mit Rutsche nach +Z: Pfosten, Plattform, Dach, Geländer, Leiter, Rutsche in Stufen."""
    c = [
        *sym(cube("pfosten_vr", ERDBEERE, [9.6, 0, -11.2], [11.2, 35, -9.6]), cube("pfosten_hr", ERDBEERE, [9.6, 0, 9.6], [11.2, 35, 11.2])),
        cube("plattform", HOLZ, [-11.2, 17, -11.2], [11.2, 19, 11.2]),
        cube("dach_a", GOLD, [-12.5, 35, -12.5], [12.5, 37, 12.5]),
        cube("dach_b", GOLD, [-8, 37, -8], [8, 39.5, 8]),
        cube("dach_c", SIGNAL, [-3, 39.5, -3], [3, 42, 3]),
        cube("gelaender_v", GOLD, [-9.6, 22, -11], [9.6, 27, -10]),
        *sym(cube("gelaender_r", GOLD, [10, 22, -9.6], [11, 27, 9.6])),
        *[cube(f"sprosse{k}", HOLZ, [-5, 3 + k * 4, -13.5], [5, 4 + k * 4, -12.5]) for k in range(4)],
        *sym(cube("leiterholm_r", HOLZ, [5, 0, -13.5], [6, 19, -12.5])),
    ]
    # Rutsche: von der Plattform (y 18) nach +Z bis zum Boden bei z ≈ 62, als Treppe aus flachen Stücken.
    for k in range(8):
        z0 = 11.2 + k * 6.4
        y = 17 - k * 2.2
        c.append(cube(f"rutsche{k}", ERDBEERE_H if k % 2 else ERDBEERE, [-7, y, z0], [7, y + 1.5, z0 + 6.4]))
        c += sym(cube(f"wange{k}_r", ERDBEERE_D, [7, y, z0], [8, y + 3.5, z0 + 6.4]))
    return c


def seesaw():
    """Wippe (4 m, längs X): Bock in der Mitte, Balken leicht schräg als zwei Stufen, Griffe und Sitze."""
    return [
        cube("bock", ERDBEERE, [-2, 0, -3], [2, 5, 3]),
        cube("balken_l", GOLD, [-32, 3, -2], [0, 5, 2]),
        cube("balken_r", GOLD, [0, 5, -2], [32, 7, 2]),
        cube("sitz_l", ERDBEERE, [-32, 5, -3.2], [-24, 6, 3.2]),
        cube("sitz_r", ERDBEERE, [24, 7, -3.2], [32, 8, 3.2]),
        cube("griff_l", ASPHALT, [-23, 5, -3], [-22, 10, 3]),
        cube("griff_r", ASPHALT, [22, 7, -3], [23, 12, 3]),
        cube("reifen", TINTE, [-31, 0, -2.5], [-27, 3, 2.5]),
    ]


def beer_bench():
    """Bierzeltgarnitur (Tisch 4 × 0,8 m, längs X) mit zwei Bänken davor und dahinter, ein paar Krüge."""
    c = [
        cube("platte", WAFFEL, [-32, 11.5, -6.4], [32, 12.5, 6.4]),
        *sym(cube("tischbein_r", ASPHALT, [26, 0, -5], [27, 11.5, 5])),
        cube("bank_v", WAFFEL, [-32, 7, -12], [32, 8, -8.5]),
        cube("bank_h", WAFFEL, [-32, 7, 8.5], [32, 8, 12]),
        *sym(cube("bankbein_vr", ASPHALT, [26, 0, -11], [27, 7, -9.5]), cube("bankbein_hr", ASPHALT, [26, 0, 9.5], [27, 7, 11])),
    ]
    for k, x in enumerate((-20, -4, 14)):
        c += [cube(f"krug{k}", HELLBLAU, [x, 12.5, -2], [x + 3, 16.5, 1]), cube(f"schaum{k}", SAHNE, [x, 16.5, -2], [x + 3, 17.3, 1])]
    c.append(cube("brezel", WAFFEL, [4, 12.5, 2], [8, 13.3, 5]))
    return c


def fish_crate():
    """Fischkiste (1,2 × 0,8 m): Holzlatten, Eis, ein paar Fische und eine Krabbe."""
    c = [
        cube("boden", HOLZ, [-9.6, 0, -6.4], [9.6, 1, 6.4]),
        *sym(cube("wand_r", HOLZ, [8.6, 1, -6.4], [9.6, 8, 6.4])),
        cube("wand_v", HOLZ, [-9.6, 1, -6.4], [9.6, 8, -5.4]),
        cube("wand_h", HOLZ, [-9.6, 1, 5.4], [9.6, 8, 6.4]),
        cube("latte_v", SCHOKO, [-9.7, 4, -6.6], [9.7, 5, -6.4]),
        cube("eis", "c8ecff", [-8.6, 1, -5.4], [8.6, 6.5, 5.4]),
    ]
    for k, (x, z, col) in enumerate(((-6, -3, BETON), (-1, 0, HELLBLAU), (3, -3, BETON), (-4, 2, ERDBEERE_H))):
        c += [cube(f"fisch{k}", col, [x, 6.5, z], [x + 6, 8, z + 2]), cube(f"flosse{k}", ASPHALT, [x + 6, 6.5, z - 0.5], [x + 7.5, 8, z + 2.5])]
    c.append(cube("krabbe", ERDBEERE, [4, 6.5, 2], [7, 8, 4.5]))
    return c


def watering_can():
    """Gießkanne (grün), Deko ohne Kollision."""
    return [
        cube("koerper", GRUEN, [-3, 0, -2], [3, 6, 2]),
        cube("deckel", DUNKELGRUEN, [-2, 6, -1.5], [1, 6.6, 1.5]),
        cube("griff", DUNKELGRUEN, [-1, 6.6, -0.5], [3, 8, 0.5]),
        cube("rohr_a", GRUEN, [3, 2, -0.6], [6, 3.2, 0.6]),
        cube("rohr_b", GRUEN, [6, 3.2, -0.6], [8, 5.5, 0.6]),
        cube("brause", BETON, [7.5, 5.5, -1.2], [9, 6.5, 1.2]),
    ]


def wheelbarrow():
    """Schubkarre mit Erde und Kelle, Deko ohne Kollision (Rad vorn bei -Z)."""
    return [
        cube("mulde", BLAU, [-6, 5, -8], [6, 11, 8]),
        cube("mulde_innen", SCHOKO, [-5, 10, -7], [5, 11.3, 7]),
        cube("erdhaufen", SCHOKO, [-3, 11.3, -4], [3, 12.5, 3]),
        cube("rad", TINTE, [-1.2, 0, -14], [1.2, 6, -8]),
        cube("achse", ASPHALT, [-1.5, 2.5, -12], [1.5, 3.5, -10]),
        *sym(cube("holm_r", HOLZ, [4, 6, -10], [5.2, 7.2, 18])),
        *sym(cube("stuetze_r", ASPHALT, [4, 0, 4], [5, 5, 5])),
        *sym(cube("griff_r", TINTE, [4, 6, 15], [5.2, 7.2, 18])),
        cube("kelle", BETON, [1, 12.5, 1], [2, 13, 6]),
    ]


def planter():
    """Blumenkübel aus Terrakotta mit bunten Blüten, Deko ohne Kollision."""
    c = [
        cube("kuebel", BRAUN, [-4.5, 0, -4.5], [4.5, 7, 4.5]),
        cube("rand", WAFFEL, [-5, 7, -5], [5, 8, 5]),
        cube("erde", SCHOKO, [-4, 7.5, -4], [4, 8.2, 4]),
        cube("laub", GRUEN, [-4, 8.2, -4], [4, 11, 4]),
        cube("laub_oben", HELLGRUEN, [-2.5, 11, -2.5], [2.5, 12.5, 2.5]),
    ]
    for k, (x, z, col) in enumerate(((-3, -3, ERDBEERE), (2, -2, GOLD), (-1, 2, "a35fe0"), (2.5, 2.5, SAHNE), (0, 0, ERDBEERE_H))):
        c.append(cube(f"bluete{k}", col, [x - 1, 11 + (k % 2), z - 1], [x + 1, 12.5 + (k % 2), z + 1]))
    return c


def buoy():
    """Boje an Land, rot-weiß gestreift, mit Ring oben, Deko ohne Kollision."""
    return [
        cube("fuss", ERDBEERE_D, [-4, 0, -4], [4, 2, 4]),
        cube("band1", ERDBEERE, [-5, 2, -5], [5, 6, 5]),
        cube("band2", SAHNE, [-4.5, 6, -4.5], [4.5, 10, 4.5]),
        cube("band3", ERDBEERE, [-3.5, 10, -3.5], [3.5, 14, 3.5]),
        cube("mast", ASPHALT, [-0.6, 14, -0.6], [0.6, 20, 0.6]),
        cube("ring", GOLD, [-2, 20, -0.4], [2, 22.5, 0.4]),
    ]


def fishing_net():
    """Fischernetz-Haufen mit Korkschwimmern und Tau, Deko ohne Kollision."""
    c = [
        cube("haufen", "145a63", [-10, 0, -7], [10, 3, 7]),
        cube("haufen2", MEER, [-7, 3, -5], [6, 5, 4]),
        cube("haufen3", "145a63", [-4, 5, -3], [3, 6.5, 2]),
        cube("tau", WAFFEL, [-12, 0, 5], [4, 1.2, 6.2]),
        cube("tau_rolle", WAFFEL, [6, 0, 2], [11, 2.5, 7]),
    ]
    for k, (x, y, z) in enumerate(((-8, 3, -6), (-2, 5, -5), (4, 5, -4), (7, 3, 0), (-5, 6.5, 0))):
        c.append(cube(f"kork{k}", SIGNAL if k % 2 else GOLD, [x - 1, y, z - 1], [x + 1, y + 1.2, z + 1]))
    return c


def warning_sign():
    """Warnschild „Heiß!“ (gelbes Dreieck als Stufen auf Pfosten), Deko ohne Kollision, Schild nach -Z."""
    c = [
        cube("pfosten", BETON, [-0.8, 0, -0.8], [0.8, 22, 0.8]),
        cube("fuss", ASPHALT, [-3, 0, -3], [3, 1.5, 3]),
    ]
    for k in range(5):  # Dreieck aus Streifen, unten breit
        w = 9 - k * 2
        c.append(cube(f"schild{k}", GOLD, [-w, 22 + k * 2.4, -1.4], [w, 24.4 + k * 2.4, -0.8]))
    c += [
        cube("rand", TINTE, [-9.5, 21.5, -1.5], [9.5, 22, -0.8]),
        cube("ausruf", TINTE, [-0.8, 25.5, -1.6], [0.8, 31, -1.4]),
        cube("ausruf_punkt", TINTE, [-0.8, 23, -1.6], [0.8, 24.6, -1.4]),
    ]
    return c


MODELS = {
    **{f"camping_vorzelt_{n}": awning(*cols) for n, cols in VORZELT.items()},
    "camping_wohnmobil_blau": motorhome(HIMMEL, BLAU),
    "camping_wohnmobil_orange": motorhome(SIGNAL, BRAUN),
    "camping_wohnmobil_gruen": motorhome(GRUEN, DUNKELGRUEN),
    "camping_picknicktisch": picnic_table(),
    "camping_gasflasche": propane(),
    "camping_baumstamm": log(),
    "camping_lagerfeuer": campfire(),
    "camping_gartenzaun": picket(),
    "camping_waescheleine": washing_line(),
    "spielplatz_schaukel": swing(),
    "spielplatz_turm": play_tower(),
    "spielplatz_wippe": seesaw(),
    "garten_bierbank": beer_bench(),
    "garten_giesskanne": watering_can(),
    "garten_schubkarre": wheelbarrow(),
    "garten_blumenkuebel": planter(),
    "hafen_fischkiste": fish_crate(),
    "hafen_boje": buoy(),
    "hafen_netz": fishing_net(),
    "vulkan_warnschild": warning_sign(),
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
