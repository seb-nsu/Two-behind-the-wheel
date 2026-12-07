# Two Behind The Wheel (Zwei am Steuer)

Koop-Survivors-like für genau zwei Spieler in einem Fahrzeug: einer fährt, einer schießt.

- **Game Design Document (Gesamtstand):** [docs/GDD.md](docs/GDD.md)
- **Umsetzungsplan:** [docs/UMSETZUNGSPLAN.md](docs/UMSETZUNGSPLAN.md) (Phasen nach Abhängigkeiten, Meilensteine, wer macht was; keine Festtermine)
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

- **Hauptmenü** nach Spielart: Einzelspieler, zu zweit an einem Rechner, online zu zweit (Steam, LAN), dazu Sprache, Retro-Look und Lautstärke.
- **Neustart ohne Szenen-Neuladen:** Hauptszene `game/scenes/Game.tscn` bleibt bestehen und tauscht je Run `Main.tscn` aus.
- **Eiswagen-Modell** aus Blockbench im Spiel (Blockout, gefällt als Grafik; Pixel-Textur folgt), Quelle in `art/blockbench/`.
- **ACE-Step-Musik** eingerichtet, drei Probe-Tracks erzeugt, Musikrichtung passt. **Musik im Spiel:** Stücke wechseln im Takt mit Etappe, Lieferzone, Boss und Rundenende, Fanfaren und Effekte laufen im Takt, Musik- und Effekt-Lautstärke im Hauptmenü.
- **Sieben neue Gegnertypen** (Eimer-Zwerg, Möwe, Böller-Zwerg, Strandkrabbe, Maulwurf, Sonnencreme-Spucker, Rettungsschwimmer) mit Blockbench-Modellen für alle Gegner; Übersicht in GDD 10.1, Bildtest `--gegner-galerie=<ordner>`.
- **Biom 2 Campingplatz als Greybox:** im Hauptmenü wählbar, Kies-Gassen zwischen Parzellen, Gasflaschen mit Kettenreaktion, Dixi-Klos mit Stinkwolke, eigener Gegnermix.
- **Biom 5 Vulkan-Freizeitpark** (07.12.2026, ohne Finalboss): Lava-Bäche (HP-Verlust, Stoßstange brennt) mit Steinbrücken und Achterbahn-Dämmen samt Booster-Pads, Vulkan, Kirmes, Dino-Land; Magma-Fässer als Feuer-Rammbock, Piñatas mit Sonderkarte; 11 Blockbench-Modelle.
- **Biom 4 Seebrücke und Hafen** (07.12.2026): Holzstege über tiefem Becken (danebenfahren kostet 15 % HP, Rettungsring setzt an Land), Containerterminal, Fischereihafen, Leuchtturm; Fischfässer locken Möwen auf den Boden, Container vom Ladekran gegen Bosse; 14 Blockbench-Modelle.
- **Biom 3 Kleingartenkolonie** (07.12.2026): Ringweg und Gartenwege, Parzellen hinter Hecken (im Drift oder Turbo durchbrechen = eigene Abkürzung), weiche Beete, Teich, Vereinsheim; Gartenzwerg-Statuen mit Splittern, Düngersäcke mit Ätzwolke, Rasensprenger und Hydranten gegen Möwen; 15 Blockbench-Modelle.
- **KI-Offenlegung für Steam** entworfen (`docs/KI-OFFENLEGUNG.md`, Linie „offen“).
- **Testskripte ausgelagert:** alle Headless-Spieltests liegen in `game/src/Testing/` und laufen mit `tools/spieltests.sh`, auch gegen den exportierten Build.

**Planung ohne Festtermine (05.12.2026):** Kein Steam Next Fest. Der Early Access startet, wenn das Spiel fertig, ausgereift und gut ist; der Umsetzungsplan ordnet die Arbeit nach Abhängigkeiten.

Nächste Schritte: Partnerkonto beantragen, Duo-Tests und Steam-Test (Sebastian), Eiswagen-Textur mit Zeitmessung. Nach dem Go: Auswertung, Rammen-Balance sowie Fahrzeug 2 und Biom 2 als Greybox.

## Starten und testen

Godot 4.7.2 .NET öffnen, `game/project.godot` laden, einmal **Build**, dann **F5**. Alle Headless-Spieltests: `bash tools/spieltests.sh` (Windows: `tools\spieltests.ps1`). Weitere Tests stehen in [CLAUDE.md](CLAUDE.md) und [docs/PROTOTYP.md](docs/PROTOTYP.md).
