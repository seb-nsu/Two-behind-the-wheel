# Two Behind The Wheel (Zwei am Steuer)

Koop-Survivors-like für genau zwei Spieler in einem Fahrzeug: einer fährt, einer schießt.

- **Game Design Document (Gesamtstand):** [docs/GDD.md](docs/GDD.md)
- **Umsetzungsplan:** [docs/UMSETZUNGSPLAN.md](docs/UMSETZUNGSPLAN.md) (Phasen, Meilensteine, wer macht was)
- **Einrichtung (Godot, CI, Spiele-Basis, MCP):** [docs/SETUP.md](docs/SETUP.md)
- **Projekt-Werkzeuge (gltfpack, Godot-Tests, godot-ai, Simulation):** [docs/WERKZEUGE.md](docs/WERKZEUGE.md)
- **Prototyp (was gebaut ist, Tasten, Tests):** [docs/PROTOTYP.md](docs/PROTOTYP.md)
- **Art-Bible und Palette:** [docs/ART-BIBLE.md](docs/ART-BIBLE.md), [docs/art/](docs/art/)
- **Musik (Trackliste, ACE-Step-Prompts, Protokoll):** [docs/MUSIKLISTE.md](docs/MUSIKLISTE.md), [docs/musik_log.csv](docs/musik_log.csv)
- **Herkunft der Assets:** [docs/ASSETS.md](docs/ASSETS.md)
- **Review 12/2026 und Arbeitspakete:** [docs/review/](docs/review/) (Pakete C-xx für Claude, S-xx für Sebastian)
- **Quellen:** [docs/quellen/](docs/quellen/) (ursprüngliches Konzept-PDF und ausgearbeitete Tech-Spec)

## Stand (5. Dezember 2026)

Spielbarer Prototyp (Phase 1) mit Online-Koop über Steam und LAN, Hof-Onboarding, Strandpromenade, Kartenwahl und 15-Minuten-Runde. Neu am 05.12.:

- **Hauptmenü** nach Spielart: Einzelspieler, zu zweit an einem Rechner, online zu zweit (Steam, LAN), dazu Sprache und Retro-Look.
- **Neustart ohne Szenen-Neuladen:** Hauptszene `game/scenes/Game.tscn` bleibt bestehen und tauscht je Run `Main.tscn` aus.
- **Eiswagen-Modell** aus Blockbench im Spiel (Blockout; Pixel-Textur folgt), Quelle in `art/blockbench/`.
- **ACE-Step-Musik** eingerichtet, drei Probe-Tracks erzeugt.

Nächste Schritte: Duo-Tests und Steam-Test (Sebastian), Eiswagen-Textur mit Zeitmessung, danach Auswertung, Rammen-Balance und neue Gegner.

## Starten und testen

Godot 4.7.2 .NET öffnen, `game/project.godot` laden, einmal **Build**, dann **F5**. Tests und Headless-Läufe stehen in [CLAUDE.md](CLAUDE.md) und [docs/PROTOTYP.md](docs/PROTOTYP.md).
