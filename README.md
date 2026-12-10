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

## Stand (10. Dezember 2026)

Spielbarer Prototyp (Phase 1) mit Online-Koop über Steam und LAN. Alle reinen Code-Aufgaben aus Phase 3 und große Teile des Early-Access-Inhalts (Phase 5) sind vorgezogen. Tasten, Tests und Einzelheiten je Baustein stehen in [docs/PROTOTYP.md](docs/PROTOTYP.md), der Stand je Phase im [Umsetzungsplan](docs/UMSETZUNGSPLAN.md).

- **Spielarten:** Einzelspieler, zu zweit an einem Rechner, online zu zweit (Steam, LAN). Dazu der Rennmodus „Großer Preis“, Zombiemeister und Duell 1:1 oder 2:2 (Zombiemeister und Duell 1:1 auch online) sowie Schwierigkeitsstufen („Schichten“).
- **Inhalt:** fünf Biome (Strandpromenade, Campingplatz, Kleingartenkolonie, Seebrücke und Hafen, Vulkan-Freizeitpark) mit einem Abschlussboss je Biom und dem Finalboss „Der Kunde“ im Vulkan. Sieben Wagen (Eiswagen, Müllwagen, Rasenmäher-Traktor, Hochzeitslimousine, Pizza-Roller, Feuerwehr-Oldtimer, Fahrschulwagen), Fuhrpark und lokale Bestenliste in der Firmenzentrale, Replay-Taste und Streamer-Modus.
- **Grafik:** Blockbench-Modelle mit Pixeltexturen in der Palette für alle Wagen, Gegner und Bosse, per Skript erzeugt; der Handfeinschliff ist offen ([Art-Bible](docs/ART-BIBLE.md)).
- **Ton:** Musik mit ACE-Step, die im Takt von Etappe, Lieferzone, Boss und Rundenende wechselt; KI-Geräusche aus Stable Audio; Funksprüche der Chefin mit Fish Audio. Herkunft in [docs/ASSETS.md](docs/ASSETS.md).
- **Sprachen:** sieben, als Entwurf; die Sprachprüfung ist offen.
- **Steam-Vorarbeit:** Store-Texte, Capsule-Maße, Trailer-Drehbuch und Fotomodus ([docs/steam/](docs/steam/)), Presseseite ([presskit/](presskit/)), Build-Varianten Demo und Friend's Pass, [KI-Offenlegung](docs/KI-OFFENLEGUNG.md).

**Planung ohne Festtermine (seit 05.12.2026):** Kein Steam Next Fest. Der Early Access startet, wenn das Spiel fertig, ausgereift und gut ist; der Umsetzungsplan ordnet die Arbeit nach Abhängigkeiten.

**Offen:** Partnerkonto und Formalien (S-01), Duo-Tests und Steam-Test mit Menschen, Eiswagen-Textur mit Zeitmessung (S-09); danach Steam-Seite, Balancing, Sprachprüfung und der Early-Access-Test. Arbeitspakete in [docs/review/](docs/review/).

## Starten und testen

Godot 4.7.2 .NET öffnen, `game/project.godot` laden, einmal **Build**, dann **F5**. Alle Headless-Spieltests: `bash tools/spieltests.sh` (Windows: `tools\spieltests.ps1`). Weitere Tests stehen in [CLAUDE.md](CLAUDE.md) und [docs/PROTOTYP.md](docs/PROTOTYP.md).
