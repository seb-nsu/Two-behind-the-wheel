#!/usr/bin/env python3
"""
Abschlussbosse je Biom (08.12.2026) als Blockbench-Dateien und glb, gleiche Technik wie gegner_blockouts.py:
eine Textur (32-Farben-Palette), ein Palettenpixel je Fläche, 16 Einheiten = 1 Meter, Boden bei y = 0, Front nach -Z.

Bewegte Teile sind eigene Dateien, das Spiel setzt sie zusammen (game/src/Combat/BossRenderer.cs):
  boss_moewenkoenig + boss_moewenkoenig_fluegel (rechter Flügel ab x = 0, links um 180° gedreht)
  boss_grillkoenig + boss_grillkoenig_deckel (Scharnier am Ursprung, klappt beim Überhitzen auf)
  boss_zwergenkoenig
  boss_hafenkrake + boss_hafenkrake_tentakel (sechsmal um den Kopf)
  boss_vulki

Aufruf:  python3 tools/blockbench/boss_modelle.py [ausgabeordner] [--glb=game/assets/modelle]
Danach in Blockbench öffnen, prüfen, nacharbeiten und als glTF exportieren (docs/WERKZEUGE.md).
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from gegner_blockouts import (ROOT, cube, sym, model, glb, TINTE, SCHATTEN, ASPHALT, BETON, SAHNE, SCHOKO, HOLZ, WAFFEL,
                              HAUT, ERDBEERE_D, ERDBEERE, ERDBEERE_H, GOLD, ZITRONE, SIGNAL, HIMMEL, VEILCHEN, VEILCHEN_H, EIS)

NACHT, BLAU, GRUEN, DUNKELGRUEN, HELLGRAU = "23306e", "3f6fe0", "6fae3a", "2f5d2e", "e3dfe8"


def gull_king():
    """König der Möwen, 3,5 m lang: dicke Möwe mit Krone, Hermelin-Umhang und drittem Auge. Flügel extra."""
    return [
        *sym(cube("bein_r", SIGNAL, [4, 0, -2], [7, 12, 1]), cube("zehen_r", SIGNAL, [2, 0, -7], [9, 2, 1])),
        cube("koerper", SAHNE, [-14, 10, -22], [14, 34, 24]),
        cube("bauch", HELLGRAU, [-12, 9, -20], [12, 14, 16]),
        cube("ruecken", BETON, [-13, 33, -12], [13, 36, 22]),
        cube("schwanz", BETON, [-9, 18, 24], [9, 24, 40]),
        cube("schwanz_spitze", TINTE, [-9, 18, 38], [9, 22, 42]),
        cube("kopf", SAHNE, [-11, 24, -40], [11, 44, -20]),
        cube("schnabel", GOLD, [-4, 28, -56], [4, 35, -40]),
        cube("schnabel_haken", GOLD, [-4, 25, -57], [4, 29, -52]),
        cube("schnabel_fleck", ERDBEERE, [-4.2, 28, -52], [4.2, 30, -49]),
        *sym(cube("auge_r", ZITRONE, [9, 35, -36], [11.5, 39, -31]), cube("pupille_r", TINTE, [11, 36, -35], [11.75, 38, -33])),
        cube("braue", SCHATTEN, [-12, 39, -40.5], [12, 42, -34]),
        cube("drittes_auge", ERDBEERE, [-2.5, 42, -38], [2.5, 46, -33]),
        cube("krone", GOLD, [-9, 44, -36], [9, 49, -24]),
        *sym(cube("zacke_vorn_r", ZITRONE, [5, 49, -36], [9, 54, -33]), cube("zacke_hinten_r", ZITRONE, [5, 49, -27], [9, 54, -24])),
        cube("zacke_mitte", ZITRONE, [-2, 49, -36], [2, 56, -33]),
        cube("edelstein", ERDBEERE, [-2, 45, -36.5], [2, 48, -36]),
        cube("umhang", VEILCHEN, [-15, 20, -8], [15, 37, 26]),
        cube("hermelin", SAHNE, [-15.5, 34, -10], [15.5, 38, -6]),
        *sym(cube("hermelin_punkt_r", TINTE, [6, 36, -10.5], [8, 37.5, -10])),
        cube("eisbeute", ERDBEERE_H, [-5, 33, 8], [5, 41, 18]),
        cube("eisbeute_waffel", WAFFEL, [-3, 27, 10], [3, 33, 16]),
    ]


def gull_king_wing():
    """Rechter Flügel, 4 m Spannweite ab der Schulter (x = 0)."""
    return [
        cube("arm", BETON, [0, -2, -14], [24, 2, 12]),
        cube("hand", BETON, [24, -2, -12], [48, 1.5, 8]),
        cube("spitze", TINTE, [48, -2, -10], [62, 1, 4]),
        cube("deckfedern", SAHNE, [0, 1.5, -14], [22, 3, -2]),
        cube("feder1", TINTE, [40, -2.5, 8], [46, 0.5, 14]),
        cube("feder2", ASPHALT, [30, -2.5, 12], [36, 0.5, 18]),
    ]


def grill_king():
    """Grillkönig, 4,6 m: Riesen-Zwerg mit Kochmütze und Krone, Kugelgrill vor dem Bauch, Gasflaschen auf dem Rücken."""
    c = [
        *sym(cube("stiefel_r", TINTE, [4, 0, -8], [16, 8, 8]), cube("bein_r", NACHT, [5, 8, -6], [14, 22, 6])),
        cube("bauch", ERDBEERE_D, [-20, 22, -14], [20, 52, 16]),
        cube("schuerze", SAHNE, [-16, 22, -15], [16, 50, -14]),
        cube("schuerze_fleck", SIGNAL, [-6, 30, -15.5], [2, 36, -15]),
        cube("guertel", TINTE, [-20.5, 30, -14.5], [20.5, 33, 16.5]),
        *sym(cube("arm_r", ERDBEERE_D, [20, 30, -10], [27, 50, 2]), cube("hand_r", HAUT, [20, 24, -26], [27, 31, -18]),
             cube("unterarm_r", ERDBEERE_D, [20, 28, -20], [27, 34, -8])),
        cube("zange_stiel", BETON, [24, 26, -40], [26, 28, -24]),
        cube("zange_spitze", ASPHALT, [23, 22, -44], [27, 28, -40]),
        cube("kopf", HAUT, [-12, 52, -12], [12, 70, 10]),
        cube("nase", ERDBEERE_H, [-3, 58, -16], [3, 64, -12]),
        *sym(cube("auge_r", TINTE, [4, 63, -12.5], [8, 66, -12])),
        cube("bart", SAHNE, [-13, 46, -14], [13, 60, -10]),
        cube("bart_spitze", SAHNE, [-8, 40, -15], [8, 47, -11]),
        cube("schnurrbart", SAHNE, [-10, 59, -14.5], [10, 62, -12]),
        cube("muetze", SAHNE, [-13, 70, -13], [13, 76, 11]),
        cube("muetze_bausch", SAHNE, [-15, 76, -15], [15, 88, 13]),
        cube("krone", GOLD, [-13.5, 70, -13.5], [13.5, 74, 11.5]),
        *sym(cube("zacke_r", ZITRONE, [8, 74, -14], [12, 78, -12])),
        # Kugelgrill vor dem Bauch (Schüssel, Deckel ist ein eigenes Teil), drei Beine, Glut obenauf.
        cube("grill_schuessel", TINTE, [-16, 20, -40], [16, 34, -14]),
        cube("grill_rand", ASPHALT, [-17, 33, -41], [17, 35, -13]),
        cube("glut", SIGNAL, [-14, 34, -38], [14, 35.5, -16]),
        cube("glut_hell", ZITRONE, [-6, 35, -32], [4, 36, -22]),
        cube("rost", BETON, [-15, 36, -39], [15, 36.5, -15]),
        cube("wurst1", ERDBEERE, [-10, 36.5, -34], [-2, 38.5, -31]),
        cube("wurst2", ERDBEERE, [2, 36.5, -28], [10, 38.5, -25]),
        cube("grill_bein_l", ASPHALT, [-14, 0, -36], [-11, 20, -33]),
        cube("grill_bein_r", ASPHALT, [11, 0, -36], [14, 20, -33]),
        cube("grill_bein_v", ASPHALT, [-1.5, 0, -42], [1.5, 20, -39]),
        cube("lueftung", SIGNAL, [-4, 22, -40.5], [4, 25, -40]),
    ]
    for k, x in enumerate((-11, 3)):
        c += [cube(f"gasflasche{k}", ERDBEERE, [x, 26, 16], [x + 8, 52, 24]),
              cube(f"ventil{k}", BETON, [x + 2.5, 52, 18.5], [x + 5.5, 56, 21.5])]
    return c


def grill_king_lid():
    """Grilldeckel 2 m breit, Scharnier am Ursprung (Hinterkante), Griff vorn bei -Z."""
    return [
        cube("deckel", TINTE, [-17, 0, -27], [17, 7, 0]),
        cube("kuppel", TINTE, [-12, 7, -23], [12, 12, -4]),
        cube("glanz", ASPHALT, [-8, 11.5, -19], [-2, 12.5, -10]),
        cube("griff", HOLZ, [-5, 9, -30], [5, 11, -27]),
        cube("schlot", BETON, [-2, 12, -15], [2, 15, -11]),
    ]


def gnome_king():
    """Zwergenkönig, 4,2 m: dicker Zwerg im Königsmantel auf einer Schubkarre als Thron, Harke als Zepter."""
    c = [
        # Schubkarre: Wanne, Rad vorn, Griffe hinten.
        cube("wanne", ERDBEERE, [-20, 6, -18], [20, 20, 22]),
        cube("wanne_rand", ERDBEERE_D, [-21, 19, -19], [21, 21, 23]),
        cube("rad", TINTE, [-3, 0, -30], [3, 12, -18]),
        cube("rad_nabe", BETON, [-3.5, 5, -25], [3.5, 7, -23]),
        *sym(cube("holm_r", HOLZ, [14, 10, -26], [17, 13, 40]), cube("stuetze_r", HOLZ, [14, 0, 18], [17, 10, 21])),
        # König in der Wanne.
        cube("mantel", VEILCHEN, [-18, 20, -12], [18, 48, 18]),
        cube("mantel_saum", SAHNE, [-18.5, 20, -12.5], [18.5, 24, 18.5]),
        cube("hermelin_kragen", SAHNE, [-17, 44, -13], [17, 50, 16]),
        *sym(cube("hermelin_punkt_r", TINTE, [8, 46, -13.5], [10, 48, -13])),
        cube("bauch", ERDBEERE_D, [-12, 22, -14], [12, 40, -12]),
        cube("kopf", HAUT, [-11, 48, -10], [11, 64, 10]),
        cube("nase", ERDBEERE_H, [-3, 53, -14], [3, 59, -10]),
        *sym(cube("auge_r", TINTE, [3.5, 58, -10.5], [7.5, 61, -10]), cube("wange_r", ERDBEERE_H, [6, 53, -10.5], [10, 56, -10])),
        cube("bart", SAHNE, [-12, 34, -13], [12, 55, -9]),
        cube("bart_spitze", SAHNE, [-7, 26, -13.5], [7, 35, -10]),
        cube("schnurrbart", SAHNE, [-9, 54, -13.5], [9, 57, -11]),
        # Hohe Zwergenmütze mit Krone drum.
        cube("muetze1", ERDBEERE, [-11, 64, -10], [11, 72, 10]),
        cube("muetze2", ERDBEERE, [-8, 72, -7], [8, 82, 8]),
        cube("muetze3", ERDBEERE, [-5, 82, -4], [5, 92, 5]),
        cube("muetze4", ERDBEERE, [-2, 92, -1], [2, 98, 3]),
        cube("krone", GOLD, [-12, 64, -11], [12, 69, 11]),
        *sym(cube("zacke_vorn_r", ZITRONE, [6, 69, -11.5], [10, 75, -9]), cube("zacke_seite_r", ZITRONE, [10, 69, -2], [12.5, 75, 2])),
        cube("zacke_mitte", ZITRONE, [-2, 69, -11.5], [2, 77, -9]),
        cube("edelstein", BLAU, [-2, 65, -11.6], [2, 68, -11]),
        *sym(cube("arm_r", VEILCHEN, [18, 30, -10], [25, 46, 4]), cube("hand_r", HAUT, [18, 26, -16], [25, 33, -9])),
        # Harke als Zepter in der rechten Hand.
        cube("harke_stiel", HOLZ, [20.5, 18, -14], [22.5, 80, -12]),
        cube("harke_kopf", GOLD, [14, 80, -15], [29, 83, -11]),
    ]
    for k in range(5):
        x = 15 + k * 3
        c.append(cube(f"zinke{k}", GOLD, [x, 76, -14], [x + 1, 80, -12]))
    return c


def kraken_head():
    """Hafenkrake: Kopf 3,6 m breit, taucht bis zur Wasserlinie (y = 0) auf. Kapitänsmütze, Glupschaugen."""
    return [
        cube("mantel", VEILCHEN, [-28, 0, -22], [28, 52, 28]),
        cube("mantel_kuppe", VEILCHEN, [-22, 52, -16], [22, 64, 22]),
        cube("mantel_spitze", VEILCHEN, [-14, 64, -8], [14, 70, 14]),
        cube("flecken1", VEILCHEN_H, [10, 40, -22.5], [18, 46, -22]),
        cube("flecken2", VEILCHEN_H, [-24, 54, 0], [-18, 60, 8]),
        cube("flecken3", VEILCHEN_H, [16, 58, 4], [22, 62, 12]),
        *sym(
            cube("auge_r", ZITRONE, [5, 20, -24], [21, 36, -22]),
            cube("pupille_r", TINTE, [9, 22, -25], [17, 30, -24]),
            cube("glanz_r", SAHNE, [15, 31, -25], [18, 34, -24]),
            cube("lid_r", VEILCHEN_H, [4, 35, -24.5], [22, 39, -22]),
        ),
        cube("mund", SCHATTEN, [-8, 8, -23], [8, 14, -22]),
        cube("zahn_l", SAHNE, [-6, 11, -23.5], [-3, 14, -23]),
        cube("zahn_r", SAHNE, [3, 11, -23.5], [6, 14, -23]),
        # Kapitänsmütze (aus dem Hafen geklaut), schief auf der Kuppe.
        cube("muetze", SAHNE, [-16, 68, -12], [16, 76, 16]),
        cube("muetze_band", NACHT, [-16.5, 68, -12.5], [16.5, 71, 16.5]),
        cube("schirm", NACHT, [-14, 68, -22], [14, 70, -12]),
        cube("anker", GOLD, [-3, 71, -12.6], [3, 75, -12]),
    ]


def kraken_tentacle():
    """Ein Tentakel, 5 m hoch, nach vorn (−Z) gebogen, Saugnäpfe vorn."""
    c = []
    seg = [(-6, 0, -6, 6, 16, 6), (-5.5, 16, -9, 5.5, 32, 3), (-5, 32, -14, 5, 46, -2), (-4, 46, -20, 4, 58, -8),
           (-3, 58, -28, 3, 66, -16), (-2, 64, -36, 2, 70, -26), (-1.5, 62, -42, 1.5, 66, -34)]
    for k, (x0, y0, z0, x1, y1, z1) in enumerate(seg):
        c.append(cube(f"glied{k}", VEILCHEN, [x0, y0, z0], [x1, y1, z1]))
        if k < 5:
            c.append(cube(f"napf{k}", ERDBEERE_H, [x0 + 1.5, y0 + 4, z0 - 0.5], [x1 - 1.5, y0 + 8, z0]))
    return c


def vulki():
    """Vulki, das Magma-Maskottchen des Freizeitparks, 5 m: Plüsch-Vulkan mit Handschuhen, Lava-Rissen und Schärpe."""
    c = [
        *sym(cube("schuh_r", ERDBEERE_D, [4, 0, -14], [20, 8, 6]), cube("bein_r", SIGNAL, [6, 8, -6], [17, 18, 4])),
        cube("koerper", SIGNAL, [-24, 18, -18], [24, 60, 18]),
        cube("bauch", ZITRONE, [-16, 22, -19], [16, 48, -18]),
        cube("bauch_kern", SAHNE, [-8, 28, -19.5], [8, 40, -19]),
        cube("schaerpe", GOLD, [-24.5, 36, -18.5], [24.5, 40, 18.5]),
        cube("schaerpe_schild", ERDBEERE, [-6, 34, -19.4], [6, 42, -18.6]),
        # Kopf ist ein kleiner Vulkan: dunkler Kegel, Lava im Krater.
        cube("kegel1", ASPHALT, [-22, 60, -16], [22, 70, 16]),
        cube("kegel2", ASPHALT, [-16, 70, -12], [16, 80, 12]),
        cube("kegel3", SCHATTEN, [-11, 80, -8], [11, 86, 8]),
        cube("krater", SIGNAL, [-8, 86, -5], [8, 87, 5]),
        cube("lava_kern", ZITRONE, [-4, 86.5, -2], [4, 89, 2]),
        cube("lava_tropfen1", SIGNAL, [6, 70, -12.5], [9, 82, -12]),
        cube("lava_tropfen2", SIGNAL, [-12, 66, -16.5], [-9, 76, -16]),
        *sym(
            cube("auge_r", SAHNE, [3, 46, -19], [15, 58, -18]),
            cube("pupille_r", TINTE, [6, 47, -19.5], [11, 53, -19]),
            cube("glanz_r", SAHNE, [9, 51, -20], [10.5, 52.5, -19.5]),
            cube("arm_r", SIGNAL, [24, 30, -8], [32, 54, 6]),
            cube("handschuh_r", SAHNE, [23, 20, -12], [35, 32, 4]),
            cube("riss_r", ZITRONE, [18, 24, -18.6], [20, 44, -18]),
            cube("ohr_r", SIGNAL, [16, 60, -4], [26, 72, 6]),
        ),
        cube("mund", TINTE, [-10, 40, -19.2], [10, 45, -18.6]),
        cube("zunge", ERDBEERE, [-4, 40, -19.4], [4, 42.5, -19.2]),
        cube("zahn_l", SAHNE, [-8, 43.5, -19.5], [-4, 45, -19.2]),
        cube("zahn_r", SAHNE, [4, 43.5, -19.5], [8, 45, -19.2]),
        cube("riss_ruecken", ZITRONE, [-14, 30, 18], [-11, 56, 18.6]),
        cube("schwanz", SIGNAL, [-6, 20, 18], [6, 30, 30]),
    ]
    return c


MODELS = {
    "boss_moewenkoenig": gull_king(),
    "boss_moewenkoenig_fluegel": gull_king_wing(),
    "boss_grillkoenig": grill_king(),
    "boss_grillkoenig_deckel": grill_king_lid(),
    "boss_zwergenkoenig": gnome_king(),
    "boss_hafenkrake": kraken_head(),
    "boss_hafenkrake_tentakel": kraken_tentacle(),
    "boss_vulki": vulki(),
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
