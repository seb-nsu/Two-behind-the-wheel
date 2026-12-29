#!/usr/bin/env python3
"""Musik-Demo-Paket (MUSIKLISTE Kapitel 8, Aufgabe 3.14) mit ACE-Step 1.5 erzeugen und zu Loops schneiden.

Je Track zwei Fassungen (Seed A und B) per Spiele-Basis-Skript ace_step.py (ComfyUI, startet bei Bedarf selbst),
Rohdateien als FLAC mit .json nach Spiele-Basis/assets/two-behind-the-wheel/generiert/ace-step/demo/. Danach schneidet tools/musik/loop.py
beide Fassungen zu Loops (demo/loops/<id>_A.ogg, _B.ogg). Weicht das Tempo von A mehr als 1 % ab, wird A mit neuem Seed
neu erzeugt (höchstens 2 weitere Versuche); was danach noch abweicht, streckt loop.py auf das Soll-Tempo. Fassung A kommt nach game/audio/music/<id>.ogg (per .gitignore lokal),
eine Zeile je Track nach docs/musik_log.csv.

    py tools/musik/demo.py                    # alle 12 Demo-Loops (ohne Trailer)
    py tools/musik/demo.py --nur boss_krabbe  # einzelne Tracks (Komma)
    py tools/musik/demo.py --nur-schneiden    # vorhandene Rohdateien nur neu schneiden

ACE-Step-Cover (Stufe 2/3 und Lieferstopp aus Stufe 1, MUSIKLISTE 3.2) kann ace_step.py noch nicht; diese Tracks
entstehen deshalb per text2music mit gleicher BPM und Tonart. Die Akkordfolgen passen dann nicht zwingend übereinander.
"""
from __future__ import annotations

import argparse
import csv
import datetime
import json
import shutil
import subprocess
import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
import loop  # noqa: E402

REPO = Path(__file__).resolve().parents[2]
BASIS = Path(r"E:\Claude\Spiele-Basis")
ACE = BASIS / "werkzeuge" / "skripte" / "ace_step.py"
ROH = BASIS / "assets" / "two" / "generiert" / "ace-step" / "demo"
SPIEL = REPO / "game" / "audio" / "music"
LOG = REPO / "docs" / "musik_log.csv"

KLANG = ("retro low-fi mix, slightly lo-fi tape warmth, playful, comedic, video game soundtrack, instrumental, "
         "clean loopable ending")
SEED_BASIS = 20261210_00

# id, caption (MUSIKLISTE 5), Struktur-Tags, BPM, Tonart, Erzeugung s, Loop-Takte, LUFS, Intro-Takte
TRACKS = [
    ("menu_titel", "main theme of a comedic co-op driving game, surf rock meets German schlager, twangy reverb guitar "
     "melody, accordion counter-melody, ice cream truck glockenspiel motif, upbeat, catchy, 140 BPM, Bb major",
     "[Intro - glockenspiel]\n[Main Theme - surf guitar]\n[Chorus - full band, accordion]\n[Main Theme - full band]",
     140, "Bb major", 150, 64, -18, 4),
    ("menu_zentrale", "lounge schlager office easy listening, electric piano, vibraphone, muted trumpet, plucked "
     "upright bass, light bossa groove, relaxed but busy, corporate hold music parody", "", 104, "F major", 180, 64, -18, 0),
    ("menu_lobby", "minimal waiting music, vibraphone and soft bossa drums, gentle and patient, telephone hold music, "
     "sparse, light", "", 104, "F major", 90, 32, -18, 0),
    ("hof_onboarding", "warm-up rehearsal of a surf band in a backyard, drums and bass groove, short guitar licks, "
     "playful anticipation, getting ready to leave, light percussion, 140 BPM", "", 140, "Bb major", 75, 32, -16, 0),
    ("b1_strand_stufe1", "1960s surf rock instrumental, twangy reverb-drenched electric guitar melody, tremolo picking, "
     "combo organ chords, walking bass, light surf drums, sunny boardwalk, cheeky, 168 BPM, E minor",
     "[Intro - drums]\n[Main Theme - guitar]\n[Variation - organ]\n[Main Theme - guitar]", 168, "E minor", 210, 96, -16, 0),
    ("b1_strand_stufe2", "1960s surf rock instrumental, full band, driving surf drums with tom fills, double-tracked "
     "reverb guitar melody, fast tremolo picking, combo organ stabs, energetic, chaotic beach chase, 168 BPM, E minor",
     "", 168, "E minor", 210, 96, -16, 0),
    ("b1_strand_stufe3", "frantic 1960s surf rock, full band at maximum energy, baritone saxophone riffs, brass stabs, "
     "handclaps, screaming reverb guitar, pounding drums, comedic panic, final sprint, 168 BPM, E minor",
     "", 168, "E minor", 210, 96, -16, 0),
    ("b1_strand_lieferstopp", "elevator muzak bossa nova version of a surf rock theme, soft vibraphone melody, nylon "
     "guitar, brushed drums, gentle, drive-thru waiting music, 168 BPM half-time feel, E minor",
     "", 168, "E minor", 60, 16, -16, 0),
    ("boss_krabbe", "comedic boss battle surf rock, heavy palm-muted reverb guitar, sideways crab-walk rhythm, low "
     "brass stabs, snapping percussion like claws, menacing but silly, 168 BPM, E minor",
     "[Intro - warning brass]\n[Main Theme - heavy guitar]\n[Break - percussion]\n[Main Theme - full band]",
     168, "E minor", 150, 64, -16, 0),
    ("boss_moewenkoenig", "regal comedic boss theme, pompous fanfare trumpets, harpsichord, surf guitar, shrill piccolo "
     "bird calls, arrogant royal march, thief king of the seagulls, 168 BPM, E minor", "", 168, "E minor", 150, 64, -16, 0),
    # MusicCatalog: Ergebnis im Biom-Tempo (Strand 168), Wrack im halben Tempo und Moll.
    ("ergebnis_lieferung", "triumphant comedic victory theme, surf guitar fanfare, brass hits, accordion flourish, "
     "cheerful, celebratory, schlager ending", "", 168, "E major", 60, 16, -16, 0),
    ("ergebnis_wrack", "sad comedic defeat theme, slow detuned accordion, sliding trombone, out-of-tune guitar, "
     "melancholic but funny, wobbly", "", 84, "E minor", 60, 16, -16, 0),
]
COVER_ERSATZ = {"b1_strand_stufe2", "b1_strand_stufe3", "b1_strand_lieferstopp"}


def erzeugen(tid, caption, tags, bpm, tonart, sekunden, seed) -> Path:
    ziel = ROH / f"{tid}_{seed}.flac"
    if ziel.exists():
        return ziel
    lyrics = tags or "[Instrumental]"
    befehl = [sys.executable, str(ACE), "--tags", f"[Instrumental] {caption}, {KLANG}", "--lyrics", lyrics,
              "--bpm", str(bpm), "--tonart", tonart, "--sekunden", str(sekunden), "--seed", str(seed),
              "--aus", str(ziel)]
    subprocess.run(befehl, check=True)
    return ziel


def main():
    p = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    p.add_argument("--nur", help="Track-IDs mit Komma")
    p.add_argument("--nur-schneiden", action="store_true")
    p.add_argument("--ohne-log", action="store_true")
    a = p.parse_args()
    auswahl = set(a.nur.split(",")) if a.nur else None
    ROH.mkdir(parents=True, exist_ok=True)
    (ROH / "loops").mkdir(exist_ok=True)
    alt = {}
    if a.nur_schneiden and (ROH / "bericht.json").exists():
        alt = {x["id"]: x for x in json.loads((ROH / "bericht.json").read_text(encoding="utf-8"))}
    bericht, zeilen = [], []
    beginn = time.time()

    for nr, (tid, caption, tags, bpm, tonart, sek, takte, lufs, intro) in enumerate(TRACKS):
        if auswahl and tid not in auswahl:
            continue
        seeds = [SEED_BASIS + nr * 10, SEED_BASIS + nr * 10 + 1]
        versuche, hinweis = 0, list(alt.get(tid, {}).get("versuche", []))
        if tid in alt:
            seeds = [alt[tid]["A"]["seed"], alt[tid]["B"]["seed"]]
        while True:
            infos = {}
            for marke, seed in zip("AB", seeds):
                roh = ROH / f"{tid}_{seed}.flac"
                if not a.nur_schneiden:
                    roh = erzeugen(tid, caption, tags, bpm, tonart, sek, seed)
                if not roh.exists():
                    infos[marke] = None
                    continue
                infos[marke] = loop.schneiden(roh, ROH / "loops" / f"{tid}_{marke}.ogg", bpm, takte, lufs, intro)
                infos[marke]["seed"] = seed
                print(tid, marke, json.dumps(infos[marke]), flush=True)
            ia = infos.get("A")
            if ia is None or abs(ia["abweichung_prozent"]) <= 1.0 or versuche >= 2 or a.nur_schneiden:
                break
            hinweis.append(f"Seed {seeds[0]}: Tempo {ia['bpm_gemessen']} ({ia['abweichung_prozent']:+} %), neu erzeugt")
            versuche += 1
            seeds = [SEED_BASIS + nr * 10 + 1 + versuche * 2, seeds[1]]  # B bleibt
        if ia is None:
            continue
        versuchs_hinweise = [h for h in hinweis if "neu erzeugt" in h]
        if ia["gestreckt"] != 1.0:
            hinweis.append(f"auf Soll-Tempo gestreckt (atempo {ia['gestreckt']}, danach {ia['bpm_nachher']})")
        if ia["takte"] != takte:
            hinweis.append(f"Rohling zu kurz: {ia['takte']} statt {takte} Takte")
        if tid in COVER_ERSATZ:
            hinweis.append("text2music statt cover (ace_step.py kann kein cover)")
        SPIEL.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(ROH / "loops" / f"{tid}_A.ogg", SPIEL / f"{tid}.ogg")
        bericht.append({"id": tid, "A": ia, "B": infos.get("B"), "versuche": versuchs_hinweise, "hinweise": hinweis})
        schritte = (f"loop.py automatisch: Start {ia['start_s']} s"
                    + (f" (nach {intro} Intro-Takten)" if intro else "")
                    + f", {ia['takte']} Takte, 15 ms Naht, {lufs:g} LUFS, OGG q6; Tempo roh {ia['bpm_gemessen']}")
        if hinweis:
            schritte += "; " + "; ".join(hinweis)
        zeilen.append([tid, "acestep_v1.5_turbo (8 Schritte)", ia["seed"], f"{caption} + gemeinsamer Klang", bpm, tonart,
                       sek, datetime.date.today().isoformat(), "A", schritte,
                       rf"Spiele-Basis\assets\two-behind-the-wheel\generiert\ace-step\demo\{tid}_{ia['seed']}.flac"])

    if zeilen and not a.ohne_log:
        with open(LOG, "a", encoding="utf-8", newline="") as f:
            csv.writer(f, lineterminator="\n").writerows(zeilen)
    (ROH / "bericht.json").write_text(json.dumps(bericht, ensure_ascii=False, indent=1), encoding="utf-8")
    print(f"Fertig in {time.time() - beginn:.0f} s, Bericht: {ROH / 'bericht.json'}")


if __name__ == "__main__":
    main()
