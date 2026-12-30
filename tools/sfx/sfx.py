#!/usr/bin/env python3
"""Retro-SFX für Zwei am Steuer (Aufgabe 3.13, GDD 15.5).

Erzeugt alle Spiel-Töne als 8-Bit-artige WAVs (22,05 kHz, 16 Bit, mono) aus Rezepten: Rechteck, Dreieck,
Rauschen, Tonhöhen-Rutschen, Hüllkurven und Bitcrusher. Deterministisch (fester Seed), damit derselbe Lauf
dieselben Dateien liefert.

    python3 tools/sfx/sfx.py                 # schreibt nach game/assets/sfx/
    python3 tools/sfx/sfx.py --out /tmp/sfx  # anderer Ordner
    python3 tools/sfx/sfx.py --only explosion

Die Dateinamen entsprechen den SfxId-Werten in game/src/Run/Sfx.cs in Kleinbuchstaben mit Unterstrich.
"""
import argparse
import os
import wave

import numpy as np

RATE = 22050
RNG = np.random.default_rng(2026)


def t(sec):
    return np.arange(int(sec * RATE)) / RATE


def osc(kind, freq, sec, duty=0.5):
    """freq: Zahl oder Array (Rutschen). Phase wird integriert, damit Sweeps sauber klingen."""
    n = int(sec * RATE)
    f = np.full(n, float(freq)) if np.isscalar(freq) else np.asarray(freq, dtype=float)[:n]
    phase = np.cumsum(f) / RATE % 1.0
    if kind == "square":
        return np.where(phase < duty, 1.0, -1.0)
    if kind == "triangle":
        return 4.0 * np.abs(phase - 0.5) - 1.0
    if kind == "saw":
        return 2.0 * phase - 1.0
    if kind == "sine":
        return np.sin(2 * np.pi * phase)
    raise ValueError(kind)


def noise(sec, hold=1):
    """Rauschen; hold > 1 hält Werte (tiefer, „körniger“ wie beim NES-Rauschkanal)."""
    n = int(sec * RATE)
    raw = RNG.uniform(-1, 1, n // hold + 1)
    return np.repeat(raw, hold)[:n]


def sweep(f0, f1, sec, curve=1.0):
    x = np.linspace(0, 1, int(sec * RATE)) ** curve
    return f0 + (f1 - f0) * x


def env(sig, attack=0.005, decay=0.0, sustain=1.0, release=0.05):
    n = len(sig)
    e = np.ones(n) * sustain
    a = min(n, int(attack * RATE))
    d = min(n - a, int(decay * RATE))
    r = min(n, int(release * RATE))
    if a:
        e[:a] = np.linspace(0, 1, a)
    if d:
        e[a:a + d] = np.linspace(1, sustain, d)
    if r:
        e[n - r:] *= np.linspace(1, 0, r)
    return sig * e


def exp_decay(sig, tau):
    return sig * np.exp(-t(len(sig) / RATE) / tau)


def lowpass(sig, cutoff):
    """Einfacher Einpol-Tiefpass."""
    alpha = 1 - np.exp(-2 * np.pi * cutoff / RATE)
    out = np.empty_like(sig)
    y = 0.0
    for i, x in enumerate(sig):
        y += alpha * (x - y)
        out[i] = y
    return out


def crush(sig, bits=6, hold=2):
    """Bitcrusher: weniger Stufen und Sample-and-hold für den Retro-Klang."""
    levels = 2 ** (bits - 1)
    s = np.round(sig * levels) / levels
    return np.repeat(s[::hold], hold)[:len(sig)]


def seq(*parts, gap=0.0):
    pad = np.zeros(int(gap * RATE))
    out = []
    for p in parts:
        out += [p, pad]
    return np.concatenate(out[:-1]) if out else np.zeros(1)


def note(freq, sec, kind="square", duty=0.5, release=0.03):
    if freq <= 0:
        return np.zeros(int(sec * RATE))
    return env(osc(kind, freq, sec, duty), release=release)


def arp(notes, kind="square", duty=0.5):
    return seq(*[note(f, s, kind, duty) for f, s in notes])


# ---------------------------------------------------------------- Rezepte

def s_level_up():
    return arp([(523, 0.07), (659, 0.07), (784, 0.07), (1047, 0.16)], duty=0.25)


def s_card_lock():
    return seq(note(392, 0.05, duty=0.125), note(784, 0.09, duty=0.125))


def s_team_spirit():
    a = arp([(523, 0.06), (659, 0.06), (784, 0.06), (1047, 0.22)], duty=0.25)
    b = arp([(659, 0.06), (784, 0.06), (988, 0.06), (1319, 0.22)], kind="triangle")
    return 0.6 * a + 0.4 * b


def s_veto():
    return env(osc("square", sweep(260, 120, 0.25), 0.25, duty=0.5), release=0.08)


def s_stop_open():
    return arp([(880, 0.06), (0, 0.04), (880, 0.06), (0, 0.04), (1175, 0.12)], duty=0.25)


def s_delivered():
    return arp([(659, 0.07), (784, 0.07), (988, 0.07), (1319, 0.3)], duty=0.25)


def s_missed():
    return env(osc("triangle", sweep(330, 140, 0.6, 0.7), 0.6), release=0.15)


def s_special():
    up = env(osc("square", sweep(400, 2100, 0.35, 0.6), 0.35, 0.25), release=0.05)
    sparkle = exp_decay(noise(0.3, 1), 0.08) * 0.3
    return seq(up, sparkle)


def s_swap():
    return env(osc("square", sweep(330, 990, 0.14), 0.14, 0.25), release=0.04)


def s_horn():
    # Eiswagen-Bimmel: zwei Töne, leicht verstimmt doppelt.
    a = seq(note(587, 0.14, duty=0.5), note(494, 0.2, duty=0.5))
    b = seq(note(590, 0.14, duty=0.25), note(497, 0.2, duty=0.25))
    return 0.6 * a + 0.4 * b


def s_timer_tick():
    return exp_decay(osc("square", 1200, 0.04, 0.125), 0.01)


def s_run_done():
    return arp([(523, 0.1), (523, 0.1), (659, 0.1), (784, 0.45)], duty=0.25)


def s_radio():
    # Funk-Klick + Rauschen + Piep (Chefin meldet sich).
    click = exp_decay(noise(0.03, 1), 0.006)
    hiss = lowpass(noise(0.12, 1), 3000) * 0.25
    beep = note(1400, 0.05, duty=0.5) * 0.6
    return seq(click, hiss, beep, note(1750, 0.05, duty=0.5) * 0.6)


def s_explosion():
    body = exp_decay(noise(0.6, 6), 0.16)
    boom = exp_decay(osc("sine", sweep(110, 35, 0.6), 0.6), 0.2)
    return crush(lowpass(body, 1800) * 0.9 + boom * 0.8, bits=6, hold=2)


def s_overheat():
    hiss = exp_decay(lowpass(noise(0.35, 1), 5000), 0.15) * 0.5
    fall = env(osc("square", sweep(700, 220, 0.3), 0.3, 0.5), release=0.06) * 0.5
    return hiss[:len(fall)] + fall


def s_reload_window():
    return exp_decay(osc("square", 1800, 0.06, 0.25), 0.03)


def s_perfect_reload():
    return arp([(880, 0.04), (1320, 0.04), (1760, 0.1)], duty=0.125)


def s_jam():
    clunk = exp_decay(noise(0.08, 8), 0.03)
    return seq(clunk, np.zeros(int(0.03 * RATE)), clunk * 0.8)


def s_ram_hit():
    thud = exp_decay(osc("sine", sweep(180, 60, 0.12), 0.12), 0.05)
    crack = exp_decay(noise(0.12, 3), 0.02) * 0.5
    return crush(thud + crack, bits=6)


def s_soft_serve():
    # „Plopp“ aus der Klappe.
    return env(osc("sine", sweep(900, 300, 0.07, 0.5), 0.07), release=0.03) * 0.7


def s_pop():
    # Gegner platzt: kurzer heller Knall mit Zucker-Knistern, Tonhöhe variiert im Spiel.
    blip = exp_decay(osc("square", sweep(1400, 2200, 0.04), 0.04, duty=0.25), 0.015)
    fizz = exp_decay(noise(0.04, 2), 0.012) * 0.35
    return crush(blip * 0.6 + fizz, bits=5)


def s_shockwave():
    # Druckwelle ohne Feuer (30.12.2026): tiefer Stoß, der nach unten wegrutscht, mit etwas Luft.
    boom = exp_decay(osc("sine", sweep(150, 42, 0.45, 0.5), 0.45), 0.15)
    air = exp_decay(lowpass(noise(0.45, 4), 700), 0.1) * 0.6
    return crush(boom + air, bits=6)


def s_shatter():
    # Eis oder Keramik zerspringt: heller Knacks, dann fallende Splitter.
    crack = exp_decay(noise(0.3, 1), 0.02) * 0.8
    bits_ = np.zeros(int(0.3 * RATE))
    for start, freq in [(0.02, 3100), (0.06, 2500), (0.1, 3600), (0.15, 2800), (0.19, 3300)]:
        ping = exp_decay(osc("triangle", freq, 0.08), 0.02) * 0.45
        i = int(start * RATE)
        bits_[i:i + len(ping)] += ping[:len(bits_) - i]
    return crush(crack + bits_, bits=6)


def s_splash():
    # Etwas Nasses klatscht auf: dumpfer Schlag und auslaufendes Rauschen.
    slap = exp_decay(osc("sine", sweep(420, 110, 0.3, 0.4), 0.3), 0.05)
    wet = exp_decay(lowpass(noise(0.3, 2), 2600), 0.08) * 0.8
    return crush(slap * 0.7 + wet, bits=6)


# Die Bimmel (chime) kommt seit 19.12.2026 aus dem Leitmotiv im Code (core/Audio/Leitmotiv.cs), nicht mehr von hier.


def s_gull_screech():
    # Mutanten-Möwe stößt herab (07.12.2026): zwei schrille, abfallende Kreischer mit rauem Rand, leicht verzerrt.
    def cry(f0, f1, sec):
        tone = osc("square", sweep(f0, f1, sec, 0.6), sec, duty=0.2) * 0.6 + osc("sine", sweep(f0 * 1.5, f1 * 1.5, sec, 0.6), sec) * 0.3
        rasp = noise(sec, 2) * 0.25
        return env(tone + rasp, attack=0.01, release=0.05)
    return crush(seq(cry(2600, 1700, 0.14), cry(2300, 1300, 0.22), gap=0.03), bits=5)


def s_fanfare():
    # Der Schlusskunde ruft (11.12.2026): Signal-Triole, dann Aufstieg zum hohen C, zweistimmig.
    a = arp([(523, 0.09), (0, 0.03), (523, 0.09), (0, 0.03), (523, 0.09), (659, 0.13), (784, 0.13), (0, 0.04),
             (659, 0.09), (784, 0.09), (1047, 0.5)], duty=0.25)
    b = arp([(392, 0.09), (0, 0.03), (392, 0.09), (0, 0.03), (392, 0.09), (523, 0.13), (659, 0.13), (0, 0.04),
             (523, 0.09), (659, 0.09), (784, 0.5)], kind="triangle")
    return 0.6 * a + 0.4 * b


def s_evolution():
    # Waffen-Evolution (11.12.2026): schneller Lauf über zwei Oktaven, Glitzern, Schlusston.
    run = arp([(392, 0.05), (523, 0.05), (659, 0.05), (784, 0.05), (1047, 0.05), (1319, 0.05), (1568, 0.07)], duty=0.125)
    top = seq(note(1568, 0.08, duty=0.25), np.zeros(int(0.03 * RATE)), note(2093, 0.45, duty=0.25))
    sparkle = exp_decay(noise(0.35, 1), 0.1) * 0.2
    return seq(run, top + np.pad(sparkle, (0, max(0, len(top) - len(sparkle))))[:len(top)])


RECIPES = {
    "level_up": s_level_up,
    "card_lock": s_card_lock,
    "team_spirit": s_team_spirit,
    "veto": s_veto,
    "stop_open": s_stop_open,
    "delivered": s_delivered,
    "missed": s_missed,
    "special": s_special,
    "swap": s_swap,
    "horn": s_horn,
    "timer_tick": s_timer_tick,
    "run_done": s_run_done,
    "radio": s_radio,
    "explosion": s_explosion,
    "overheat": s_overheat,
    "reload_window": s_reload_window,
    "perfect_reload": s_perfect_reload,
    "jam": s_jam,
    "ram_hit": s_ram_hit,
    "soft_serve": s_soft_serve,
    "pop": s_pop,
    "gull_screech": s_gull_screech,
    "fanfare": s_fanfare,
    "evolution": s_evolution,
    # Neue Töne hinten anfügen: Der Zufall läuft durch, sonst ändern sich die älteren.
    "shockwave": s_shockwave,
    "shatter": s_shatter,
    "splash": s_splash,
}


def write_wav(path, sig, peak=0.8):
    sig = np.asarray(sig, dtype=float)
    m = np.max(np.abs(sig)) or 1.0
    pcm = np.int16(np.clip(sig / m * peak, -1, 1) * 32767)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(pcm.tobytes())


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", default=os.path.join(here, "..", "..", "game", "assets", "sfx"))
    ap.add_argument("--only", nargs="*")
    args = ap.parse_args()
    os.makedirs(args.out, exist_ok=True)
    for name, fn in RECIPES.items():
        if args.only and name not in args.only:
            continue
        path = os.path.join(args.out, f"{name}.wav")
        write_wav(path, fn())
        print(f"{path}  {os.path.getsize(path) // 1024} KB")


if __name__ == "__main__":
    main()
