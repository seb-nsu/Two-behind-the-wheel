#!/usr/bin/env bash
# Retro-Klang für Geräusche aus dem SFX-Modell (Stable Audio 3 Small SFX): mono, 22,05 kHz, leicht bandbegrenzt,
# Lautheit angeglichen (kurze Geräusche −14 LUFS, Umgebung ambience_* −24 LUFS). Ausgabe Ogg Vorbis.
#
#   tools/sfx/ki_retro.sh <eingangsordner> game/assets/sfx/ki/
set -euo pipefail
in="${1:?Eingangsordner fehlt}"
out="${2:?Ausgabeordner fehlt}"
mkdir -p "$out"
shopt -s nullglob nocaseglob
for f in "$in"/*.{wav,flac,ogg,mp3}; do
    name="$(basename "${f%.*}")"
    lufs=-14
    [[ "$name" == ambience_* ]] && lufs=-24
    ffmpeg -hide_banner -loglevel error -y -i "$f" \
        -af "aformat=channel_layouts=mono,highpass=f=80,lowpass=f=9000,loudnorm=I=${lufs}:TP=-1.5:LRA=11,aresample=22050" \
        -ac 1 -ar 22050 -c:a libvorbis -q:a 4 "$out/$name.ogg"
    echo "$out/$name.ogg"
done
