#!/usr/bin/env python3
"""Steam-Grafiken prüfen (Umsetzungsplan 3.22), ohne Zusatzpakete.

Liest Maße und Format direkt aus den PNG- und JPEG-Köpfen und vergleicht sie mit der Maßtabelle in
docs/steam/CAPSULES.md. Die Dateien heißen wie die Assets in der Tabelle (header_capsule.png, small_capsule.jpg,
library_logo.png, screenshot_01.png …). Unbekannte Dateien meldet das Skript, prüft sie aber nicht.

    python3 tools/steam_bilder.py ordner/                 # alle Grafiken im Ordner prüfen
    python3 tools/steam_bilder.py ordner/ --streng        # Warnungen zählen als Fehler
    python3 tools/steam_bilder.py --texte docs/steam/STORE-TEXTE.md   # Kurzbeschreibungen auf Länge prüfen
    python3 tools/steam_bilder.py --tabelle               # Maßtabelle ausgeben

Exit-Code 0 = alles passt, 1 = Fehler (oder Warnungen mit --streng), 2 = Aufruf falsch.
"""
import os
import re
import struct
import sys

# Windows-Konsole (cp1252) kann ≥ und Pfeile nicht ausgeben, deshalb immer UTF-8.
if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8")

# name: (breite, höhe, pflicht, regel). Regel: "genau", "logo" (1280 breit und/oder 720 hoch), "mind" (mindestens).
ASSETS = {
    "header_capsule": (920, 430, True, "genau", "Store: oben auf der Seite, Empfehlungen, Angebote"),
    "small_capsule": (462, 174, True, "genau", "Store: Suche, Listen. Logo muss fast die ganze Fläche füllen"),
    "main_capsule": (1232, 706, True, "genau", "Store: großes Karussell auf der Startseite"),
    "vertical_capsule": (748, 896, True, "genau", "Store: Startseite bei Sales"),
    "page_background": (1438, 810, False, "genau", "Store: Seitenhintergrund (sonst aus dem letzten Screenshot)"),
    "library_capsule": (600, 900, True, "genau", "Bibliothek: Übersicht und Sammlungen"),
    "library_header": (920, 430, True, "genau", "Bibliothek: Kopf (sonst Header Capsule)"),
    "library_hero": (3840, 1240, True, "genau", "Bibliothek: Kopfbild, kein Text, sicherer Bereich 860 x 380 in der Mitte"),
    "library_logo": (1280, 720, True, "logo", "Bibliothek: Logo über dem Hero, PNG mit Transparenz"),
    "event_cover": (800, 450, False, "genau", "Ereignisse und Ankündigungen: Titelbild"),
    "event_header": (1920, 622, False, "genau", "Ereignisse und Ankündigungen: Kopfbild"),
    "bundle_header": (707, 232, False, "genau", "Bundle-Seite (Duo-Paket)"),
    "screenshot": (1920, 1080, True, "mind", "mindestens 5, 16:9, nur Spielszenen, 4 davon „für alle Altersgruppen“"),
}
MIN_SCREENSHOTS = 5
MAX_BILD_MB = 5.0  # Bilder in der Beschreibung müssen kleiner als 5 MB sein; für Screenshots ein sinnvoller Richtwert.
KURZ_MAX = 300  # Kurzbeschreibung: „ein paar hundert Zeichen“ (Steamworks), übliches Limit im Formular: 300


def bild_info(pfad):
    """(format, breite, höhe, transparenz) aus dem Dateikopf, oder None."""
    with open(pfad, "rb") as f:
        kopf = f.read(32)
        if kopf.startswith(b"\x89PNG\r\n\x1a\n"):
            breite, hoehe = struct.unpack(">II", kopf[16:24])
            farbtyp = kopf[25]
            alpha = farbtyp in (4, 6)
            if not alpha:
                # tRNS-Block vor den Bilddaten heißt: Transparenz über Palette.
                f.seek(8)
                while True:
                    laenge_typ = f.read(8)
                    if len(laenge_typ) < 8:
                        break
                    laenge, typ = struct.unpack(">I4s", laenge_typ)
                    if typ == b"tRNS":
                        alpha = True
                        break
                    if typ == b"IDAT":
                        break
                    f.seek(laenge + 4, 1)
            return "png", breite, hoehe, alpha
        if kopf.startswith(b"\xff\xd8"):
            f.seek(2)
            while True:
                marke = f.read(2)
                if len(marke) < 2 or marke[0] != 0xFF:
                    return None
                while marke[1] == 0xFF:
                    marke = b"\xff" + f.read(1)
                if marke[1] in (0xD8, 0x01) or 0xD0 <= marke[1] <= 0xD7:
                    continue
                laenge = struct.unpack(">H", f.read(2))[0]
                if marke[1] in (0xC0, 0xC1, 0xC2, 0xC3, 0xC5, 0xC6, 0xC7, 0xC9, 0xCA, 0xCB, 0xCD, 0xCE, 0xCF):
                    daten = f.read(5)
                    hoehe, breite = struct.unpack(">HH", daten[1:5])
                    return "jpg", breite, hoehe, False
                f.seek(laenge - 2, 1)
    return None


def asset_name(datei):
    """Asset-Name aus dem Dateinamen: screenshot_03_strand.png → screenshot, header_capsule.png → header_capsule."""
    stamm = os.path.splitext(os.path.basename(datei))[0].lower()
    for name in sorted(ASSETS, key=len, reverse=True):
        if stamm == name or stamm.startswith(name + "_") or stamm.startswith(name + "-"):
            return name
    return None


def pruefe_bild(pfad, name):
    """Liste von (stufe, text) mit stufe "FEHLER" oder "WARNUNG"."""
    breite_soll, hoehe_soll, _, regel, _ = ASSETS[name]
    info = bild_info(pfad)
    if info is None:
        return [("FEHLER", "kein PNG oder JPEG")]
    fmt, b, h, alpha = info
    meldungen = []
    if regel == "genau" and (b, h) != (breite_soll, hoehe_soll):
        meldungen.append(("FEHLER", f"{b} x {h}, verlangt {breite_soll} x {hoehe_soll}"))
    if regel == "logo":
        if fmt != "png" or not alpha:
            meldungen.append(("FEHLER", "Logo muss PNG mit transparentem Hintergrund sein"))
        if b > breite_soll or h > hoehe_soll or (b != breite_soll and h != hoehe_soll):
            meldungen.append(("FEHLER", f"{b} x {h}: Logo ist 1280 breit und/oder 720 hoch (keine Seite größer)"))
    if regel == "mind":
        if b < breite_soll or h < hoehe_soll:
            meldungen.append(("FEHLER", f"{b} x {h}, mindestens {breite_soll} x {hoehe_soll}"))
        if b * 9 != h * 16:
            meldungen.append(("WARNUNG", f"{b} x {h} ist nicht 16:9"))
    groesse = os.path.getsize(pfad) / (1024 * 1024)
    if groesse > MAX_BILD_MB:
        meldungen.append(("WARNUNG", f"{groesse:.1f} MB, besser unter {MAX_BILD_MB:.0f} MB"))
    if name == "library_hero" and fmt == "png" and alpha:
        meldungen.append(("WARNUNG", "Hero mit Transparenz: Steam zeigt ihn deckend, besser ohne Alphakanal"))
    return meldungen


def pruefe_ordner(ordner, streng):
    dateien = sorted(f for f in os.listdir(ordner) if f.lower().endswith((".png", ".jpg", ".jpeg")))
    gefunden = {}
    fehler = warnungen = 0
    for datei in dateien:
        name = asset_name(datei)
        if name is None:
            print(f"  ?  {datei}: unbekannter Name, nicht geprüft (Namen siehe --tabelle)")
            continue
        gefunden.setdefault(name, []).append(datei)
        meldungen = pruefe_bild(os.path.join(ordner, datei), name)
        if not meldungen:
            print(f"  ok {datei}")
        for stufe, text in meldungen:
            print(f"  {'!!' if stufe == 'FEHLER' else ' ~'} {datei}: {text}")
            if stufe == "FEHLER":
                fehler += 1
            else:
                warnungen += 1
    for name, (_, _, pflicht, _, _) in ASSETS.items():
        anzahl = len(gefunden.get(name, []))
        if name == "screenshot":
            if anzahl < MIN_SCREENSHOTS:
                print(f"  !! screenshot: {anzahl} vorhanden, mindestens {MIN_SCREENSHOTS}")
                fehler += 1
        elif pflicht and anzahl == 0:
            print(f"  !! {name}: fehlt (Pflicht)")
            fehler += 1
        elif anzahl > 1:
            print(f"  ~  {name}: {anzahl} Dateien, Steam nimmt eine")
            warnungen += 1
    bilanz = f"{len(dateien)} Bilder, {fehler} Fehler, {warnungen} Warnungen"
    if fehler or (streng and warnungen):
        print(f"STEAM-BILDER FEHLER: {bilanz}")
        return 1
    print(f"STEAM-BILDER OK: {bilanz}")
    return 0


def pruefe_texte(datei):
    """Kurzbeschreibungen zwischen <!-- kurz:xx --> und <!-- /kurz --> auf Länge prüfen."""
    with open(datei, encoding="utf-8") as f:
        inhalt = f.read()
    treffer = re.findall(r"<!-- kurz:(\w+) -->\s*(.*?)\s*<!-- /kurz -->", inhalt, re.S)
    if not treffer:
        print("STEAM-TEXTE FEHLER: keine Kurzbeschreibung gefunden (Markierung <!-- kurz:de --> … <!-- /kurz -->)")
        return 1
    fehler = 0
    for sprache, text in treffer:
        text = " ".join(line.lstrip("> ").strip() for line in text.splitlines()).strip()
        laenge = len(text)
        status = "ok" if laenge <= KURZ_MAX else "!!"
        if laenge > KURZ_MAX:
            fehler += 1
        if re.search(r"(https?://|www\.|\.com\b|\.de\b)", text):
            print(f"  !! {sprache}: Kurzbeschreibung enthält einen Link")
            fehler += 1
        print(f"  {status} {sprache}: {laenge} von {KURZ_MAX} Zeichen")
    print(f"STEAM-TEXTE {'OK' if fehler == 0 else 'FEHLER'}: {len(treffer)} Kurzbeschreibungen")
    return 0 if fehler == 0 else 1


def tabelle():
    print(f"{'Datei (Name)':<20} {'Maße':>12}  {'Pflicht':<8} Wofür")
    for name, (b, h, pflicht, regel, wozu) in ASSETS.items():
        mass = f"{b} x {h}" if regel != "logo" else "1280 / 720"
        if regel == "mind":
            mass = f"≥{b} x {h}"
        print(f"{name:<20} {mass:>12}  {'ja' if pflicht else 'nein':<8} {wozu}")
    return 0


def main(argv):
    if not argv or argv[0] in ("-h", "--help"):
        print(__doc__)
        return 2 if not argv else 0
    if argv[0] == "--tabelle":
        return tabelle()
    if argv[0] == "--texte":
        if len(argv) < 2:
            print(__doc__)
            return 2
        return pruefe_texte(argv[1])
    ordner = argv[0]
    if not os.path.isdir(ordner):
        print(f"Ordner nicht gefunden: {ordner}")
        return 2
    return pruefe_ordner(ordner, "--streng" in argv)


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
