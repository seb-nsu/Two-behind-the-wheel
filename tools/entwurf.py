#!/usr/bin/env python3
"""KI-Übersetzungsentwürfe pflegen (Umsetzungsplan 5.10).

Die Entwürfe für es, pt_BR, ru, ja und zh_CN stehen in game/locale/entwurf.csv, getrennt von den deutschen und
englischen Texten in texte.csv. Jede Zeile merkt sich in der Spalte _quelle einen Fingerabdruck des deutschen Textes,
aus dem sie übersetzt wurde; ändert sich der deutsche Text, gilt die Übersetzung als veraltet. In _geprueft stehen
die Sprachen, die ein Muttersprachler abgenommen hat (Plan 5.11), mit Leerzeichen getrennt. Spalten mit _ ignoriert
Godot beim Import. Fehlt ein Text, zeigt das Spiel den englischen.

    python3 tools/entwurf.py status                 # Stand je Sprache, Wortzahl für die Prüfung (5.11)
    python3 tools/entwurf.py offen > offen.tsv      # fehlende und veraltete Texte zum Übersetzen (key, de, en)
    python3 tools/entwurf.py einspielen neu.tsv     # Übersetzungen übernehmen: key<TAB>es<TAB>pt_BR<TAB>ru<TAB>ja<TAB>zh_CN
    python3 tools/entwurf.py geprueft ru            # alle aktuellen ru-Texte als geprüft markieren

Danach tools/schriften.py laufen lassen, falls neue Schriftzeichen dazukamen.
"""
import csv
import hashlib
import os
import sys

WURZEL = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEXTE = os.path.join(WURZEL, "game", "locale", "texte.csv")
ENTWURF = os.path.join(WURZEL, "game", "locale", "entwurf.csv")
SPRACHEN = ["es", "pt_BR", "ru", "ja", "zh_CN"]
KOPF = ["keys"] + SPRACHEN + ["_quelle", "_geprueft"]


def quelle(de):
    """Fingerabdruck des deutschen Textes (8 Hex-Zeichen, wie TextTests.Quelle in C#)."""
    return hashlib.sha256(de.encode("utf-8")).hexdigest()[:8]


def lesen(pfad):
    with open(pfad, encoding="utf-8", newline="") as f:
        zeilen = list(csv.reader(f))
    return zeilen[0], zeilen[1:]


def texte():
    _, zeilen = lesen(TEXTE)
    return {z[0]: (z[1], z[2]) for z in zeilen if z}, [z[0] for z in zeilen if z]


def entwurf():
    if not os.path.exists(ENTWURF):
        return {}
    kopf, zeilen = lesen(ENTWURF)
    if kopf != KOPF:
        sys.exit(f"entwurf.csv: Kopfzeile {kopf} statt {KOPF}")
    return {z[0]: dict(zip(KOPF, z)) for z in zeilen if z}


def schreiben(eintraege, reihenfolge):
    with open(ENTWURF, "w", encoding="utf-8", newline="") as f:
        w = csv.writer(f, lineterminator="\n")
        w.writerow(KOPF)
        for key in reihenfolge:
            if key in eintraege:
                e = eintraege[key]
                w.writerow([key] + [e.get(s, "") for s in SPRACHEN] + [e.get("_quelle", ""), e.get("_geprueft", "")])


def status():
    t, _ = texte()
    e = entwurf()
    veraltet = [k for k, v in e.items() if k in t and v["_quelle"] != quelle(t[k][0])]
    print(f"Texte: {len(t)} · Entwürfe: {len(e)} · fehlen: {len([k for k in t if k not in e])} · veraltet: {len(veraltet)}")
    for s in SPRACHEN:
        da = sum(1 for k, v in e.items() if k in t and v[s])
        ok = sum(1 for k, v in e.items() if k in t and s in v["_geprueft"].split() and k not in veraltet)
        print(f"  {s:6} übersetzt {da:4} · geprüft {ok:4}")
    woerter = sum(len(de.split()) for de, _ in t.values())
    print(f"Wörter Deutsch (Quelle für 5.11): {woerter}, für fünf Sprachen {woerter * 5}")
    if veraltet:
        print("Veraltet: " + ", ".join(veraltet))


def offen():
    t, reihe = texte()
    e = entwurf()
    w = csv.writer(sys.stdout, delimiter="\t", lineterminator="\n")
    for k in reihe:
        if k not in e or e[k]["_quelle"] != quelle(t[k][0]) or any(not e[k][s] for s in SPRACHEN):
            w.writerow([k, t[k][0], t[k][1]])


def einspielen(pfade):
    t, reihe = texte()
    e = entwurf()
    n = 0
    for pfad in pfade:
        with open(pfad, encoding="utf-8") as f:
            for nr, zeile in enumerate(f, 1):
                zeile = zeile.rstrip("\n")
                if not zeile:
                    continue
                teile = zeile.split("\t")
                if len(teile) != 1 + len(SPRACHEN):
                    sys.exit(f"{pfad}:{nr}: {len(teile)} Spalten statt {1 + len(SPRACHEN)}")
                key = teile[0]
                if key not in t:
                    sys.exit(f"{pfad}:{nr}: {key} steht nicht in texte.csv")
                alt = e.get(key, {})
                e[key] = dict(zip(SPRACHEN, teile[1:]))
                e[key]["_quelle"] = quelle(t[key][0])
                # Geändert = wieder ungeprüft; unveränderte Sprachen behalten ihre Abnahme.
                e[key]["_geprueft"] = " ".join(s for s in alt.get("_geprueft", "").split() if alt.get(s) == e[key][s])
                n += 1
    schreiben(e, reihe)
    print(f"{n} Zeilen übernommen")


def geprueft(sprache):
    if sprache not in SPRACHEN:
        sys.exit(f"Sprache {sprache} unbekannt ({', '.join(SPRACHEN)})")
    t, reihe = texte()
    e = entwurf()
    for k, v in e.items():
        if k in t and v[sprache] and v["_quelle"] == quelle(t[k][0]) and sprache not in v["_geprueft"].split():
            v["_geprueft"] = " ".join(v["_geprueft"].split() + [sprache])
    schreiben(e, reihe)


if __name__ == "__main__":
    befehl = sys.argv[1] if len(sys.argv) > 1 else "status"
    if befehl == "status":
        status()
    elif befehl == "offen":
        offen()
    elif befehl == "einspielen" and len(sys.argv) > 2:
        einspielen(sys.argv[2:])
    elif befehl == "geprueft" and len(sys.argv) == 3:
        geprueft(sys.argv[2])
    else:
        sys.exit(__doc__)
