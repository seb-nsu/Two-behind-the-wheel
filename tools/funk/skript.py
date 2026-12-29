#!/usr/bin/env python3
r"""Sprechskript der Chefin aus game/locale/texte.csv bauen (Aufgaben 3.15 und 5.12).

Jeder Funkspruch (CHEF_*) wird zu einer oder mehreren Aufnahmen. Sprüche mit Platzhalter {0} bekommen Varianten,
weil eine Aufnahme keinen Platzhalter kennt:

* Spieler ({0} = „Spieler 1“): ``_p1``, ``_p2`` und ``_x`` (ohne Namen, für Solo und als Rückfall).
* Kette ({0} = 10, 20, 30 …): ``_10``, ``_20``, ``_30`` und ``_x`` (ohne Zahl).
* Gerissene Kette ({0} = beliebige Länge): nur ``_x`` (ohne Zahl).
* Trinkgeld ({0} = ChefRadio.TipsPerOrder): fest eingesetzt, eine Aufnahme.

Der Dateiname einer Aufnahme ist die Kennung in Kleinbuchstaben, z. B. ``chef_reserve_2_p1``. Das Spiel sucht sie
über ``ChefRadio.VoiceIds`` in ``res://audio/voice/<sprache>/``.

Die Regie-Anweisung in eckigen Klammern versteht Fish Audio drama-3 (z. B. ``[genervt, trocken]``). Sie wird nicht
gesprochen und kostet nur ihre Bytes.

    python3 tools/funk/skript.py            # schreibt tools/funk/chefin_skript.csv
    python3 tools/funk/skript.py --bytes    # zählt nur die Bytes je Sprache (Kostenschätzung)
    python3 tools/funk/skript.py --fish de  # Zeilenliste für Spiele-Basis\werkzeuge\skripte\fish_tts.py
                                            # (id;text;anweisung) nach tools/funk/chefin_<sprache>_fish.csv

Ablauf auf Sebastians Rechner (Stimme „Two-Chefin“, Fish-ID 88d6add38a27435ba382858521b966de, Modell drama-3):

    py tools/funk/skript.py --fish de
    py E:\Claude\Spiele-Basis\werkzeuge\skripte\fish_tts.py --stimme 88d6add38a27435ba382858521b966de ^
        --zeilen tools/funk/chefin_de_fish.csv --ordner E:\Claude\Spiele-Basis\assets\two-behind-the-wheel\generiert\funk\de
    bash tools/sfx/funkfilter.sh E:/Claude/Spiele-Basis/assets/two-behind-the-wheel/generiert/funk/de game/audio/voice/de
"""
from __future__ import annotations

import csv
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TEXTE = ROOT / "game" / "locale" / "texte.csv"
OUT = ROOT / "tools" / "funk" / "chefin_skript.csv"

TIPS = 15  # ChefRadio.TipsPerOrder

PLAYER_LINES = ("CHEF_RESERVE_", "CHEF_DAMAGE_", "CHEF_VETO_", "CHEF_CAPTAIN_", "CHEF_GHOSTTOW_")
SKIP = {"CHEF_PREFIX"}

# Stimmung je Spruchgruppe wie ChefRadio.Mood; daraus die Regie-Anweisung.
PLEASED = ("CHEF_DONE_", "CHEF_DELIVERED_", "CHEF_TEAMSPIRIT_", "CHEF_CHAIN_1", "CHEF_CHAIN_2", "CHEF_CHAIN_3",
           "CHEF_GOAL_", "CHEF_CHIME_1", "CHEF_CHIME_2", "CHEF_CHIME_3", "CHEF_BOSS_", "CHEF_TROPHY_", "CHEF_FINAL_DONE_")
ANGRY = ("CHEF_FAILED_", "CHEF_STOP_MISSED_", "CHEF_RESERVE_", "CHEF_DAMAGE_", "CHEF_GHOSTTOW_", "CHEF_CHAIN_BROKEN_",
         "CHEF_CHIME_WASTED_", "CHEF_HONKING_", "CHEF_CUSTOMER_LOST_", "CHEF_FINAL_MISSED_")

DIRECTION = {
    "de": {"pleased": "[widerwillig zufrieden, trocken]", "angry": "[genervt, scharf, ungeduldig]",
           "neutral": "[trocken, sarkastisch]", "order": "[bestimmend, hektisch]"},
    "en": {"pleased": "[grudgingly pleased, dry]", "angry": "[annoyed, sharp, impatient]",
           "neutral": "[dry, sarcastic]", "order": "[bossy, hurried]"},
}

PLAYER_WORD = {"de": ["Spieler eins", "Spieler zwei"], "en": ["Player one", "Player two"]}

# Sprechfassung ohne Namen bzw. Zahl (Solo, gerissene Kette, Kette über 30, Tagesziele).
NAMELESS = {
    "de": {
        "CHEF_RESERVE_1": "Der Tank ist leer. Wer hat da geheizt?",
        "CHEF_RESERVE_2": "Reserve! Das nächste Mal schaut ihr auf die Anzeige.",
        "CHEF_RESERVE_3": "Sprit wächst nicht an Palmen. Ich hab nachgeschaut.",
        "CHEF_DAMAGE_1": "Der Wagen ist geleast!",
        "CHEF_DAMAGE_2": "Ich höre Blech knirschen. Wer ist das?",
        "CHEF_DAMAGE_3": "Jede Delle kommt auf die Rechnung. Mit Zinsen.",
        "CHEF_VETO_1": "Ein Veto. Demokratie, wie schön.",
        "CHEF_VETO_2": "Veto. Hoffentlich lohnt sich das.",
        "CHEF_VETO_3": "Da sagt jemand Nein. Das kenn ich sonst nur von meiner Bank.",
        "CHEF_CAPTAIN_1": "Da hat einer entschieden. Der andere darf sich nächstes Mal beschweren.",
        "CHEF_CAPTAIN_2": "Der Kapitän hat gesprochen.",
        "CHEF_CAPTAIN_3": "Endlich mal jemand mit Führungsqualität.",
        "CHEF_GHOSTTOW_1": "Der Abschleppdienst kostet extra!",
        "CHEF_CHAIN_1": "So viele am Stück! Die Kasse klingelt, ich hör's bis ins Büro.",
        "CHEF_CHAIN_2": "Was für eine Kette! Weiter so, und ich denk über Weihnachtsgeld nach. Nachdenken.",
        "CHEF_CHAIN_3": "Unglaublich! Ich ruf gleich die Zeitung an. Oder meine Mutter.",
        "CHEF_CHAIN_BROKEN_1": "Kette gerissen. Ich hab extra Sekt kaltgestellt.",
        "CHEF_CHAIN_BROKEN_2": "So eine schöne Kette, und dann das. Das Eis schmilzt, und ihr schaut zu.",
        "CHEF_CHAIN_BROKEN_3": "Weg ist sie, die schöne Kette. Ich brauch einen Kaffee.",
        "CHEF_GOALS": "Drei Sachen stehen heute auf dem Zettel. Und lasst das Eis nicht schmelzen!",
    },
    "en": {
        "CHEF_RESERVE_1": "The tank is empty. Who was flooring it?",
        "CHEF_RESERVE_2": "Reserve! Next time look at the gauge.",
        "CHEF_RESERVE_3": "Fuel doesn't grow on palm trees. I checked.",
        "CHEF_DAMAGE_1": "That van is leased!",
        "CHEF_DAMAGE_2": "I can hear metal crunching. Who is that?",
        "CHEF_DAMAGE_3": "Every dent goes on the bill. With interest.",
        "CHEF_VETO_1": "A veto. Democracy, how lovely.",
        "CHEF_VETO_2": "Veto. Hope it's worth it.",
        "CHEF_VETO_3": "Someone says no. I only know that from my bank.",
        "CHEF_CAPTAIN_1": "Someone decided. The other one can complain next time.",
        "CHEF_CAPTAIN_2": "The captain has spoken.",
        "CHEF_CAPTAIN_3": "Finally someone with leadership skills.",
        "CHEF_GHOSTTOW_1": "The tow service costs extra!",
        "CHEF_CHAIN_1": "That many in a row! The till is ringing, I can hear it from the office.",
        "CHEF_CHAIN_2": "What a chain! Keep it up and I'll think about a Christmas bonus. Think.",
        "CHEF_CHAIN_3": "Unbelievable! I'm calling the paper. Or my mother.",
        "CHEF_CHAIN_BROKEN_1": "Chain broken. I'd put the bubbly on ice.",
        "CHEF_CHAIN_BROKEN_2": "Such a lovely chain, and then this. The ice melts and you just watch.",
        "CHEF_CHAIN_BROKEN_3": "There goes that lovely chain. I need a coffee.",
        "CHEF_GOALS": "Three things on today's list. And don't let the ice melt!",
    },
}

# Sprechfassung, wo der Bildschirmtext anders klingen soll (Doppelpunkt-Präfix fällt weg).
SPOKEN = {
    "de": {"CHEF_ORDER_3": "Versicherung will, dass ihr euch abwechselt. Tauscht JETZT die Plätze!"},
    "en": {},
}


def mood(key: str) -> str:
    if key.startswith("CHEF_ORDER_") or key == "CHEF_FINAL_CALL":
        return "order"
    if key.startswith(ANGRY):
        return "angry"
    if key.startswith(PLEASED) and not key.startswith("CHEF_CHAIN_BROKEN_") and not key.startswith("CHEF_CHIME_WASTED_"):
        return "pleased"
    return "neutral"


def tidy(text: str) -> str:
    text = re.sub(r"\s+", " ", text).strip()
    return text[0].upper() + text[1:] if text else text


def takes(key: str, lang: str, text: str) -> list[tuple[str, str]]:
    """(Kennung, Sprechtext) je Aufnahme."""
    key_l = key.lower()
    text = SPOKEN[lang].get(key, text)
    if "{0}" not in text and "{1}" not in text:
        return [(key_l, text)]
    if key.startswith(PLAYER_LINES):
        out = [(f"{key_l}_p{i + 1}", tidy(text.replace("{0}", PLAYER_WORD[lang][i]))) for i in range(2)]
        return out + [(f"{key_l}_x", NAMELESS[lang][key])]
    if key.startswith("CHEF_CHAIN_BROKEN_") or key == "CHEF_GOALS":
        return [(f"{key_l}_x", NAMELESS[lang][key])]
    if key.startswith("CHEF_CHAIN_"):
        out = [(f"{key_l}_{n}", tidy(text.replace("{0}", str(n)))) for n in (10, 20, 30)]
        return out + [(f"{key_l}_x", NAMELESS[lang][key])]
    if key.startswith("CHEF_DONE_"):
        return [(key_l, tidy(text.replace("{0}", str(TIPS))))]
    raise SystemExit(f"Unbekannter Platzhalter in {key}: {text}")


def build() -> list[dict[str, str]]:
    rows: list[dict[str, str]] = []
    with TEXTE.open(encoding="utf-8", newline="") as f:
        for r in csv.DictReader(f):
            key = r["keys"]
            if not key.startswith("CHEF_") or key in SKIP:
                continue
            m = mood(key)
            de = takes(key, "de", r["de"])
            en = takes(key, "en", r["en"])
            assert [i for i, _ in de] == [i for i, _ in en], key
            for (vid, tde), (_, ten) in zip(de, en):
                rows.append({"id": vid, "key": key, "mood": m,
                             "de": f"{DIRECTION['de'][m]} {tde}", "en": f"{DIRECTION['en'][m]} {ten}"})
    return rows


def main() -> None:
    rows = build()
    if "--fish" in sys.argv:
        lang = sys.argv[sys.argv.index("--fish") + 1]
        out = OUT.with_name(f"chefin_{lang}_fish.csv")
        with out.open("w", encoding="utf-8", newline="\n") as f:
            f.write("id;text;anweisung\n")
            for r in rows:
                # Regie steht schon vorn im Text; Semikolon trennt die Spalten und kommt in den Sprüchen nicht vor.
                assert ";" not in r[lang], r["id"]
                f.write(f"{r['id']};{r[lang]};\n")
        print(f"{out.relative_to(ROOT)}: {len(rows)} Zeilen")
        return
    if "--bytes" in sys.argv:
        for lang in ("de", "en"):
            print(lang, len(rows), "Aufnahmen,", sum(len(r[lang].encode("utf-8")) for r in rows), "Bytes")
        return
    with OUT.open("w", encoding="utf-8", newline="\n") as f:
        w = csv.DictWriter(f, fieldnames=["id", "key", "mood", "de", "en"], lineterminator="\n")
        w.writeheader()
        w.writerows(rows)
    print(f"{OUT.relative_to(ROOT)}: {len(rows)} Aufnahmen")


if __name__ == "__main__":
    main()
