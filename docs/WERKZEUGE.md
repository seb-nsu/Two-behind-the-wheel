# Werkzeuge: gltfpack, gdUnit4Net, godot-ai, Simulation

Musik mit ACE-Step: siehe [MUSIKLISTE.md](MUSIKLISTE.md), Abschnitt 3.0 (Skript der Spiele-Basis, kein Projekt-Werkzeug).

**Stand:** 4. Dezember 2026 · ergänzt [SETUP.md](SETUP.md)

Alles hier läuft **gleich auf Sebastians Windows-Rechner und in der Cloud**. Für jeden Schritt gibt es ein Skript-Paar mit derselben Bedienung: `.ps1` für Windows, `.sh` für Linux (Cloud und CI). Läuft der PC, wird dort gearbeitet; sonst übernimmt die Cloud mit demselben Repo-Stand.

| Werkzeug | Wofür | Wo es liegt | Windows | Linux / Cloud | CI |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **gltfpack 1.3** (meshoptimizer, MIT) | Blockbench-Exporte verkleinern (Meshy nur für Referenzen) | `tools/bin/` (nicht eingecheckt) | `tools\install-tools.ps1` | `tools/install-tools.sh`, ruft `setup-cloud.sh` automatisch auf | nicht nötig |
| **gdUnit4Net** (API 5.0.0, Adapter 3.0.0, MIT) | Godot-Tests in C# (`game/test/`) | NuGet, kommt beim Build | `tools\test.ps1` | `tools/test.sh` | Schritt „Godot-Tests“ |
| **Schriften** (fontTools, Noto Sans CJK 2.004, OFL) | CJK-Teilmenge für alle Spieltexte neu schneiden (Plan 5.9) | Quelle in `tools/bin/noto/` (nicht eingecheckt), Ergebnis `game/assets/schriften/` | `tools\schriften.ps1` | `tools/schriften.sh` | Texte-Test prüft die Abdeckung |
| **Übersetzungsentwürfe** (`tools/entwurf.py`) | Stand, offene und veraltete Texte, Einspielen, Abnahme (Plan 5.10/5.11) | im Repo | `python tools\entwurf.py status` | `python3 tools/entwurf.py status` | Kern-Test `Uebersetzungsentwuerfe_sind_sauber` |
| **Leitmotiv-Hörproben** (`tools/Leitmotiv`) | Eiswagen-Leitmotiv in allen Varianten und Biom-Tonarten als WAV | im Repo | `dotnet run --project tools\Leitmotiv -- --ziel=leitmotiv` | `dotnet run --project tools/Leitmotiv -- --ziel=leitmotiv` | – |
| **Bot-Simulation** (`tools/Simulation`) | Balancing, Rollen-Auslastung, Solo-Prüfung | im Repo | `dotnet run -c Release -- --runs=16` | dasselbe | Job „Bot-Simulation“, Bericht als Artefakt |

## Einmalig einrichten

**Windows (PC):** im Repo-Ordner `E:\Claude\Spiele-Basis\projekte\two-behind-the-wheel`. Godot und gltfpack kommen aus `E:\Claude\Spiele-Basis\werkzeuge\` (Godot in der Version aus `.godot-version`, gltfpack wird nur kopiert, wenn die Version passt, sonst heruntergeladen). Liegt die Spiele-Basis woanders: `SPIELE_BASIS` setzen.

```powershell
powershell -ExecutionPolicy Bypass -File tools\install-tools.ps1
powershell -ExecutionPolicy Bypass -File tools\test.ps1
```

Danach Godot öffnen. godot-ai ist schon aktiv (Projekt → Projekteinstellungen → Plugins). Beim ersten Öffnen einmal „Build“ drücken.

**Cloud:** `tools/setup-cloud.sh` (Setup-Skript der Umgebung) installiert gltfpack mit. Von Hand: `bash tools/install-tools.sh`, Tests mit `bash tools/test.sh`.

## gltfpack: Blockbench-Export → Godot

```bash
bash tools/gltfpack.sh  <eingabe.glb|ordner> <ausgabe.glb|ordner> [gltfpack-Optionen]     # Linux/Cloud
tools\gltfpack.ps1      <eingabe.glb|ordner> <ausgabe.glb|ordner> [gltfpack-Optionen]     # Windows
```

Nützliche Optionen:

| Option | Wirkung |
| :--- | :--- |
| `-si 0.3` | auf etwa 30 % der Dreiecke vereinfachen (für den PS1-Look meist der größte Gewinn) |
| `-tw` | Texturen als WebP einbetten (kleiner im Repo; Godot komprimiert beim Import ohnehin neu) |
| `-tl 512` | Texturen auf höchstens 512 px begrenzen (nur zusammen mit `-tw` oder `-tc`) |
| `-tc` | Texturen als KTX2/BasisU |

**Wichtig, in Godot 4.7.2 geprüft (04.12.2026):** Standardmäßig quantisiert gltfpack die Vertex-Daten (`KHR_mesh_quantization`). Das **kann Godot nicht importieren**, die Datei wird abgelehnt. Die Skripte setzen deshalb immer `-noq` und verweigern `-c/-cc/-cz` (`EXT_meshopt_compression`, ebenfalls nicht unterstützt). Getestet und funktionierend: `-noq` allein, `-si`, `-tw`, `-tc`, `-tl`; Animationen (Fox-Beispiel) bleiben erhalten. Beispiel DamagedHelmet: 3,7 MB → 0,6 MB mit `-tw -tl 256`.

### Beispiel Eiswagen (C-19, 05.12.2026)

1. **Blockout in Blockbench** (Format „Generic Model“, 16 Einheiten = 1 Meter, Boden bei y = 0, Front nach −Z, Ausgabe-Klappe nach +X). Je Material eine 16-px-Textur in einer Palettenfarbe (`docs/art/two-palette-32.hex`). Gruppen: `karosserie`, `raeder`, `tuete` (Drehpunkt 0, 45, 6).
2. **Zwei Exporte**, weil sich die Tüte als Turm dreht: einmal ohne Gruppe `tuete` → `fahrzeug_eiswagen_roh.glb`, einmal nur `tuete` → `fahrzeug_eiswagen_tuete_roh.glb` (glTF binär, Texturen eingebettet, Maßstab 16). Per MCP: Gruppe entfernen, `export_model` mit `codec_id: gltf`, rückgängig machen.
3. Quelle und Roh-Exporte nach `art/blockbench/` (klein, im Repo gesichert), Kopie der `.bbmodel` in `Spiele-Basis\assets\two-behind-the-wheel\quelle\`.
4. **gltfpack** ohne `-kn`, damit die Würfel je Material zu wenigen Meshes verschmelzen (Karosserie: 30 Draw-Calls → 13, 440 → 272 Dreiecke durch entfernte verdeckte Duplikate; die Räder bleiben eigene Nodes):
   ```powershell
   powershell -ExecutionPolicy Bypass -File tools\gltfpack.ps1 art\blockbench\fahrzeug_eiswagen_roh.glb game\assets\modelle\fahrzeug_eiswagen.glb -v
   ```
5. `godot --headless --path game --import`. Godot legt die Farbtexturen als `fahrzeug_eiswagen_N.png` daneben; die gehören mit ins Repo.
6. Im Spiel lädt `Ps1Model.Load` (`game/src/World/Ps1Model.cs`) die Datei und ersetzt jedes Material durch das PS1-Material mit der Textur des Modells. `VehicleController.BuildModel` setzt Karosserie und Tüte ein; fehlt eine Datei, bleibt die Greybox.
7. Sichtprüfung ohne Fenster-Klickerei: `godot --path game --write-movie <ordner>\f.png --fixed-fps 30 --quit-after 150 -- --ohne-hof` schreibt Einzelbilder.

Ablauf: Blockbench-Export unverändert nach `art/…` legen, mit gltfpack nach `game/assets/…` schreiben, nur die verkleinerte Fassung ins Spiel einbinden und eine Zeile in [ASSETS.md](ASSETS.md) eintragen. Meshy-Modelle sind laut [SETUP.md](SETUP.md) nur Referenz und Ideenfindung, kein Spiel-Asset (Codex-Prüfung T8). Die gltfpack-Optionen funktionieren für beide Quellen gleich.

## Gegner-Blockouts aus dem Skript (C-08, Plan 3.5)

`tools/blockbench/gegner_blockouts.py` beschreibt alle Gegnermodelle als Würfel und schreibt sie als Blockbench-Datei und als `.glb`:

```bash
python3 tools/blockbench/gegner_blockouts.py art/blockbench --glb=game/assets/modelle
```

- Eine Textur für alle: die 32-Farben-Palette (32 × 1 Pixel), jede Würfelfläche zeigt auf ein Palettenpixel. Deshalb hat jedes Modell nur ein Material, und das Spiel zeichnet es per MultiMesh hundertfach (`game/src/Combat/EnemyModels.cs`).
- Maßstab wie beim Eiswagen (16 Einheiten = 1 m, Boden bei y = 0, Front nach −Z). Die Mütze des Zwergs fehlt absichtlich: Das Spiel setzt sie in der Eissorten-Farbe auf.
- **Feinschliff von Hand:** `.bbmodel` aus `art/blockbench/` (Kopie in `Spiele-Basis\assets\two-behind-the-wheel\quelle\gegner\`) in Blockbench öffnen, ändern, als glTF exportieren, mit `tools/gltfpack.sh` bzw. `.ps1` nach `game/assets/modelle/` schreiben. Das Spiel verschmilzt beim Laden alle Meshes einer Datei, ein Export mit einem Mesh je Würfel geht also auch. Danach das Skript nicht mehr über die Datei laufen lassen, sonst ist die Handarbeit weg.
- **Prüfen:** `godot --path game -- --gegner-galerie=<ordner>` stellt alle Gegner in eine Reihe vor den Wagen und speichert `gegner_galerie.png` (braucht ein Fenster, in der Cloud `xvfb-run … --rendering-driver opengl3`).

## Steam-Grafiken prüfen (Plan 3.22)

`bash tools/steam-bilder.sh ordner/` bzw. `tools\steam-bilder.ps1 ordner\` prüft Capsules, Bibliotheks-Grafiken und Screenshots gegen die Maßtabelle in [steam/CAPSULES.md](steam/CAPSULES.md) (Maße, PNG/JPEG, Logo mit Transparenz, mindestens fünf Screenshots in 16:9, Dateigröße). `--texte docs/steam/STORE-TEXTE.md` prüft die Länge der Kurzbeschreibungen. Reines Python ohne Zusatzpakete.

## gdUnit4Net: Godot-Tests in C#

Zwei Testebenen:

- `tests/ZweiAmSteuer.Core.Tests` (xUnit): reine Logik aus `core/`, ohne Godot. Bleibt wie bisher.
- `game/test/` (gdUnit4Net): alles, was echte Godot-Nodes braucht (Kamera, Szenen, Addons). Die Tests liegen im Spielprojekt, weil gdUnit4Net dafür Godot mit diesem Projekt startet.

Beispiel (`game/test/KoopCameraRigTest.cs`):

```csharp
[TestSuite]
[RequireGodotRuntime]          // nur wenn Godot-Nodes gebraucht werden; sonst läuft der Test ohne Godot, schneller
public class KoopCameraRigTest
{
    [TestCase]
    public void AttachSetztKameraUndStartposition() { … AssertThat(camera.Fov).IsEqual(45.0f); }
}
```

- Ausführen: `tools/test.sh` bzw. `tools\test.ps1` (Core und Godot), mit `core` oder `godot` nur eine Ebene, mit `spiel` nur die Headless-Spieltests, mit `komplett` alles wie in der CI. Godot läuft dabei ohne Fenster (`--headless`, siehe `game/.runsettings`).
- Godot sucht für alle Testskripte eine Stelle: `tools/godot-finden.ps1` bzw. `tools/godot-finden.sh`. Reihenfolge `GODOT_BIN`, `GODOT` (CI), dann auf dem PC `E:\Claude\Spiele-Basis\werkzeuge\godot\<.godot-version>\` (anderer Ort: `SPIELE_BASIS`), in der Cloud `godot` im PATH. Ein Pfad ohne „mono“ im Dateinamen (normale Godot-Fassung für die GDScript-Projekte, lädt kein C#, Folge: „Connection timeout“) wird mit Warnung übergangen. Die systemweite `GODOT_BIN` auf dem PC darf also auf die normale Fassung zeigen.
- Die Pakete hängen nur an der Konfiguration **Debug** (`game/Directory.Build.targets`). Beim Export fallen Testcode und Pakete heraus; zusätzlich schließt `export_presets.cfg` `test/*` aus.
- Der Test-Adapter legt beim Lauf `game/gdunit4_testadapter_v5/` an. Der Ordner ist in `game/.gitignore`; `test.ps1`, `test.sh` und die CI löschen ihn nach dem Lauf.
- `gdUnit4.analyzers` ist bewusst nicht dabei: braucht einen neueren C#-Compiler als das .NET-8-SDK.
- gdUnit4.api 5.0.0 ist offiziell für Godot 4.4 gebaut; mit 4.7.2 hier getestet (3 Tests grün). Adapter 3.2.0 wäre für 4.7 gebaut, braucht aber die Vorabversion 5.1.0-rc der API. Wechseln, sobald 5.1.0 stabil ist.

## Testabdeckung (coverlet)

Die Core-Tests sammeln die Abdeckung mit `coverlet.collector` (Paket C-30). Lokal:

```bash
dotnet test tests/ZweiAmSteuer.Core.Tests --collect:"XPlat Code Coverage" --results-directory coverage
python3 tools/ci/coverage.py coverage/*/coverage.cobertura.xml --min=85
```

Stand 04.12.2026: 93 % der Zeilen, 83 % der Zweige. Die CI schreibt die Tabelle je Ordner in die Zusammenfassung und schlägt unter 85 % fehl. Die Godot-Schale (`game/`) ist nicht erfasst; sie prüfen Smoke-, Hof- und Netz-Test.

## Entfernt am 04.12.2026 (Review 12/2026, Paket C-12)

Phantom Camera, GroveGames.BehaviourTree und Chickensoft LogicBlocks waren eingebunden, wurden im Spiel aber nicht benutzt (nur in eigenen Tests). Entfernt, weil unbenutzter Code mit grünen Tests Fortschritt vortäuscht und Pflege kostet:

- **Phantom Camera:** Die Spielkamera ist `KoopCameraRig`. Wieder aufnehmen, wenn Zwischensequenzen oder Splitscreen (Duell 2:2) kommen. Version 0.12.1.1, MIT, `github.com/ramokz/phantom-camera`.
- **BehaviourTree und LogicBlocks:** Gegner sind Structs im flachen Array; ein Baum je Gegner passt nicht zu diesem Modell, und für Boss-Phasen reicht eine `enum`-Zustandsmaschine im Kern (siehe Gegner-Archetypen, Paket C-07). LogicBlocks käme höchstens für den Spielablauf (Menü, Runde, Pause) in Frage.

## LimboAI: geprüft, nicht eingebaut

Geprüft am 04.12.2026 anhand von LimboAI 1.8.1 (Doku `getting-started/c-sharp.rst`, `deps.env`):

- **C# geht nur mit der Modul-Version.** Das ist ein eigener Godot-Build (Editor und Export-Vorlagen) mit eingebautem LimboAI. Die aktuelle Modul-Version baut auf Godot 4.7, als .NET-Variante gibt es sie mit eigenen NuGet-Paketen.
- **Die GDExtension-Version** (normales Godot, Addon in den Ordner) ist laut Autor mit C# **nicht erfolgreich getestet**. C#-Code könnte Bäume nur über `Call("…")` starten; eigene Aufgaben (Tasks) müssten in GDScript geschrieben werden. Sie ist außerdem gegen die API von Godot 4.6 gebaut.
- Für uns hieße das: entweder unser Godot gegen einen Fremd-Build tauschen (auch für CI, Export und Sebastians PC) oder die KI in GDScript schreiben. Beides passt nicht zur Entscheidung für C# mit dem offiziellen Godot.

Stattdessen: eigene Zustandsmaschinen im Kern (nach kurzem Umweg über GroveGames.BehaviourTree und LogicBlocks, siehe oben). Neu prüfen, falls LimboAI offizielle C#-Bindungen für die GDExtension liefert.

## godot-ai (Editor-MCP)

Addon `game/addons/godot_ai/` (hi-godot/godot-ai 4.4.2, MIT), unverändert kopiert aus `Spiele-Basis\werkzeuge\godot-addons\godot-ai-4.4.2\`. Der MCP-Server `godot-ai` ist global eingetragen (`werkzeuge\mcp\mcp.md`) und verbindet sich mit jedem offenen Editor, dessen Addon dieselbe Version hat. Plugin und Autoload `_mcp_game_helper` (Screenshots und Logs aus dem laufenden Spiel) sind in `project.godot` aktiv. Seit 04.12.2026 ist der Ordner `addons/godot_ai/*` vom Export ausgeschlossen (`export_presets.cfg`); das Export-Plugin des Addons streicht den Autoload dabei aus dem exportierten Projekt. Wird das Addon bis Anfang Januar 2027 nicht genutzt, fliegt es ganz raus (Review 8.1). Update: neue Version erst global in der Spiele-Basis, dann den Ordner hier ersetzen.
