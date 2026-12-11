#!/usr/bin/env python3
"""
Fahrzeug-Modelle (07.12.2026): Müllwagen, Rasenmäher-Traktor und Hochzeitslimousine als Blockbench-Dateien und glb,
seit 08.12.2026 auch Pizza-Roller mit Beiwagen und Feuerwehr-Oldtimer,
gleiche Technik wie strand_modelle.py: eine Textur (32-Farben-Palette), ein Palettenpixel je Fläche, 16 Einheiten =
1 Meter, Boden bei y = 0, Front nach -Z, Beifahrerseite nach +X (wie fahrzeug_eiswagen).

Je Wagen zwei Dateien wie beim Eiswagen: die Karosserie (`fahrzeug_<name>`) und der drehbare Aufsatz des Schützen
(`fahrzeug_<name>_turm`). Der Aufsatz hat seinen Ursprung im Drehpunkt; das Spiel setzt ihn an `TURM[name]` (Meter).

Aufruf:  python3 tools/blockbench/fahrzeug_modelle.py [ausgabeordner] [--glb=game/assets/modelle]
Danach in Blockbench öffnen, prüfen, nacharbeiten und als glTF exportieren (docs/WERKZEUGE.md).
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from gegner_blockouts import (ROOT, cube, sym, model, glb, TINTE, SCHATTEN, ASPHALT, BETON, SAHNE, SCHOKO, HOLZ, HAUT,
                              ERDBEERE, ERDBEERE_D, ERDBEERE_H, GOLD, ZITRONE, SIGNAL, HIMMEL, HIMMEL_H)

BLAU, DUNKELGRUEN, GRUEN, HELLGRUEN, HELLGRAU = "3f6fe0", "2f5d2e", "6fae3a", "b8e07a", "e3dfe8"
TANNE = "145a63"
B_DUNKEL = "23306e"

# Drehpunkt des Schützen-Aufsatzes je Wagen in Metern (x, y über Boden, z), für VehicleController.
TURM = {
    "muellwagen": (0.75, 2.5, -1.9),
    "traktor": (0.0, 2.1, 1.55),
    "limousine": (0.0, 1.9, 0.9),
    "pizzaroller": (1.05, 1.15, 0.2),
    "feuerwehr": (0.0, 2.65, -0.5),
}


def wheel(name, x0, x1, z, r, hub=BETON):
    """Rad als Würfel (Seitenansicht quadratisch) mit Nabe außen; x0 < x1 auf der rechten Seite, gespiegelt links."""
    out = x1 + 0.4
    return sym(cube(f"{name}_r", TINTE, [x0, 0, z - r], [x1, 2 * r, z + r]),
               cube(f"{name}_nabe_r", hub, [x1, r - r / 3, z - r / 3], [out, r + r / 3, z + r / 3]))


def garbage_truck():
    """Müllwagen (2,6 x 6 m): grüne Kabine, hoher Aufbau mit orangem Streifen, Schüttung hinten, Räumschild, drei Tonnen."""
    c = [
        cube("rahmen", SCHATTEN, [-17, 7, -42], [17, 12, 44]),
        # Kabine
        cube("kabine", GRUEN, [-19, 12, -44], [19, 38, -22]),
        cube("kabine_dach", DUNKELGRUEN, [-19, 38, -43], [19, 40, -22]),
        cube("scheibe", HIMMEL, [-16, 25, -44.4], [16, 35, -44]),
        *sym(cube("seitenfenster_r", HIMMEL, [19, 25, -40], [19.4, 35, -28])),
        cube("grill", TINTE, [-14, 13, -44.4], [14, 22, -44]),
        *sym(cube("scheinwerfer_r", ZITRONE, [10, 15, -44.6], [16, 19, -44])),
        cube("stossstange", ASPHALT, [-20, 8, -46], [20, 13, -43]),
        cube("schild", GOLD, [-26, 3, -50], [26, 14, -47]),
        cube("schild_kante", TINTE, [-26, 3, -50.4], [26, 5, -47]),
        *sym(cube("schild_halter_r", ASPHALT, [10, 6, -47], [13, 10, -45])),
        cube("rundumleuchte", SIGNAL, [-3, 40, -35], [3, 44, -29]),
        *sym(cube("spiegel_r", TINTE, [19, 28, -42], [23, 34, -41])),
        # Aufbau
        cube("aufbau", DUNKELGRUEN, [-20, 12, -21], [20, 48, 30]),
        cube("aufbau_dach", GRUEN, [-19, 48, -20], [19, 50, 29]),
        cube("streifen", SIGNAL, [-20.3, 24, -21], [20.3, 28, 30]),
        *[cube(f"rippe{k}", GRUEN, [-20.4, 12, -14 + k * 11], [20.4, 48, -12 + k * 11]) for k in range(4)],
        # Schüttung hinten
        cube("schuettung", ASPHALT, [-18, 10, 30], [18, 44, 44]),
        cube("schuettung_maul", TINTE, [-15, 12, 44], [15, 26, 44.5]),
        cube("schuettung_kante", SIGNAL, [-18, 26, 43], [18, 28, 45]),
        *sym(cube("rueckleuchte_r", ERDBEERE, [14, 30, 44], [17, 36, 44.5])),
        cube("trittbrett", BETON, [-16, 6, 44], [16, 8, 50]),
        # Tonnen an der Beifahrerseite (gelb, grün, blau wie die Mützen der Zwerge)
        *[x for k, col in enumerate((GOLD, GRUEN, BLAU)) for x in (
            cube(f"tonne{k}", col, [21, 6, -12 + k * 11], [29, 20, -3 + k * 11]),
            cube(f"tonne{k}_deckel", TINTE, [20.5, 20, -12.5 + k * 11], [29.5, 22, -2.5 + k * 11]),
        )],
        cube("tonnen_halter", ASPHALT, [20, 10, -13], [21, 14, 20]),
    ]
    c += wheel("rad_v", 14, 20, -30, 8) + wheel("rad_m", 14, 20, 16, 8) + wheel("rad_h", 14, 20, 33, 8)
    return c


def garbage_turret():
    """Dosen-Schleuder am Beifahrerfenster: Drehteller und Rohr nach -Z."""
    return [
        cube("teller", ASPHALT, [-5, -2, -5], [5, 2, 5]),
        cube("korb", BETON, [-4, 2, -2], [4, 8, 6]),
        cube("rohr", GOLD, [-2.5, 3, -18], [2.5, 7, -2]),
        cube("muendung", TINTE, [-3, 2.5, -19], [3, 7.5, -17]),
        cube("dose", ERDBEERE, [-1.5, 8, 0], [1.5, 12, 3]),
    ]


def tractor():
    """Aufsitzmäher (2,6 x 4,6 m): Mähwerk vorn, grüne Haube, große Hinterräder, Sitz, Grasfangkorb hinten."""
    c = [
        cube("rahmen", SCHATTEN, [-10, 6, -30], [10, 10, 16]),
        # Mähwerk vorn, so breit wie die Ramm-Hitbox
        cube("maehwerk", ASPHALT, [-21, 2, -40], [21, 7, -22]),
        cube("maehwerk_streifen", SIGNAL, [-21.3, 4, -40.3], [21.3, 6, -22]),
        cube("maehwerk_auswurf", ASPHALT, [21, 3, -34], [26, 6, -26]),
        *sym(cube("stuetzrad_r", TINTE, [17, 0, -42], [20, 3, -39])),
        # Haube und Motor
        cube("haube", GRUEN, [-12, 10, -32], [12, 24, -8]),
        cube("haube_kante", DUNKELGRUEN, [-12.3, 22, -32.3], [12.3, 24.3, -8]),
        cube("grill", TINTE, [-9, 12, -32.4], [9, 21, -32]),
        *sym(cube("scheinwerfer_r", ZITRONE, [5, 18, -32.6], [10, 21, -32])),
        cube("auspuff", ASPHALT, [8, 24, -16], [10, 32, -14]),
        cube("armaturen", DUNKELGRUEN, [-10, 10, -8], [10, 26, -4]),
        cube("lenksaeule", ASPHALT, [-1, 24, -8], [1, 32, -5]),
        cube("lenkrad", TINTE, [-6, 31, -9], [6, 33, -4]),
        # Sitz
        cube("sitzkasten", DUNKELGRUEN, [-11, 10, -4], [11, 20, 14]),
        cube("sitz", TINTE, [-8, 20, 0], [8, 24, 11]),
        cube("lehne", TINTE, [-8, 24, 10], [8, 34, 13]),
        *sym(cube("kotfluegel_r", GRUEN, [11, 18, -2], [21, 21, 16])),
        # Grasfangkorb hinten
        cube("korb", HELLGRUEN, [-14, 10, 16], [14, 30, 34]),
        cube("korb_rahmen", DUNKELGRUEN, [-14.3, 28, 15.7], [14.3, 31, 34.3]),
        *[cube(f"korb_gitter{k}", GRUEN, [-14.2, 12, 18 + k * 5], [14.2, 28, 19 + k * 5]) for k in range(4)],
        cube("korb_griff", ASPHALT, [-6, 22, 34], [6, 24, 37]),
        cube("korb_stutzen", DUNKELGRUEN, [-6, 14, 13], [6, 22, 17]),
        cube("anhaengerkupplung", ASPHALT, [-2, 6, 34], [2, 9, 40]),
    ]
    c += wheel("rad_v", 10, 15, -20, 5, hub=GOLD) + wheel("rad_h", 12, 20, 6, 9, hub=GOLD)
    return c


def tractor_turret():
    """Laubbläser-Rohr auf dem Grasfangkorb: Halter, grünes Gebläse, Rohr nach -Z."""
    return [
        cube("halter", ASPHALT, [-3, -3, -3], [3, 0, 3]),
        cube("geblaese", GRUEN, [-4, 0, -2], [4, 7, 6]),
        cube("rohr", SIGNAL, [-2, 2, -16], [2, 6, -2]),
        cube("duese", TINTE, [-2.5, 1.5, -17.5], [2.5, 6.5, -16]),
        cube("schalter", ZITRONE, [-1, 7, 2], [1, 9, 4]),
    ]


def limousine():
    """Hochzeitslimousine (2,4 x 6,8 m): weiß, lang, getönte Scheiben, Schiebedach, Schleifen, Dosenkette am Heck."""
    c = [
        cube("unterbau", SAHNE, [-18, 5, -50], [18, 17, 50]),
        cube("schweller", HELLGRAU, [-18.3, 5, -40], [18.3, 8, 40]),
        cube("haube", SAHNE, [-17, 17, -50], [17, 19, -24]),
        cube("kofferraum", SAHNE, [-17, 17, 36], [17, 20, 50]),
        cube("aufbau", SAHNE, [-16, 17, -24], [16, 31, 36]),
        cube("dach", HELLGRAU, [-15, 31, -20], [15, 32, 32]),
        cube("frontscheibe", HIMMEL, [-14, 20, -24.4], [14, 30, -24]),
        cube("heckscheibe", HIMMEL, [-14, 21, 36], [14, 30, 36.4]),
        *sym(cube("scheiben_r", TINTE, [16, 21, -20], [16.4, 30, 32])),
        *[x for k in range(3) for x in sym(cube(f"holm{k}_r", SAHNE, [16.1, 21, -6 + k * 13], [16.6, 30, -4 + k * 13]))],
        cube("schiebedach", TINTE, [-9, 31.5, 4], [9, 32.3, 20]),
        cube("grill", BETON, [-10, 8, -50.4], [10, 15, -50]),
        cube("stossstange_v", BETON, [-18.5, 5, -51.5], [18.5, 8, -49.5]),
        cube("stossstange_h", BETON, [-18.5, 5, 49.5], [18.5, 8, 51.5]),
        *sym(cube("scheinwerfer_r", ZITRONE, [11, 11, -50.6], [16, 15, -50])),
        *sym(cube("rueckleuchte_r", ERDBEERE, [12, 11, 50], [17, 15, 50.6])),
        cube("stern", BETON, [-1, 19, -49], [1, 22, -47]),
        # Schleifen und Blumen
        *sym(cube("band_r", ERDBEERE_H, [8, 19, -48], [10, 19.6, -26]), cube("band_spiegel_r", ERDBEERE_H, [16, 22, -22], [20, 24, -21])),
        cube("schleife", ERDBEERE_H, [-5, 19, -36], [5, 22, -31]),
        cube("schleife_mitte", ERDBEERE, [-1.5, 19.5, -35], [1.5, 22.5, -32]),
        cube("blumen", ERDBEERE, [-6, 32, -18], [6, 35, -12]),
        cube("blumen_gruen", GRUEN, [-7, 32, -17], [7, 33.5, -13]),
        cube("schild", ERDBEERE_H, [-10, 9, 51.5], [10, 15, 52]),
        cube("schild_schrift", SAHNE, [-8, 11, 52], [8, 13, 52.2]),
        # Dosenkette am Heck
        *sym(cube("schnur_r", ASPHALT, [4, 6, 51], [5, 7, 66])),
        *[cube(f"dose{k}", BETON if k % 2 else HELLGRAU, [-9 + k * 4.5, 0, 58 + (k % 2) * 5], [-6 + k * 4.5, 4, 62 + (k % 2) * 5]) for k in range(5)],
    ]
    c += wheel("rad_v", 13, 18, -34, 6) + wheel("rad_h", 13, 18, 34, 6)
    return c


def limousine_turret():
    """Schütze im Schiebedach: Blumenkorb mit Reis-Kanone (Rohr nach -Z, im Spiel zeigt es meist nach hinten)."""
    return [
        cube("ring", HELLGRAU, [-5, -1, -5], [5, 1, 5]),
        cube("korb", HOLZ, [-4, 1, -3], [4, 7, 5]),
        cube("reis", SAHNE, [-3, 7, -2], [3, 8, 4]),
        cube("rosen", ERDBEERE, [-3.5, 7, 2], [-0.5, 10, 5]),
        cube("rohr", ERDBEERE_H, [-2, 3, -15], [2, 7, -3]),
        cube("muendung", SAHNE, [-2.5, 2.5, -16.5], [2.5, 7.5, -15]),
    ]


def pizza_scooter():
    """Pizza-Roller mit Beiwagen (2,3 x 3,6 m): roter Roller links der Mitte mit Lieferbox, Beiwagen rechts mit Pizza-Ofen."""
    c = [
        # Roller (Mitte bei x = -0,5 m)
        cube("trittbrett", SAHNE, [-13, 6, -14], [-3, 9, 10]),
        cube("beinschild", ERDBEERE, [-13, 6, -20], [-3, 26, -14]),
        cube("beinschild_kante", SAHNE, [-13.3, 24, -20.3], [-2.7, 26.3, -14]),
        cube("lenksaeule", SAHNE, [-10, 26, -20], [-6, 34, -16]),
        cube("lenker", TINTE, [-18, 33, -19], [2, 35, -17]),
        cube("scheinwerfer", ZITRONE, [-10.5, 28, -21], [-5.5, 32, -20]),
        cube("spiegel", BETON, [-17, 35, -19], [-15, 39, -18]),
        cube("kotfluegel_v", ERDBEERE, [-11, 10, -29], [-5, 13, -18]),
        cube("rad_v", TINTE, [-10, 0, -28], [-6, 10, -18]),
        cube("nabe_v", BETON, [-10.4, 3, -25], [-5.6, 7, -21]),
        cube("heck", ERDBEERE, [-14, 8, 6], [-2, 22, 26]),
        cube("heck_streifen", SAHNE, [-14.3, 14, 6], [-1.7, 16, 26]),
        cube("sitz", TINTE, [-13, 22, 2], [-3, 25, 19]),
        cube("rad_h", TINTE, [-11, 0, 15], [-5, 10, 25]),
        cube("auspuff", BETON, [-3, 4, 14], [0, 7, 28]),
        cube("rueckleuchte", ERDBEERE_H, [-11, 18, 26], [-5, 21, 26.5]),
        # Lieferbox auf dem Gepäckträger
        cube("lieferbox", SAHNE, [-15, 25, 12], [-1, 37, 27]),
        cube("lieferbox_deckel", ERDBEERE, [-15.3, 37, 11.7], [-0.7, 39, 27.3]),
        cube("lieferbox_logo_l", ZITRONE, [-15.4, 28, 15], [-15, 34, 24]),
        cube("lieferbox_logo_r", ZITRONE, [-1, 28, 15], [-0.6, 34, 24]),
        # Beiwagen rechts (+X), Mitte bei x = 1,05 m
        cube("strebe_v", ASPHALT, [-3, 6, -8], [8, 8, -5]),
        cube("strebe_h", ASPHALT, [-3, 6, 10], [8, 8, 13]),
        cube("beiwagen", SAHNE, [6, 5, -14], [28, 17, 20]),
        cube("beiwagen_nase", SAHNE, [8, 5, -22], [26, 13, -14]),
        cube("beiwagen_streifen", ERDBEERE, [27.8, 10, -14], [28.3, 13, 20]),
        cube("beiwagen_kante", ERDBEERE, [5.7, 16, -14.3], [28.3, 18, 20.3]),
        cube("windschild", HIMMEL_H, [9, 17, -13], [25, 23, -12]),
        cube("rad_b", TINTE, [28, 0, -2], [32, 9, 7]),
        cube("kotfluegel_b", ERDBEERE, [27.5, 9, -3], [32.5, 11, 8]),
        # Pizza-Ofen hinten im Beiwagen, Glut leuchtet nach vorn zum Schützen
        cube("ofen", BETON, [9, 17, 9], [25, 29, 19]),
        cube("ofen_kuppel", ASPHALT, [11, 29, 10], [23, 32, 18]),
        cube("ofentuer", TINTE, [12, 19, 8.6], [22, 26, 9]),
        cube("glut", SIGNAL, [13, 20, 8.4], [21, 23, 8.6]),
        cube("schornstein", ASPHALT, [20, 32, 13], [23, 40, 16]),
        cube("pizzen", GOLD, [10, 17, -4], [18, 20, 4]),
    ]
    return c


def pizza_turret():
    """Koch im Beiwagen: Mütze und Pizzaschieber (nach -Z, im Spiel meist zur rechten Seite)."""
    return [
        cube("ring", ASPHALT, [-5, -1, -5], [5, 1, 5]),
        cube("koch", SAHNE, [-3.5, 1, -2], [3.5, 9, 4]),
        cube("schuerze", ERDBEERE, [-3.6, 1, -2.4], [3.6, 6, -2]),
        cube("kopf", HAUT, [-2.5, 9, -1.5], [2.5, 13, 3.5]),
        cube("muetze", SAHNE, [-3, 13, -2], [3, 18, 4]),
        cube("stiel", HOLZ, [-0.8, 5, -16], [0.8, 6.5, -2]),
        cube("schieber", HOLZ, [-5, 4.5, -24], [5, 6, -16]),
        cube("pizza", GOLD, [-4, 6, -23], [4, 7, -17]),
        cube("peperoni", ERDBEERE_D, [-2, 7, -21], [1, 7.4, -18]),
    ]


def fire_engine():
    """Feuerwehr-Oldtimer (2,4 x 6,6 m): dunkelrot (seit 11.12.2026, Pink bleibt dem Eiswagen), Haube mit Messingkühler, offene Kabine mit Glocke, Aufbau, Holzleiter."""
    c = [
        cube("rahmen", SCHATTEN, [-16, 6, -52], [16, 10, 52]),
        cube("haube", ERDBEERE_D, [-12, 10, -52], [12, 26, -30]),
        cube("haube_falz", TINTE, [-0.5, 26, -52], [0.5, 26.4, -30]),
        cube("kuehler", GOLD, [-11, 11, -52.6], [11, 26, -52]),
        cube("kuehlergrill", B_DUNKEL, [-9, 13, -53], [9, 24, -52.6]),
        *sym(cube("scheinwerfer_r", ZITRONE, [12, 20, -51], [17, 25, -46]),
             cube("kotfluegel_v_r", SCHATTEN, [12, 12, -50], [20, 15, -28]),
             cube("trittbrett_r", BETON, [17, 8, -28], [21, 10, -12])),
        # Offene Kabine mit Windschutzscheibe, Glocke und Blaulicht
        cube("kabine", ERDBEERE_D, [-17, 10, -30], [17, 24, -14]),
        cube("scheibe", HIMMEL_H, [-15, 26, -30.5], [15, 36, -29.5]),
        cube("scheiben_rahmen", GOLD, [-15.5, 36, -31], [15.5, 37, -29]),
        cube("sitzbank", TINTE, [-15, 24, -22], [15, 28, -15]),
        cube("lenkrad", TINTE, [-11, 28, -28], [-3, 30, -25]),
        cube("glocke", GOLD, [12, 30, -34], [17, 35, -31]),
        cube("glocke_halter", ASPHALT, [14, 26, -32.5], [15, 30, -31.5]),
        cube("blaulicht", BLAU, [-2.5, 37, -31], [2.5, 41, -28]),
        # Aufbau mit Rollläden und Messing-Zierlinie
        cube("aufbau", ERDBEERE_D, [-18, 10, -14], [18, 32, 50]),
        cube("aufbau_dach", SCHATTEN, [-17, 32, -14], [17, 34, 50]),
        *sym(cube("rolladen_r", BETON, [18, 13, -10], [18.4, 29, 44]),
             cube("zierlinie_r", GOLD, [18.3, 29.5, -14], [18.7, 31, 50]),
             cube("schlauch_r", SAHNE, [18.2, 16, 46], [21, 26, 49])),
        *[x for k in range(4) for x in sym(cube(f"lade{k}_r", ASPHALT, [18.2, 13, -2 + k * 12], [18.6, 29, -1 + k * 12]))],
        # Plattform für den Wasserwerfer hinter der Kabine
        cube("plattform", ASPHALT, [-10, 34, -14], [10, 36, -2]),
        # Holzleiter auf dem Dach (versperrt den Wasserwerfer nach hinten)
        *sym(cube("leiter_holm_r", HOLZ, [7, 36, 2], [9, 38, 58])),
        *[cube(f"sprosse{k}", HOLZ, [-7, 36.3, 5 + k * 7], [7, 37.5, 6.5 + k * 7]) for k in range(8)],
        cube("leiter_bock", ASPHALT, [-10, 34, 40], [10, 36, 44]),
        cube("trittbrett_h", BETON, [-16, 6, 50], [16, 8, 56]),
        *sym(cube("rueckleuchte_r", ERDBEERE_H, [13, 14, 50], [17, 19, 50.6])),
    ]
    c += wheel("rad_v", 14, 19, -38, 8, hub=GOLD) + wheel("rad_h", 14, 19, 36, 8, hub=GOLD)
    return c


def fire_turret():
    """Wasserwerfer: Drehteller, rotes Gehäuse, Messingrohr nach -Z, Handrad."""
    return [
        cube("teller", ASPHALT, [-5, -2, -5], [5, 2, 5]),
        cube("gehaeuse", ERDBEERE_D, [-3.5, 2, -3], [3.5, 9, 4]),
        cube("rohr", GOLD, [-1.5, 4.5, -20], [1.5, 7.5, -3]),
        cube("duese", GOLD, [-2.5, 4, -23], [2.5, 8, -20]),
        cube("handrad", TINTE, [3.5, 3.5, -1], [4.5, 8.5, 4]),
        cube("manometer", SAHNE, [-1.5, 9, 0], [1.5, 11, 2]),
    ]


MODELS = {
    "fahrzeug_muellwagen": garbage_truck(),
    "fahrzeug_muellwagen_turm": garbage_turret(),
    "fahrzeug_traktor": tractor(),
    "fahrzeug_traktor_turm": tractor_turret(),
    "fahrzeug_limousine": limousine(),
    "fahrzeug_limousine_turm": limousine_turret(),
    "fahrzeug_pizzaroller": pizza_scooter(),
    "fahrzeug_pizzaroller_turm": pizza_turret(),
    "fahrzeug_feuerwehr": fire_engine(),
    "fahrzeug_feuerwehr_turm": fire_turret(),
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
