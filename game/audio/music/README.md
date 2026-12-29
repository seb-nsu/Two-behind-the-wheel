# Musik

Fertige Stücke als `<track-id>.ogg` (OGG Vorbis, 44,1 kHz, Stereo), Track-IDs wie in [docs/MUSIKLISTE.md](../../../docs/MUSIKLISTE.md).
Der Musik-Spieler (`game/src/Audio/MusicPlayer.cs`) lädt sie selbst, setzt Loop, Tempo und Takt und fällt bei
fehlenden Stücken auf die Rückfall-Kette zurück (z. B. `b1_strand_stufe3` → `stufe2` → `stufe1`), am Ende auf
einen im Code erzeugten Platzhalter im richtigen Tempo.

Seit 10.12.2026 liegen hier die zwölf Demo-Loops (Fassung A), lokal mit ACE-Step erzeugt (`tools/musik/demo.py`) und
automatisch geschnitten (`tools/musik/loop.py`), Herkunft in [musik_log.csv](../../../docs/musik_log.csv). Ohne LFS, damit
Cloud und CI sie auch haben. Die B-Fassungen und Rohdateien bleiben in `Spiele-Basis\assets\two-behind-the-wheel\generiert\ace-step\demo\`.
