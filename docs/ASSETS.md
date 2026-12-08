# Herkunft der Assets

Eine Zeile pro Asset, das ins Spiel oder auf die Steam-Seite kommt. Zweck: Belegen, woher etwas stammt, mit welchem Werkzeug und Tarif es entstanden ist, was von Hand daran gemacht wurde und unter welcher Lizenz es steht. Das braucht das Steam-Formular zur KI-Offenlegung (GDD 17.2 Punkt 3, Paket C-22) und jede spätere Rechtefrage. Angelegt am 05.12.2026 nach der Codex-Prüfung (T8); Musik führt ihr eigenes Protokoll in `musik_log.csv` ([MUSIKLISTE.md](MUSIKLISTE.md), Abschnitt 3.4).

## Regeln

- **Vor** dem Einbinden eintragen, nicht hinterher.
- Spiel-Assets kommen aus Blockbench, Aseprite oder eigenen Skripten. Meshy und Gemini-Bild nur für Referenzen und Ideen ([SETUP.md](SETUP.md)); landet trotzdem etwas davon im Spiel, gehört es mit Tarif und Lizenz hier hinein.
- Fremde Vorlagen (Fotos, Fahrzeugdesigns, Logos, Marken) nicht nachbauen. Der Eiswagen bleibt generisch, ohne Herstellerlogo und ohne erkennbares Vorbild.
- Quelldateien (`.bbmodel`, `.aseprite`) liegen in `E:\Claude\Spiele-Basis\assets\two\quelle\`, Referenzen in `assets\two\referenzen\`.

## Spalten

| Spalte | Inhalt |
| :--- | :--- |
| Datei | Pfad im Repo, z. B. `game/assets/fahrzeuge/eiswagen.glb` |
| Quelle | eigenes Modell, Skript, KI-Blockout (welcher Dienst), Fremd-Asset (URL) |
| Werkzeug und Tarif | z. B. Blockbench 4.x + Blockbench-MCP; Meshy Free / Pro; ACE-Step 1.5 lokal |
| Bearbeitung von Hand | was Sebastian geändert hat, mit grober Zeit |
| Lizenz und Namensnennung | eigene Rechte, CC BY 4.0 (wen nennen), CC0, MIT … |
| Referenzen | Bilder oder Vorbilder, an denen sich das Asset orientiert |
| Datum | wann eingebunden |

## Bestand

| Datei | Quelle | Werkzeug und Tarif | Bearbeitung von Hand | Lizenz und Namensnennung | Referenzen | Datum |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `game/assets/schriften/NotoSans.ttf` | Noto Sans Regular (Google, Ubuntu-Paket fonts-noto-core 20201225), unverändert | – | keine | SIL Open Font License 1.1, frei auch kommerziell; Lizenztext `OFL.txt` mitliefern (Credits) | – | 08.12.2026 |
| `game/assets/schriften/NotoSansCJK-Teilmenge.otf` | Noto Sans CJK SC 2.004 (Adobe/Google), auf die Zeichen der Spieltexte geschnitten | `tools/schriften.py` (fontTools) | keine | SIL Open Font License 1.1 (reservierter Name nur „Source“, die Teilmenge heißt weiter Noto); Lizenz in `game/assets/schriften/OFL.txt` | – | 08.12.2026 |
| `game/assets/sfx/*.wav` (23 Töne, Bimmel und Möwen-Kreischen seit 07.12.2026) | synthetisch erzeugt | `tools/sfx/sfx.py` (Python, fester Seed) | keine | eigene Rechte | – | 04.12.2026 |
| `docs/art/two-palette-32.*` | eigene Palette | Aseprite | von Sebastian bestätigt | eigene Rechte | Art-Bible | 04.12.2026 |
| `game/assets/modelle/fahrzeug_eiswagen.glb`, `fahrzeug_eiswagen_tuete.glb` (+ extrahierte Farb-PNGs) | eigenes Modell, Blockout von Claude per Blockbench-MCP; Quelle `art/blockbench/fahrzeug_eiswagen.bbmodel` (Kopie in `Spiele-Basis\assets\two\quelle\`) | Blockbench 5.2.4 + Blockbench-MCP 1.10.1, gltfpack 1.3 | noch keine (Textur folgt in S-09) | eigene Rechte | generischer Eiswagen, kein Vorbild; Art-Bible Kapitel 3 | 05.12.2026 |
| `game/assets/modelle/strand_rettungsturm.glb`, `strand_strandkorb.glb`, `strand_palme.glb`, `strand_strandbar.glb` | eigene Modelle, Blockouts von Claude per Skript `tools/blockbench/strand_modelle.py`; Quelle `art/blockbench/strand_*.bbmodel` | Python, Palette als einzige Textur | noch keine | eigene Rechte | generische Strandmöbel, kein Vorbild | 06.12.2026 |
| `game/assets/modelle/camping_wohnwagen.glb`, `camping_wohnwagen_ausgebrannt.glb`, `camping_zelt_orange/gruen/rot/blau.glb`, `camping_dixi.glb`, `camping_tanne.glb` (+ extrahierte Paletten-PNGs) | eigene Modelle, Blockouts von Claude per Skript `tools/blockbench/camping_modelle.py`; Quelle `art/blockbench/camping_*.bbmodel` | Python, Palette als einzige Textur | noch keine | eigene Rechte | generische Campingmöbel, kein Vorbild | 07.12.2026 |
| `game/assets/modelle/garten_*.glb` (Hecke, Zaun, Laube klein/groß, Zwergen-Statue rot/blau, Rasensprenger, Hydrant, Düngersack, Gewächshaus, Vogelscheuche, Komposter, Obstbaum, Vereinsheim, Festzelt; + extrahierte Paletten-PNGs) | eigene Modelle, Blockouts von Claude per Skript `tools/blockbench/garten_modelle.py`; Quelle `art/blockbench/garten_*.bbmodel` | Python, Palette als einzige Textur | noch keine | eigene Rechte | generische Gartensachen, kein Vorbild | 07.12.2026 |
| `game/assets/modelle/hafen_*.glb` (Container rot/blau/grün/orange, Kran-Container, Hafenmeisterei, Fischstand, Lagerhalle, Boot auf Hänger, Leuchtturm, Kutter, Poller, Portalkran, Fischfass; + extrahierte Paletten-PNGs) | eigene Modelle, Blockouts von Claude per Skript `tools/blockbench/hafen_modelle.py`; Quelle `art/blockbench/hafen_*.bbmodel` | Python, Palette als einzige Textur | noch keine | eigene Rechte | generische Hafensachen, kein Vorbild | 07.12.2026 |
| `game/assets/modelle/vulkan_*.glb` (Eingangssäule, Karussell, Riesenrad, Autoscooter, Bühne, Dino, Bude, Warteschlangen-Gitter, Lavafels, Magma-Fass, Piñata; + extrahierte Paletten-PNGs) | eigene Modelle, Blockouts von Claude per Skript `tools/blockbench/vulkan_modelle.py`; Quelle `art/blockbench/vulkan_*.bbmodel` | Python, Palette als einzige Textur | noch keine | eigene Rechte | generische Freizeitpark-Sachen, eigenes Maskottchen „Magmi“, kein Vorbild | 07.12.2026 |
| `game/assets/modelle/boss_*.glb` (König der Möwen + Flügel, Grillkönig + Deckel, Zwergenkönig, Hafenkrake + Tentakel, Vulki; + extrahierte Paletten-PNGs) | eigene Modelle, Blockouts von Claude per Skript `tools/blockbench/boss_modelle.py`; Quelle `art/blockbench/boss_*.bbmodel` | Python, Palette als einzige Textur | noch keine | eigene Rechte | eigene Figuren, kein Vorbild | 08.12.2026 |
| Fahrzeug (Rückfall ohne Modell), Gegner, Arena, Hof | Greybox aus Code (`game/src/World/Greybox.cs`, `ArenaBuilder.cs`, `VehicleController.cs`) | Godot-Primitive | – | eigene Rechte | – | laufend |
| `game/assets/modelle/fahrzeug_muellwagen.glb`, `fahrzeug_traktor.glb`, `fahrzeug_limousine.glb` und je `_turm.glb` (+ extrahierte Paletten-PNGs) | eigene Modelle, Blockouts von Claude per Skript `tools/blockbench/fahrzeug_modelle.py`; Quelle `art/blockbench/fahrzeug_*.bbmodel` (Kopie in `Spiele-Basis\assets\two\quelle\`) | Python, Palette als einzige Textur, Blockbench 5.2.4 zum Prüfen | noch keine | eigene Rechte | generische Wagen ohne Hersteller, Logo oder Vorbild | 07.12.2026 |
| `game/assets/modelle/fahrzeug_pizzaroller.glb`, `fahrzeug_feuerwehr.glb` und je `_turm.glb` (+ extrahierte Paletten-PNGs) | eigene Modelle, Blockouts von Claude per Skript `tools/blockbench/fahrzeug_modelle.py`; Quelle `art/blockbench/fahrzeug_pizzaroller*.bbmodel`, `fahrzeug_feuerwehr*.bbmodel` | Python, Palette als einzige Textur; in Blockbench noch nicht geprüft | noch keine | eigene Rechte | generischer Roller und Oldtimer ohne Hersteller, Logo oder Vorbild | 08.12.2026 |
| `game/assets/modelle/fahrzeug_fahrschule.glb` und `_turm.glb` (+ extrahierte Paletten-PNGs) | eigene Modelle, Blockouts von Claude per Skript `tools/blockbench/fahrschule_modell.py`; Quelle `art/blockbench/fahrzeug_fahrschule*.bbmodel` | Python, Palette als einzige Textur (in Blockbench noch nicht geprüft) | noch keine | eigene Rechte | generische Wagen ohne Hersteller, Logo oder Vorbild | 08.12.2026 |
| `game/assets/modelle/gegner_*.glb` (Zwerg, Böller-Zwerg, Möwe, Strandkrabbe, Spucker, Rettungsschwimmer, Maulwurf, Erdhügel, seit 07.12.2026 Quallen-Pfütze und Klammer-Krake; + extrahierte Paletten-PNGs) | eigene Modelle, Blockout von Claude als Würfel-Skript `tools/blockbench/gegner_blockouts.py`; Quellen `art/blockbench/gegner_*.bbmodel` (Kopie in `Spiele-Basis\assets\two\quelle\gegner\`) | Python-Skript (glTF direkt geschrieben), Blockbench 5.2.4 zum Nacharbeiten | noch keine (Feinschliff folgt in S-10) | eigene Rechte | generische Figuren ohne Vorbild; Art-Bible Kapitel 2 bis 4 | 05.12.2026 |
