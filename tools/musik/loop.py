#!/usr/bin/env python3
"""Loop-Schnitt für ACE-Step-Rohlinge (MUSIKLISTE 3.3), automatisch.

Misst das Tempo, streckt den Rohling bei mehr als 0,3 % Abweichung per ffmpeg atempo auf das Soll-Tempo (Tonhöhe
bleibt), findet den ersten Taktanfang, schneidet auf eine ganze Zahl Takte im Soll-Tempo, blendet die Naht
15 ms über, gleicht die Lautheit an (ffmpeg loudnorm, zwei Durchgänge) und schreibt OGG Vorbis q6, 44,1 kHz, Stereo.

    py tools/musik/loop.py roh.flac aus.ogg --bpm 168 --takte 96 [--lufs -16] [--intro-takte 0]
    py tools/musik/loop.py roh.flac --bpm 168 --nur-messen

Braucht numpy und ffmpeg im PATH (librosa wird nicht gebraucht).

Tempo: Aus der Energie-Hüllkurve (Spektralfluss, 172 Bilder/s) wird die Stärke jeder Kandidaten-Frequenz im Bereich
±8 % um das Soll-Tempo per Fourier-Summe berechnet (auch halbes und doppeltes Tempo); bei 1–3 min Material liegt die
Auflösung unter 0,3 %. Die Phase der stärksten Frequenz gibt das Schlagraster, der Taktanfang ist der Schlag im Raster,
auf dem über alle Takte die meiste Energie liegt (meist die Bassdrum auf der Eins).
"""
from __future__ import annotations

import argparse
import json
import math
import re
import subprocess
import sys
from pathlib import Path

import numpy as np

RATE = 44100
HOP = 256


def lesen(pfad: Path) -> np.ndarray:
    roh = subprocess.run(["ffmpeg", "-v", "error", "-i", str(pfad), "-ac", "2", "-ar", str(RATE), "-f", "f32le", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(roh, dtype=np.float32).reshape(-1, 2).copy()


def huellkurve(audio: np.ndarray) -> np.ndarray:
    mono = audio.mean(axis=1)
    n = 1024
    bilder = 1 + max(0, (len(mono) - n) // HOP)
    fenster = np.hanning(n).astype(np.float32)
    idx = np.arange(n)[None, :] + HOP * np.arange(bilder)[:, None]
    spek = np.abs(np.fft.rfft(mono[idx] * fenster, axis=1))
    spek = np.log1p(100 * spek)
    fluss = np.maximum(0, np.diff(spek, axis=0)).sum(axis=1)
    fluss = np.concatenate([[0], fluss])
    fluss -= np.convolve(fluss, np.ones(32) / 32, mode="same")   # langsame Lautheitsänderungen weg
    return np.maximum(fluss, 0)


def tempo(env: np.ndarray, soll: float) -> tuple[float, float]:
    """(gemessenes Tempo, Phase des ersten Schlags in Sekunden)."""
    fps = RATE / HOP
    t = np.arange(len(env)) / fps
    beste = (0.0, soll, 0.0)
    for faktor in (1.0, 0.5, 2.0):
        for bpm in np.arange(soll * 0.92, soll * 1.08, soll * 0.0005):
            f = bpm * faktor / 60
            z = np.sum(env * np.exp(-2j * np.pi * f * t))
            staerke = abs(z) * (1.0 if faktor == 1.0 else 0.8)
            if staerke > beste[0]:
                beste = (staerke, bpm, (-np.angle(z) / (2 * np.pi * f)) % (1 / f))
    _, bpm, _ = beste
    # Phase immer auf dem Schlag (nicht Halb-/Doppelschlag) neu bestimmen
    f = bpm / 60
    z = np.sum(env * np.exp(-2j * np.pi * f * t))
    phase = (-np.angle(z) / (2 * np.pi * f)) % (1 / f)
    return float(bpm), float(phase)


def taktanfang(env: np.ndarray, bpm: float, phase: float, schlaege: int = 4) -> float:
    fps = RATE / HOP
    schlag = 60 / bpm
    summen = np.zeros(schlaege)
    k = 0
    while True:
        zeit = phase + k * schlag
        i = int(round(zeit * fps))
        if i >= len(env):
            break
        summen[k % schlaege] += env[max(0, i - 2):i + 3].max()
        k += 1
    eins = int(np.argmax(summen))
    return phase + eins * schlag


def loudnorm(eingang: Path, ausgang: Path, lufs: float):
    mess = subprocess.run(["ffmpeg", "-hide_banner", "-i", str(eingang), "-af",
                           f"loudnorm=I={lufs}:TP=-1.5:LRA=11:print_format=json", "-f", "null", "-"],
                          capture_output=True, text=True, encoding="utf-8", errors="replace").stderr
    werte = json.loads(re.search(r"\{[^{}]*\"input_i\"[^{}]*\}", mess, re.S).group(0))
    af = (f"loudnorm=I={lufs}:TP=-1.5:LRA=11:measured_I={werte['input_i']}:measured_TP={werte['input_tp']}:"
          f"measured_LRA={werte['input_lra']}:measured_thresh={werte['input_thresh']}:"
          f"offset={werte['target_offset']}:linear=true,aresample={RATE}")
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(eingang), "-af", af, "-ar", str(RATE), "-ac", "2",
                    "-c:a", "libvorbis", "-q:a", "6", str(ausgang)], check=True)


def lesen_gestreckt(pfad: Path, faktor: float) -> np.ndarray:
    roh = subprocess.run(["ffmpeg", "-v", "error", "-i", str(pfad), "-af", f"atempo={faktor:.6f}", "-ac", "2",
                          "-ar", str(RATE), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(roh, dtype=np.float32).reshape(-1, 2).copy()


def schneiden(roh: Path, aus: Path | None, bpm: float, takte: int, lufs: float = -16, intro_takte: int = 0,
              schlaege: int = 4, ueberblendung: float = 0.015, strecken: bool = True) -> dict:
    audio = lesen(roh)
    env = huellkurve(audio)
    gemessen, phase = tempo(env, bpm)
    roh_gemessen, faktor = gemessen, 1.0
    if strecken and abs(gemessen - bpm) / bpm > 0.003:
        # Auf Soll-Tempo strecken (ffmpeg atempo, Tonhöhe bleibt), damit Takt-Uhr und Naht stimmen.
        faktor = bpm / gemessen
        audio = lesen_gestreckt(roh, faktor)
        env = huellkurve(audio)
        gemessen, phase = tempo(env, bpm)
    start = taktanfang(env, gemessen, phase, schlaege)
    takt = schlaege * 60 / bpm
    start += intro_takte * takt
    verfuegbar = len(audio) / RATE - start - ueberblendung
    ziel_takte = takte
    if verfuegbar < takte * takt:
        ziel_takte = 2 ** int(math.floor(math.log2(max(1, verfuegbar / takt))))
    laenge = ziel_takte * takt
    info = {"bpm_soll": bpm, "bpm_gemessen": round(roh_gemessen, 2), "abweichung_prozent":
            round(100 * (roh_gemessen - bpm) / bpm, 2), "gestreckt": round(faktor, 4),
            "bpm_nachher": round(gemessen, 2), "start_s": round(start, 3), "takte": ziel_takte,
            "takte_soll": takte, "laenge_s": round(laenge, 3), "roh_s": round(len(audio) / RATE, 2)}
    if aus is None:
        return info
    a = int(round(start * RATE))
    n = int(round(laenge * RATE))
    x = int(round(ueberblendung * RATE))
    stueck = audio[a:a + n].copy()
    schwanz = audio[a + n:a + n + x]
    rampe = np.linspace(0, 1, len(schwanz), dtype=np.float32)[:, None]
    stueck[:len(schwanz)] = stueck[:len(schwanz)] * rampe + schwanz * (1 - rampe)
    wav = aus.with_suffix(".tmp.wav")
    import wave
    with wave.open(str(wav), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes((np.clip(stueck, -1, 1) * 32767).astype("<i2").tobytes())
    aus.parent.mkdir(parents=True, exist_ok=True)
    loudnorm(wav, aus, lufs)
    wav.unlink()
    return info


def main():
    p = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    p.add_argument("roh", type=Path)
    p.add_argument("aus", type=Path, nargs="?")
    p.add_argument("--bpm", type=float, required=True)
    p.add_argument("--takte", type=int, default=64)
    p.add_argument("--lufs", type=float, default=-16)
    p.add_argument("--intro-takte", type=int, default=0, help="Takte am Anfang, die nicht zum Loop gehören")
    p.add_argument("--nur-messen", action="store_true")
    p.add_argument("--nicht-strecken", action="store_true", help="Tempo nicht auf das Soll angleichen")
    a = p.parse_args()
    if not a.aus and not a.nur_messen:
        p.error("Ausgabedatei fehlt (oder --nur-messen)")
    info = schneiden(a.roh, None if a.nur_messen else a.aus, a.bpm, a.takte, a.lufs, a.intro_takte,
                     strecken=not a.nicht_strecken)
    print(json.dumps(info, ensure_ascii=False))


if __name__ == "__main__":
    sys.exit(main())
