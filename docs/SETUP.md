# Einrichtung (Phase 0)

**Stand:** 2. Dezember 2026 · gehört zu [UMSETZUNGSPLAN.md](UMSETZUNGSPLAN.md), Phase 0

## Projektaufbau

| Pfad | Inhalt |
| :--- | :--- |
| `game/` | Godot-Projekt (`project.godot`, `ZweiAmSteuer.csproj`, `ZweiAmSteuer.sln`, Szenen, C#-Skripte) |
| `core/` | Reine Spiel-Logik ohne Godot (Stat-System, Event-Bus, später Karten, Balancing). Wird vom Spiel referenziert und ist ohne Engine testbar |
| `tests/` | xUnit-Tests für `core/` |
| `tools/` | Skripte, z. B. `setup-cloud.sh` |
| `docs/` | GDD, Umsetzungsplan, diese Datei |
| `.github/workflows/ci.yml` | CI: Tests, Godot-Build, Smoke-Test, Export Windows/Linux |

**Versionen:** Godot **4.7.2 .NET** (aktuelle stabile Version am 02.12.2026), .NET **8**. Die Godot-Version steht an drei Stellen und muss gemeinsam geändert werden: `game/ZweiAmSteuer.csproj` (`Godot.NET.Sdk/4.7.2`), `.github/workflows/ci.yml` (`GODOT_VERSION`) und `tools/setup-cloud.sh`.

## Lokal unter Windows (Sebastian)

1. **Godot 4.7.2 .NET** installieren (die Variante mit „.NET“ im Namen). Wenn für Max against the World eine andere Version installiert ist, kann 4.7.2 einfach daneben liegen: Godot ist eine einzelne `.exe` ohne Installer.
2. **.NET 8 SDK** installieren (`winget install Microsoft.DotNet.SDK.8`), falls `dotnet --list-sdks` noch keine 8.x zeigt.
3. **Git LFS** aktivieren: `git lfs install` (einmalig pro Rechner).
4. Repo öffnen: Godot starten → Importieren → `E:\Claude\Two-behind-the-wheel\game\project.godot`.
5. **Prüfen:** Szene läuft (F5) und zeigt Sandboden mit grauem Klotz. In der Konsole steht `Zwei am Steuer startet. Godot 4.7.2 …`.
6. Tests ohne Godot: im Repo-Ordner `dotnet test tests/ZweiAmSteuer.Core.Tests`.

Hinweis: Der Godot-Editor entfernt Einstellungen, die dem Standard entsprechen, aus `project.godot` (z. B. den 60-Hz-Physiktakt). Das ist gewollt; der Smoke-Test prüft den Takt trotzdem.

**Wichtig bei frischem Klon:** vor dem Smoke-Test einmal `dotnet build game/ZweiAmSteuer.sln` (oder im Editor „Build“). Ohne gebaute C#-Assembly läuft das Smoke-Skript nicht, und Godot beendet sich nie. CI baut deshalb vorher und hat ein Zeitlimit.

Smoke-Test wie in CI: `Godot_v4.7.2-stable_mono_win64_console.exe --headless --path game -- --smoke-test`

## Cloud-Umgebung (Claude Code)

`tools/setup-cloud.sh` installiert .NET 8 (Ubuntu-Paket), Godot 4.7.2 .NET nach `/opt` (Link `/usr/local/bin/godot`) und FFmpeg. Mit `WITH_TEMPLATES=1` zusätzlich die Export-Vorlagen (1,2 GB). In dieser Sitzung getestet: Import, C#-Build, Smoke-Test und Export für Windows und Linux laufen.

Hinweis: `builds.dotnet.microsoft.com` (offizielles .NET-Installationsskript) ist im Netzwerk der Umgebung gesperrt, deshalb kommt .NET aus den Ubuntu-Paketquellen.

**Damit es bei jeder neuen Sitzung automatisch passiert:** das Skript in den Einstellungen der Claude-Code-Umgebung als Setup-Skript eintragen (`bash tools/setup-cloud.sh`).

## CI (GitHub Actions)

- **Bei jedem Pull Request:** Core-Tests, Godot-Import, C#-Build mit Warnungen als Fehler, headless Smoke-Test.
- **Bei Push auf `main` und manuell** (Actions → CI → Run workflow): zusätzlich Export für Windows und Linux, Smoke-Test des Linux-Exports und Upload als Artefakt (5 Tage aufbewahrt, je ca. 100–180 MB). Export nicht bei jedem PR, weil Artefakt-Speicher bei privaten Repos begrenzt ist.

## Projekt-Werkzeuge (PC und Cloud)

gltfpack (Meshy-Exporte verkleinern), gdUnit4Net (Godot-Tests in C#), Phantom Camera (Kamera-Addon) und die Prüfung von LimboAI stehen in [WERKZEUGE.md](WERKZEUGE.md). Kurz: Windows `tools\install-tools.ps1` und `tools\test.ps1`, Linux/Cloud `tools/install-tools.sh` und `tools/test.sh`.

## Werkzeuge auf Sebastians Rechner

| Werkzeug | Status (laut Sebastian / geprüft) | Wofür | Wie Claude es nutzt |
| :--- | :--- | :--- | :--- |
| Godot | 4.7.2 .NET unter `E:\Game Engine\Godot_v4.7.2-stable_mono_win64\` (plus 4.7.2 ohne .NET) | Engine | Cloud: headless; lokal: Sebastian spielt an |
| Blockbench | 5.2.4, MCP-Plugin (jasonjgardner) geladen, in Claude Code als `blockbench` eingetragen | 3D-Blockout und Feinschliff | über ein Blockbench-MCP (siehe unten) |
| Aseprite + MCP | 1.3.18.6, `C:\Program Files\Aseprite\`; MCP verbunden. CLI nicht im PATH | Texturen, Effekte, UI | lokal über MCP oder `aseprite -b` CLI |
| Blender + MCP | 5.3.0, Addon `blender_mcp` installiert, MCP verbunden | optional: Prüfen/Konvertieren von `.glb`, Renders für Store | lokal über MCP |
| Gemini-Bild-MCP | in der Claude-Desktop-App aktiv | Konzeptbilder, Referenzen | nur für Entwürfe, nie als finales Asset (Steam-KI-Regeln, GDD 15.5) |
| Meshy | MCP verbunden (`@meshy-ai/meshy-mcp-server`) | KI-3D-Generierung | nur Referenz/Ideenfindung; vollständig KI-generierte Modelle wären auf Steam kennzeichnungspflichtig |

**Wichtig:** Die lokalen MCP-Server (Blockbench, Aseprite, Blender) laufen auf Sebastians Rechner. Ein Claude in der Cloud erreicht sie nicht direkt. Sie sind nutzbar, wenn Claude Code **auf dem Rechner selbst** läuft, z. B. als Remote-Control-Sitzung oder in Claude Code lokal im Ordner `E:\Claude\Two-behind-the-wheel`.

## Blockbench-MCP: Vergleich und Empfehlung

Geprüft am 02.12.2026 anhand der READMEs und `package.json` beider Repos. Sterne und Commit-Aktivität konnten nicht abgerufen werden (GitHub-Drosselung bzw. kein API-Zugriff aus dieser Umgebung).

| | **jasonjgardner/blockbench-mcp-plugin** | **sosadly/blockbench-mcp** |
| :--- | :--- | :--- |
| Version / Lizenz | 1.10.1 / GPL-3.0 | 0.4.0 / MIT |
| Aufbau | Blockbench-Plugin mit eingebautem MCP-Server (Streamable HTTP, `localhost:3000/bb-mcp`) **plus** separater headless-Server für `.bbmodel`-Dateien (stdio, ohne Blockbench) | Blockbench-Plugin als HTTP-Brücke (`127.0.0.1:8787`) plus Node-MCP-Server über stdio |
| Installation | Plugin per URL laden; `claude mcp add blockbench --transport http http://localhost:3000/bb-mcp` | Repo klonen, `npm install && npm run build`, Plugin aus Datei laden, `claude mcp add blockbench -- node …/dist/index.js` |
| Freie Meshes (Low-Poly) | ja: `add_mesh` aus Vertices/Faces, Mesh-Primitive, Extrude, Loop Cut, Subdivide (im headless-Modus dokumentiert, Format „Generic“) | `add_mesh`, `add_plane`, Zylinder, Rohre usw.; Schwerpunkt Würfel/Minecraft |
| Export für Godot | Blockbench kann glTF/glb nativ; ob das Desktop-Plugin dafür ein eigenes Tool hat, ist **nicht geprüft** (Tool-Liste nicht im README). Headless exportiert nur Minecraft-Formate | `export_model`, Standard glTF (`.gltf`, selbstenthaltend), ausdrücklich für Godot genannt. `.glb` nicht erwähnt |
| Screenshot / Render | headless: `bbmodel_render` (braucht GPU und Node ≥ 23.6) | `screenshot`, `screenshot_views`, `set_camera_angle` |
| Extras | Agent-Skills-Projekt mit Beispielen, Erweiterbar über andere Plugins | Qualitätsprüfungen (`audit_complexity`, `check_model`), `request_review` (wartet auf Klick in Blockbench), Referenzbild-Vergleich |
| Sicherheit | Bindet an localhost, lehnt fremde `Origin`/`Host` ab; keine Authentifizierung; `risky_eval` (beliebiges JS) abschaltbar | Bindet an 127.0.0.1, lehnt `Origin`-Header ab; keine Authentifizierung; `execute_script` (beliebiges JS) abschaltbar |
| Reifegrad | deutlich weiter (1.x, viele Clients dokumentiert, Demo-Reel) | jung (0.4, laut erster Abfrage ca. 12 Sterne, 10 Commits) |

**Empfehlung: jasonjgardner/blockbench-mcp-plugin als Hauptwerkzeug.**

- Reifer und breiter dokumentiert. Der **headless-Modus** ist für uns der größte Vorteil: Claude kann Blockouts als `.bbmodel` direkt im Repo bauen und prüfen, auch ohne laufendes Blockbench. Sebastian öffnet die Datei danach in Blockbench zum Feinschliff und exportiert `.glb`.
- Die GPL-Lizenz betrifft nur das Werkzeug, nicht das Spiel, weil das Plugin nicht mit dem Spiel ausgeliefert wird.
- `risky_eval` in den Blockbench-Einstellungen **ausschalten**, solange es nicht gebraucht wird, und den Host auf `127.0.0.1` lassen.

**sosadly/blockbench-mcp als Ausweichlösung**, falls der glTF-Export über das andere Plugin nicht direkt geht. Beide können parallel laufen (Ports 3000 und 8787). Auch hier `execute_script` ausschalten.

**Bestätigt am 02.12.2026 auf Sebastians Rechner (Aufgabe 0.7):** Blockbench 5.2.4 + Plugin 1.10.1, `risky_eval` aus. Ablauf über MCP: `create_project` (Format `free`) → `place_cube` / `place_mesh` (freie Vertices und Flächen) → `capture_screenshot` → `export_model` mit `codec_id: "gltf"`, `options: {encoding: "binary", embed_textures: true}`. Ergebnis: gültiges `.glb`, Objektnamen werden zu Node-Namen, Godot 4.7.2 .NET importiert ohne Fehler oder Warnungen. Blockbench muss dafür laufen; die MCP-Werkzeuge erscheinen erst in einer Claude-Code-Sitzung, die nach dem Start von Blockbench geöffnet wurde. Testexporte gehören nach `game/assets/test/` (per `.gitignore` ausgeschlossen).

Noch offen: Texturen/Materialien über MCP (`create_texture`, `create_pbr_material`) und ob der headless-Modus plus eigenes `.bbmodel`→`.glb`-Skript Blockbench für Blockouts ganz ersetzen kann.
