#!/usr/bin/env bash
# Funkfilter für die Chefin (Aufgabe 3.13, GDD 15.5): macht aus normalen Sprachaufnahmen einen Funkspruch.
# Kette: Bandpass 300–3200 Hz (Telefon/Funk), Kompressor, leichte Verzerrung, Rauschteppich, Funk-Klick am Anfang
# und Squelch-Rauschen am Ende. Ausgabe als Ogg Vorbis, mono, 22,05 kHz (klein, Godot spielt es direkt).
#
#   tools/sfx/funkfilter.sh aufnahmen/ game/assets/voice/
#   tools/sfx/funkfilter.sh aufnahme.wav game/assets/voice/
#
# Eingabe: WAV, FLAC, MP3 oder OGG. Lautstärke wird auf etwa −16 LUFS gebracht.
set -euo pipefail

in="${1:?Eingabe (Datei oder Ordner) fehlt}"
out="${2:?Ausgabeordner fehlt}"
mkdir -p "$out"

filter='[0:a]aformat=channel_layouts=mono,aresample=22050,highpass=f=300,highpass=f=300,lowpass=f=3200,lowpass=f=3200,
acompressor=threshold=-20dB:ratio=6:attack=5:release=80:makeup=6,
asoftclip=type=atan:param=1.4,
loudnorm=I=-16:TP=-2:LRA=7,aresample=22050[voice];
anoisesrc=color=pink:amplitude=0.015:sample_rate=22050,highpass=f=400,lowpass=f=3000[hiss];
[voice][hiss]amix=inputs=2:duration=first:normalize=0[mixed];
anoisesrc=color=white:amplitude=0.25:sample_rate=22050:duration=0.04,afade=t=out:d=0.04[click];
anoisesrc=color=white:amplitude=0.18:sample_rate=22050:duration=0.18,lowpass=f=2500,afade=t=out:d=0.18[squelch];
[click][mixed][squelch]concat=n=3:v=0:a=1,aformat=channel_layouts=mono[outa]'

process() {
    local src="$1"
    local name
    name="$(basename "${src%.*}")"
    ffmpeg -hide_banner -loglevel error -y -i "$src" -filter_complex "$(echo "$filter" | tr -d '\n')" \
        -map '[outa]' -ac 1 -ar 22050 -c:a libvorbis -q:a 3 "$out/$name.ogg"
    echo "$out/$name.ogg"
}

if [[ -d "$in" ]]; then
    shopt -s nullglob nocaseglob
    for f in "$in"/*.{wav,flac,mp3,ogg}; do process "$f"; done
else
    process "$in"
fi
