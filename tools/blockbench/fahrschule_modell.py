#!/usr/bin/env python3
"""
Fahrschulwagen (08.12.2026, Plan 6.9) als Blockbench-Datei und glb, gleiche Technik wie fahrzeug_modelle.py:
16 Einheiten = 1 Meter, Boden bei y = 0, Front nach -Z, Beifahrerseite nach +X.

Karosserie `fahrzeug_fahrschule` und Aufsatz des Fahrlehrers `fahrzeug_fahrschule_turm` (Ursprung im Drehpunkt; das Spiel
setzt ihn an TURM, Meter). Eigene Datei, damit parallele Arbeit an fahrzeug_modelle.py nicht kollidiert.

Aufruf:  python3 tools/blockbench/fahrschule_modell.py [ausgabeordner] [--glb=game/assets/modelle]
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from gegner_blockouts import ROOT, cube, sym, model, glb, TINTE, BETON, SAHNE, ERDBEERE, ZITRONE, SIGNAL, HIMMEL
from fahrzeug_modelle import wheel, BLAU, HELLGRAU

# Drehpunkt des Aufsatzes in Metern (x, y über Boden, z), für VehicleController.
TURM = (0.45, 1.75, 0.1)


def driving_school():
    """Kompakter Fahrschulwagen (2,1 x 4,4 m): weiß, blauer Streifen, Dachschild „Fahrschule“, Doppelpedal sichtbar durch die Scheibe."""
    c = [
        cube("unterbau", SAHNE, [-17, 4, -35], [17, 15, 35]),
        cube("schweller", HELLGRAU, [-17.3, 4, -26], [17.3, 7, 26]),
        cube("haube", SAHNE, [-16, 15, -35], [16, 17, -16]),
        cube("heck", SAHNE, [-16, 15, 26], [16, 18, 35]),
        cube("aufbau", SAHNE, [-15, 15, -16], [15, 27, 26]),
        cube("dach", HELLGRAU, [-14, 27, -12], [14, 28, 22]),
        cube("frontscheibe", HIMMEL, [-13, 18, -16.4], [13, 26, -16]),
        cube("heckscheibe", HIMMEL, [-13, 19, 26], [13, 26, 26.4]),
        *sym(cube("scheiben_r", HIMMEL, [15, 18, -12], [15.4, 26, 22])),
        *sym(cube("holm_r", SAHNE, [15.1, 18, 4], [15.6, 26, 6])),
        *sym(cube("streifen_r", BLAU, [17, 9, -34], [17.4, 12, 34])),
        cube("streifen_haube", BLAU, [-3, 17, -35], [3, 17.4, -16]),
        cube("grill", TINTE, [-9, 7, -35.4], [9, 12, -35]),
        cube("stossstange_v", BETON, [-17.5, 4, -36.5], [17.5, 7, -34.5]),
        cube("stossstange_h", BETON, [-17.5, 4, 34.5], [17.5, 7, 36.5]),
        *sym(cube("scheinwerfer_r", ZITRONE, [10, 10, -35.6], [15, 13, -35])),
        *sym(cube("rueckleuchte_r", ERDBEERE, [11, 10, 35], [16, 13, 35.6])),
        # Dachschild „Fahrschule“: blaues Dreieck-Schild aus zwei Stufen, weißes Feld, Fuß
        cube("schild_fuss", TINTE, [-2, 28, 2], [2, 30, 6]),
        cube("schild", BLAU, [-12, 30, 3], [12, 36, 5]),
        cube("schild_oben", BLAU, [-7, 36, 3], [7, 39, 5]),
        cube("schild_feld", SAHNE, [-9, 31, 2.8], [9, 34, 5.2]),
        cube("schild_schrift", BLAU, [-7, 32, 2.6], [7, 33, 5.4]),
        # L-Schild am Heck und Doppelpedal hinter der Frontscheibe (Fahrlehrer rechts)
        cube("l_schild", SAHNE, [-6, 9, 35.6], [6, 15, 36]),
        cube("l_buchstabe", ERDBEERE, [-3, 10, 36], [-1, 14, 36.3]),
        cube("l_fuss", ERDBEERE, [-1, 10, 36], [3, 11.5, 36.3]),
        cube("pedal_lehrer", SIGNAL, [5, 16, -15], [9, 18, -13]),
    ]
    c += wheel("rad_v", 12, 17, -22, 5.5) + wheel("rad_h", 12, 17, 22, 5.5)
    return c


def driving_school_turret():
    """Fahrlehrer am Beifahrerfenster: Kelle mit rundem Schild und Kegel-Werfer (Rohr nach -Z)."""
    return [
        cube("ring", HELLGRAU, [-4, -1, -4], [4, 1, 4]),
        cube("kasten", BLAU, [-3, 1, -3], [3, 6, 4]),
        cube("rohr", SIGNAL, [-1.8, 2, -14], [1.8, 5.6, -3]),
        cube("rohr_ring", SAHNE, [-2.2, 1.6, -10], [2.2, 6, -8.5]),
        cube("muendung", SIGNAL, [-2.4, 1.4, -15.5], [2.4, 6.2, -14]),
        cube("kelle_stiel", TINTE, [3, 4, 0], [4, 14, 1]),
        cube("kelle", SAHNE, [1, 14, -0.5], [7, 20, 1.5]),
        cube("kelle_rand", ERDBEERE, [1.5, 14.5, -0.8], [6.5, 19.5, -0.5]),
    ]


MODELS = {
    "fahrzeug_fahrschule": driving_school(),
    "fahrzeug_fahrschule_turm": driving_school_turret(),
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
