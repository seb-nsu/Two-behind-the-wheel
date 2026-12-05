# Musik

Fertige Stücke als `<track-id>.ogg` (OGG Vorbis, 44,1 kHz, Stereo), Track-IDs wie in [docs/MUSIKLISTE.md](../../../docs/MUSIKLISTE.md).
Der Musik-Spieler (`game/src/Audio/MusicPlayer.cs`) lädt sie selbst, setzt Loop, Tempo und Takt und fällt bei
fehlenden Stücken auf die Rückfall-Kette zurück (z. B. `b1_strand_stufe3` → `stufe2` → `stufe1`), am Ende auf
einen im Code erzeugten Platzhalter im richtigen Tempo.

Bis die Demo-Stücke da sind, liegen hier die drei ACE-Step-Proben vom 05.12.2026 (nur lokal, nicht im Repo):
`tools/musik-proben.ps1` kopiert sie aus `Spiele-Basis\assets\two\generiert\ace-step\` als `menu_titel.ogg`,
`b1_strand_stufe1.ogg` und `boss_krabbe.ogg`.
