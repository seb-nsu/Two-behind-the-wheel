#!/usr/bin/env python3
"""
Zwischenbosse je Biom (19.12.2026) als Blockbench-Dateien und glb, gleiche Technik wie boss_modelle.py:
eine Textur (32-Farben-Palette), ein Palettenpixel je Fläche, 16 Einheiten = 1 Meter, Boden bei y = 0, Front nach -Z.

  boss_waschbaer     Waschbär Langfinger (Camping): Banditenmaske, Ringelschwanz, Beutesack auf dem Rücken
  boss_maehroboter   Mähroboter Robbi (Kleingarten): grünes Gehäuse, Not-Aus-Knopf oben, Antenne
  boss_fischhaendler Hein und Fiete (Hafen): Fischerhemd, Gummischürze, Elbsegler, Fisch in der Hand (ein Modell,
                     das Spiel färbt Fiete etwas anders)
  boss_gespenst      Buhuu, das Geisterbahn-Gespenst (Vulkan): Bettlaken mit Fransen und Laterne, schwebt

Aufruf:  python3 tools/blockbench/zwischenboss_modelle.py [ausgabeordner] [--glb=game/assets/modelle]
Danach in Blockbench öffnen, prüfen, nacharbeiten und als glTF exportieren (docs/WERKZEUGE.md).
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from gegner_blockouts import (ROOT, cube, sym, model, glb, TINTE, SCHATTEN, ASPHALT, BETON, SAHNE, SCHOKO, WAFFEL, HELLSAND,
                              HAUT, ERDBEERE, ERDBEERE_H, MEER, GOLD, ZITRONE, SIGNAL, HIMMEL, EIS)

NACHT, BLAU, GRUEN, HELLGRUEN, DUNKELGRUEN, HELLGRAU = "23306e", "3f6fe0", "6fae3a", "b8e07a", "2f5d2e", "e3dfe8"


def waschbaer():
    """Waschbär Langfinger, knapp 3 m lang, auf allen vieren, mit Beutesack."""
    return [
        *sym(cube("bein_vorn_r", SCHATTEN, [6, 0, -16], [11, 10, -10]), cube("bein_hinten_r", SCHATTEN, [6, 0, 8], [11, 10, 14])),
        *sym(cube("pfote_vorn_r", TINTE, [6, 0, -17], [11, 2, -15])),
        cube("koerper", ASPHALT, [-12, 8, -18], [12, 28, 16]),
        cube("bauch", HELLGRAU, [-9, 7, -15], [9, 10, 12]),
        cube("kopf", ASPHALT, [-10, 14, -32], [10, 32, -16]),
        cube("schnauze", HELLGRAU, [-5, 14, -38], [5, 22, -30]),
        cube("nase", TINTE, [-2, 19, -39], [2, 22, -37]),
        cube("maske", TINTE, [-10.5, 23, -32.5], [10.5, 27, -26]),
        cube("brauen", HELLGRAU, [-10.2, 27, -32.4], [10.2, 28.5, -26]),
        *sym(cube("auge_r", SAHNE, [4, 24, -33], [7.5, 26.5, -32.6]), cube("pupille_r", TINTE, [5, 24.5, -33.2], [6.5, 26, -33])),
        *sym(cube("ohr_r", ASPHALT, [6, 32, -24], [10, 37, -20]), cube("ohr_innen_r", TINTE, [7, 33, -24.2], [9, 36, -24])),
        cube("schwanz_1", ASPHALT, [-4, 16, 16], [4, 24, 22]),
        cube("schwanz_2", SCHATTEN, [-4, 17, 22], [4, 25, 26]),
        cube("schwanz_3", ASPHALT, [-4, 18, 26], [4, 26, 31]),
        cube("schwanz_4", SCHATTEN, [-4, 19, 31], [4, 27, 35]),
        cube("schwanz_spitze", ASPHALT, [-3.5, 20, 35], [3.5, 27, 39]),
        cube("sack", WAFFEL, [-8, 28, -6], [8, 39, 9]),
        cube("sack_knoten", SCHOKO, [-2, 39, -1], [2, 42, 3]),
        cube("sack_flicken", HELLSAND, [-8.3, 31, -2], [-8, 35, 3]),
        cube("kanister", ERDBEERE, [3, 36, 2], [9, 43, 7]),
        cube("kanister_deckel", GOLD, [5, 43, 3.5], [7, 44.5, 5.5]),
    ]


def maehroboter():
    """Mähroboter Robbi, 3,5 m breit, flach, mit Not-Aus-Knopf und Antenne."""
    return [
        *sym(cube("rad_vorn_r", TINTE, [26, 0, -18], [30, 14, -6]), cube("rad_hinten_r", TINTE, [26, 0, 6], [30, 14, 18])),
        *sym(cube("nabe_vorn_r", GOLD, [30, 5, -14], [30.5, 9, -10]), cube("nabe_hinten_r", GOLD, [30, 5, 10], [30.5, 9, 14])),
        cube("schuerze", ASPHALT, [-24, 1, -24], [24, 4, 22]),
        cube("gehaeuse", GRUEN, [-26, 4, -22], [26, 18, 22]),
        cube("deckel", HELLGRUEN, [-22, 18, -18], [22, 24, 18]),
        cube("stossfaenger", ASPHALT, [-26, 2, -26], [26, 10, -22]),
        cube("anzeige", TINTE, [-12, 11, -22.6], [12, 17, -22]),
        *sym(cube("auge_r", EIS, [4, 13, -22.8], [8, 16, -22.6])),
        cube("warnstreifen", ZITRONE, [-26.2, 10, -22.4], [26.2, 11.5, -22]),
        cube("notaus_ring", ZITRONE, [-5, 24, -5], [5, 25.5, 5]),
        cube("notaus", ERDBEERE, [-3.5, 25.5, -3.5], [3.5, 29, 3.5]),
        cube("antenne", ASPHALT, [14, 24, 10], [15, 36, 11]),
        cube("antenne_spitze", ERDBEERE, [13.5, 36, 9.5], [15.5, 38, 11.5]),
        cube("schnittgut", DUNKELGRUEN, [-18, 24, 8], [-8, 26, 16]),
        cube("schnittgut_2", GRUEN, [-16, 26, 10], [-10, 27, 14]),
        *sym(cube("ladekontakt_r", GOLD, [8, 4, 22], [12, 8, 23])),
    ]


def fischhaendler():
    """Hein bzw. Fiete, 3 m groß: Fischerhemd, Gummischürze, Elbsegler, Fisch in der rechten Hand."""
    stripes = [cube(f"streifen_{k}", BLAU, [-9.2, y, -5.2], [9.2, y + 2, 5.2]) for k, y in enumerate((21, 26, 31))]
    return [
        *sym(cube("stiefel_r", TINTE, [2, 0, -5], [7, 9, 4])),
        cube("hose", NACHT, [-7, 9, -4], [7, 18, 4]),
        cube("hemd", SAHNE, [-9, 18, -5], [9, 34, 5]),
        *stripes,
        cube("schuerze", SIGNAL, [-8, 10, -5.7], [8, 31, -5.2]),
        *sym(cube("traeger_r", SIGNAL, [5, 31, -5.6], [7, 34, -5.2])),
        *sym(cube("arm_r", SAHNE, [9, 20, -3], [13, 33, 3]), cube("hand_r", HAUT, [9, 16, -3], [13, 20, 3])),
        cube("fisch", HIMMEL, [10, 6, -6], [12, 17, -1]),
        cube("fisch_bauch", HELLGRAU, [10.1, 7, -6.2], [11.9, 14, -5.8]),
        cube("fisch_schwanz", MEER, [9.5, 3, -6], [12.5, 6, -1]),
        cube("kopf", HAUT, [-6, 34, -6], [6, 46, 6]),
        cube("bart", HELLGRAU, [-6.5, 33, -6.6], [6.5, 39, -3]),
        cube("nase", ERDBEERE_H, [-1.5, 39, -7.5], [1.5, 42, -6]),
        *sym(cube("auge_r", TINTE, [2, 42, -6.2], [4, 43.5, -6])),
        cube("muetze", NACHT, [-6.5, 46, -6.5], [6.5, 50, 6.5]),
        cube("schirm", TINTE, [-6.5, 46, -10], [6.5, 47, -6.5]),
        cube("abzeichen", GOLD, [-1.5, 47.5, -6.7], [1.5, 49, -6.5]),
        cube("pfeife", SCHOKO, [3, 37, -10], [4.5, 38.5, -6]),
        cube("pfeife_kopf", SCHOKO, [3, 38.5, -11], [5, 41, -9]),
        cube("netz", HELLSAND, [-10, 28, 4], [10, 36, 9]),
        cube("netz_kork", GOLD, [-3, 33, 9], [3, 36, 10]),
    ]


def gespenst():
    """Buhuu, 3,5 m hohes Bettlaken mit Fransen, erhobenen Armen und Geisterbahn-Laterne. Schwebt (das Spiel hebt es an)."""
    return [
        cube("laken", SAHNE, [-14, 0, -12], [14, 40, 12]),
        cube("saum", HELLGRAU, [-14.2, 0, -12.2], [14.2, 3, 12.2]),
        *sym(cube("franse_vorn_r", SAHNE, [8, -6, -12], [14, 0, -6]), cube("franse_hinten_r", SAHNE, [2, -5, 6], [9, 0, 12])),
        cube("franse_mitte", SAHNE, [-3, -7, -12], [3, 0, -5]),
        cube("kopf", SAHNE, [-11, 40, -10], [11, 52, 10]),
        cube("kuppe", SAHNE, [-7, 52, -7], [7, 56, 7]),
        *sym(cube("auge_r", TINTE, [3, 42, -10.6], [7, 48, -10])),
        cube("mund", TINTE, [-4, 33, -12.6], [4, 38, -12]),
        cube("zunge", ERDBEERE, [-2, 33, -12.8], [2, 35, -12.6]),
        *sym(cube("arm_r", SAHNE, [14, 24, -6], [22, 30, 2]), cube("haende_r", HELLGRAU, [20, 30, -6], [23, 34, 2])),
        cube("laterne_buegel", TINTE, [-22, 18, -3], [-21, 24, -2]),
        cube("laterne", ZITRONE, [-24, 12, -5], [-19, 18, 0]),
        cube("laterne_dach", SCHATTEN, [-24.5, 18, -5.5], [-18.5, 19, 0.5]),
        cube("flicken", HELLGRAU, [6, 14, 12], [11, 20, 12.3]),
        cube("ticket", GOLD, [-10, 20, -12.4], [-5, 24, -12.1]),
    ]


MODELS = {
    "boss_waschbaer": waschbaer(),
    "boss_maehroboter": maehroboter(),
    "boss_fischhaendler": fischhaendler(),
    "boss_gespenst": gespenst(),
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
