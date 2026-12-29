# Art-Bible „Zwei am Steuer“ (Entwurf 04.12.2026, Palette bestätigt, Voxel-Look entschieden 08.12.2026)

Eine Seite, damit Modelle, Texturen und Oberfläche über Monate zusammenpassen und KI-Blockouts nicht im Stil driften. Grundlage: GDD Kapitel 3 (Look) und 15.5 (Pipeline). **Status:** Palette von Sebastian am 04.12.2026 bestätigt. Formen, Polygon-Richtwerte und Mützen-Formen sind noch Vorschlag (Paket S-08).

## 1. Leitbild

Sommer-Chaos auf PS1-Niveau: Voxel-Low-Poly aus Blockbench, kräftige Farben, klare Silhouetten, ein bisschen schief und albern.

**Entschieden 08.12.2026:** Der Look ist Voxel mit den Farben der 32er-Palette. So sind die Wagen, Bosse, Gegner und
Requisiten schon gebaut (`tools/blockbench/*.py`, Palette als einzige Textur). Glatte Modelle mit Fasen und
PBR-Material (Meshy, Asset-Packs, `teile.py` der Spiele-Basis) passen nicht dazu und kommen nur als Vorlage für Maße
oder Gelenke in Frage (Prüfung 09.12.2026: `docs/pruefung-2026-12-09.md`). Man soll in einem 3-Sekunden-Clip auf dem Handy erkennen, was Wagen, was Gegner, was Beute ist.

**Lesbarkeit vor Detail.** Spieler, Gegner und Beute müssen sich in Form **und** Helligkeit unterscheiden, nicht nur im Farbton.

## 2. Palette (bestätigt 04.12.2026)

32 Farben, Dateien in `docs/art/`:
- `two-palette-32.gpl` (Aseprite: Palette laden; auch GIMP, Blockbench über Import)
- `two-palette-32.hex`, `two-palette-32.png` (1 Pixel je Farbe, für Shader und Godot)
- `two-palette-32-vorschau.png` (Übersicht mit Namen)

| Gruppe | Farben | Wofür |
| :--- | :--- | :--- |
| Neutral | Tinte `#1a1423`, Schatten, Asphalt, Beton, Nebel, Sahne `#fffaf0` | Konturen, Straßen, Schrift, Schatten (nie reines Schwarz) |
| Warm | Schokolade, Holz, Waffel, Sand, Hellsand, Haut | Promenade, Holz, Zwerge, Waffelräder |
| Erdbeere | `#8e1f3a` / `#e0436b` / `#ff9fb8` | Sorte und Mütze Erdbeere, Eiswagen-Akzent |
| Pistazie | `#2f5d2e` / `#6fae3a` / `#b8e07a` | Sorte und Mütze Pistazie, Pflanzen |
| Blaubeere | `#23306e` / `#3f6fe0` / `#9fc2ff` | Sorte und Mütze Blaubeere |
| Meer und Himmel | Meer tief, Meer, Gischt, Himmel, Himmel hell | Strand, Wasser, Fenster |
| Gold, Signal | Bronze, Gold, Zitrone, Signalorange `#ff7a2e` | XP-Gold, Lieferzone, Warnungen, Funken |
| Elite / Boss | `#5b2a86` / `#a35fe0` | nur Elite und Boss, damit Gefahr sofort auffällt |

Regeln:
- Jede Textur nutzt nur diese 32 Farben. Neue Farbe nur nach Absprache, dann hier eintragen.
- Je Objekt höchstens drei Farbgruppen plus Neutral.
- **Farbsehschwäche:** Erdbeere und Pistazie sind für Rot-Grün-Schwache schwer zu trennen. Deshalb tragen die Mützen zusätzlich eine Form (Erdbeere: Kugel oben, Pistazie: Zipfel, Blaubeere: Krempe) und haben unterschiedliche Helligkeit. Die Anzeige der Sorte im HUD zeigt dasselbe Symbol.
- Signalorange und Elite-Violett sind reserviert für Gefahr und Hinweise; nicht als Dekoration.

## 3. Formen

- Große, einfache Grundkörper; Rundungen mit 6 bis 8 Kanten.
- Übertriebene Proportionen: Eiswagen kurz und hoch, Riesentüte auf dem Dach, Räder etwas zu groß.
- Zwerge: Kopf und Mütze sind ein Drittel der Höhe. Die Mütze ist das wichtigste Erkennungsmerkmal.
- Silhouetten-Test: Jedes Modell als schwarze Fläche muss erkennbar bleiben.

## 4. Polygone und Texturen

| Objekt | Dreiecke (Richtwert) | Textur |
| :--- | :--- | :--- |
| Fahrzeug | 400 bis 800 | 128 × 128 |
| Boss | 600 bis 1.000 | 128 × 128 |
| Gegner (Masse, MultiMesh) | 80 bis 200 | 64 × 64, Mützenfarbe per Instanzfarbe |
| Requisit (Schirm, Sandburg, Kiosk) | 50 bis 300 | 64 × 64, gern ein gemeinsamer Atlas |
| Kunde | 150 bis 300 | 64 × 64 |

- Pixel-Art-Texturen, Filter „Nearest“, keine Mipmaps im PS1-Modus.
- **Böden** haben keine Texturdatei, sondern ein Pixelmuster aus dem Shader `game/shaders/spatial_welt_boden.gdshader`
  (8 Pixel je Meter, Muster je Bodenart: Sand, Gras, Asphalt, Pflaster, Planken, Basalt, Wasser, Lava, Kies,
  Waldboden). Hell- und Dunkelstufen leiten sich aus der Bodenfarbe ab. Ein Einrasten auf die Palette ist eingebaut
  (`palette_snap`), aber aus: Die Palette hat für Sand, Beton und nassen Sand keine Mitteltöne, der Strand sprang auf
  Zitrone und Lachs. **Offen für Sebastian:** Palette um drei bis vier Bodentöne erweitern (Sand mittel, Beton,
  nasser Sand, Waldboden)? Dann kann das Einrasten an.
- **Pixeltexturen der Skript-Modelle (09.12.2026):** Wagen, Gegner und Bosse aus den Würfel-Skripten bekommen mit
  `tools/blockbench/pixeltexturen.py` je einen eigenen Atlas (16 px je Meter, also 1 Pixel je Blockbench-Einheit, nur
  Palettenfarben): 1-px-Kante in der dunklen Stufe, helle Pixelreihe oben an Seitenflächen, dunklere Unterseiten,
  Muster je Stoff (Holzmaserung, Glanzstreifen auf Lack und Metall, Spiegelstreifen auf Glas, Reifenprofil). Große
  Flächen werden auf höchstens 48 px gestaucht. Die `.bbmodel` tragen den Atlas, dort oder in Aseprite lässt er sich
  von Hand weitermalen. Der Eiswagen (in Blockbench gebaut) behält sein Modell, nur seine 16-px-Texturen sind ersetzt.
  Requisiten bleiben vorerst einfarbig je Fläche (Atlas wäre bei hunderten Instanzen kein Gewinn).
- Keine Normal-Maps, kein PBR. Schattierung steckt in der Textur (eine helle, eine dunkle Stufe je Fläche) plus PS1-Shader-Licht.
- Ein Pixel der Textur soll auf dem Bildschirm bei Standard-Kamera etwa 2 bis 3 Bildpunkte groß sein. Daraus folgt die Texturgröße.

## 5. Schattierung und Shader

- PS1-Shader aus `game/shaders/` (Vertex-Snapping, affines Mapping, Farbtiefe reduziert). F5 schaltet im Spiel um.
- Licht: eine warme Sonne, ein kühles Umgebungslicht. Jedes Biom hat seit 09.12.2026 eigene Werte für Himmel, Sonne,
  Umgebungslicht und Nebel (`game/src/World/BiomeLook.cs`): Strand kräftig blau, Campingplatz goldener Nachmittag,
  Kleingarten hell, Hafen diesig, Vulkan orange-violett. Der Nebel beginnt erst hinter dem Spielbereich der Kamera.
- Hinter den Arena-Rändern liegt ein Umland (Boden in Biomfarbe, Meer östlich von Strand und Hafen, Silhouetten aus
  Dünen, Wald, Häusern oder Bergen), damit die Welt nicht im Grau endet.
- **Lebendigkeit (09.12.2026):** Palmen, Tannen, Obstbäume, Schirme, Fahnen und Wäsche wiegen im Wind
  (Material-Wert `ps1_sway` im PS1-Shader, Ausschlag wächst mit der Höhe, Phase nach Ort). Boote auf See und im Hafen
  schaukeln (`Bobber`). Lagerfeuer rauchen und sprühen Funken, der Vulkan raucht, über dem Lavasee fliegen Funken
  (CPU-Partikel als kleine Würfel, `game/src/World/Ambience.cs`). Keine `instance uniform` im PS1-Shader: Die Arenen
  haben Tausende Meshes, der Puffer für Instanz-Werte (4096) läuft sofort über.
- **Leuchten und Explosionen (29.12.2026):** Glow nur für Turbo, Scheinwerfer und den Kern großer Explosionen (Farben über 1,
  Schwelle 1,6). Explosionen ab 2,5 m Radius: Ring, heller Kern, dann Rauchwürfel und dunkler Fleck. „Weniger Blitze“ lässt den
  Kern weg (`game/src/World/LightEffects.cs`).
- **Treffer und Zustände (Prüfbericht 09.12.2026):** Treffer blitzen getaktet (2 Ticks hell, 2 normal, 2 hell).
  Unverwundbarkeit (Dachsprung, Heilige Granate, Boxencrew) zeigt ein hell-kühler Überzug mit 50 % Dither, ohne
  Blinken. Möwe, Klammer-Krake und Spucker kündigen ihren Angriff 0,3 s vorher an (Flattern und Rot, Ducken,
  Aufblähen).
- Unshaded nur für Effekte, Ringe und Anzeigen.

## 6. Ablauf und Ablage

1. Blockout in Blockbench (gern per MCP durch Claude), Maßstab 1 Einheit = 1 Meter / 16 Pixel.
2. Feinschliff von Hand in Blockbench, Textur in Aseprite mit dieser Palette.
3. Export `.glb`, dann `gltfpack -noq` (nie `-c` oder `-cc`, Godot kann das nicht importieren).
4. Quelldateien (`.bbmodel`, `.aseprite`) nach `Spiele-Basis\assets\two-behind-the-wheel\quelle\`, fertige `.glb` und PNG ins Repo unter `game/assets/modelle/`. Die `.bbmodel` und die Roh-Exporte zusätzlich unter `art/blockbench/` im Repo (klein, damit gesichert).
5. Dateinamen: `fahrzeug_eiswagen.glb`, `gegner_zwerg.glb`, `prop_strandschirm.glb`, Texturen gleich benannt mit `.png`.

## 7. Offen für Sebastian

- Mützen-Formen (Kugel, Zipfel, Krempe) so in Ordnung?
- Polygon-Richtwerte nach dem ersten fertigen Eiswagen anpassen. Der Blockout vom 05.12.2026 liegt bei rund 570 Dreiecken (Karosserie mit Rädern 440, Tüte 128), also mitten im Richtwert.
