# Einrichtung (Phase 0)

**Stand:** 4. Dezember 2026 (Umzug in die Spiele-Basis) · gehört zu [UMSETZUNGSPLAN.md](UMSETZUNGSPLAN.md), Phase 0

## Projektaufbau

| Pfad | Inhalt |
| :--- | :--- |
| `game/` | Godot-Projekt (`project.godot`, `ZweiAmSteuer.csproj`, `ZweiAmSteuer.sln`, Szenen, C#-Skripte) |
| `core/` | Reine Spiel-Logik ohne Godot (Stat-System, Event-Bus, später Karten, Balancing). Wird vom Spiel referenziert und ist ohne Engine testbar |
| `tests/` | xUnit-Tests für `core/` |
| `tools/` | Skripte (`setup-cloud.sh`, `test.ps1`/`test.sh`, `install-tools.*`), Bot-Simulation `tools/Simulation`, SFX-Erzeuger `tools/sfx` |
| `docs/` | GDD, Umsetzungsplan, diese Datei |
| `.github/workflows/ci.yml` | CI: Tests, Godot-Build, Smoke-Test, Export Windows/Linux |

**Versionen:** Godot **4.7.2 .NET** (aktuelle stabile Version am 02.12.2026), .NET **8**. Die Godot-Version steht in `.godot-version` in der Wurzel (`4.7.2-stable-mono`, Schreibweise wie die Ordner in `Spiele-Basis\werkzeuge\godot\`). CI, `tools/setup-cloud.sh` und `tools\test.ps1` lesen sie von dort. Bei einem Wechsel zusätzlich `game/ZweiAmSteuer.csproj` (`Godot.NET.Sdk/4.7.2`) anpassen.

## Lokal unter Windows (Sebastian)

Das Projekt liegt in der Spiele-Basis unter `E:\Claude\Spiele-Basis\projekte\two-behind-the-wheel\`. Godot, gltfpack, Addons und MCP-Server liegen zentral unter `E:\Claude\Spiele-Basis\werkzeuge\` und werden von allen Spielen geteilt (Übersicht dort in `werkzeuge\programme.md` und `werkzeuge\mcp\mcp.md`). Quelldateien für Grafik, Modelle und Ton gehören nach `E:\Claude\Spiele-Basis\assets\two-behind-the-wheel\` (`quelle\`, `generiert\`, `referenzen\`); ins Repo kommt nur, was das Spiel lädt.

1. **Godot .NET** liegt unter `E:\Claude\Spiele-Basis\werkzeuge\godot\4.7.2-stable-mono\` (Version laut `.godot-version`). `tools\test.ps1` findet es dort von selbst; liegt die Spiele-Basis woanders, Umgebungsvariable `SPIELE_BASIS` setzen.
2. **.NET 8 SDK** installieren (`winget install Microsoft.DotNet.SDK.8`), falls `dotnet --list-sdks` noch keine 8.x zeigt.
3. **Git LFS** aktivieren: `git lfs install` (einmalig pro Rechner). LFS gilt nur für Musik, Sprache, Videos und schwere Quellformate; Modelle (`.glb`) und Texturen (`.png`) liegen normal im Repo, damit die Cloud sie sieht.
4. Repo öffnen: Godot starten → Importieren → `E:\Claude\Spiele-Basis\projekte\two-behind-the-wheel\game\project.godot`.
5. **Prüfen:** Szene läuft (F5) und zeigt Sandboden mit grauem Klotz. In der Konsole steht `Zwei am Steuer startet. Godot 4.7.2 …`.
6. Tests ohne Godot: im Repo-Ordner `dotnet test tests/ZweiAmSteuer.Core.Tests`.

Hinweis: Der Godot-Editor entfernt Einstellungen, die dem Standard entsprechen, aus `project.godot` (z. B. den 60-Hz-Physiktakt). Das ist gewollt; der Smoke-Test prüft den Takt trotzdem.

**Wichtig bei frischem Klon:** vor dem Smoke-Test einmal `dotnet build game/ZweiAmSteuer.sln` (oder im Editor „Build“). Ohne gebaute C#-Assembly läuft das Smoke-Skript nicht, und Godot beendet sich nie. CI baut deshalb vorher und hat ein Zeitlimit.

Smoke-Test wie in CI: `Godot_v4.7.2-stable_mono_win64_console.exe --headless --path game -- --smoke-test`. Alle Spieltests wie in CI: `powershell -ExecutionPolicy Bypass -File tools\spieltests.ps1` (Cloud: `bash tools/spieltests.sh`).

## Cloud-Umgebung (Claude Code)

`tools/setup-cloud.sh` installiert .NET 8 (Ubuntu-Paket), Godot .NET in der Version aus `.godot-version` nach `/opt` (Link `/usr/local/bin/godot`) und FFmpeg. Mit `WITH_TEMPLATES=1` zusätzlich die Export-Vorlagen (1,2 GB). In dieser Sitzung getestet: Import, C#-Build, Smoke-Test und Export für Windows und Linux laufen.

Hinweis: `builds.dotnet.microsoft.com` (offizielles .NET-Installationsskript) ist im Netzwerk der Umgebung gesperrt, deshalb kommt .NET aus den Ubuntu-Paketquellen.

**Damit es bei jeder neuen Sitzung automatisch passiert:** das Skript in den Einstellungen der Claude-Code-Umgebung als Setup-Skript eintragen (`bash tools/setup-cloud.sh`).

## CI (GitHub Actions)

- **Bei jedem Pull Request:** Core-Tests, Godot-Import, C#-Build mit Warnungen als Fehler, headless Smoke-Test.
- **Bei Push auf `main` und manuell** (Actions → CI → Run workflow): zusätzlich Export für Windows und Linux, Smoke-Test des Linux-Exports und Upload als Artefakt (5 Tage aufbewahrt, je ca. 100–180 MB). Export nicht bei jedem PR, weil Artefakt-Speicher bei privaten Repos begrenzt ist.

## Projekt-Werkzeuge (PC und Cloud)

gltfpack (Blockbench-Exporte verkleinern), gdUnit4Net (Godot-Tests in C#), die entfernten Addons und die Prüfung von LimboAI stehen in [WERKZEUGE.md](WERKZEUGE.md). Herkunft und Rechte jedes Assets stehen in [ASSETS.md](ASSETS.md). Kurz: Windows `tools\install-tools.ps1` und `tools\test.ps1`, Linux/Cloud `tools/install-tools.sh` und `tools/test.sh`.

## Werkzeuge auf Sebastians Rechner

Programme und MCP-Server sind global eingerichtet und für alle Spiele gleich. Was installiert ist, welche Version und wie es eingebunden ist, steht in der Spiele-Basis: `werkzeuge\programme.md` (Programme), `werkzeuge\mcp\mcp.md` (MCP-Server: blender, aseprite, meshy, gemini-bild, blockbench, godot-ai) und `werkzeuge\godot\versionen.md`. Dieses Repo trägt keine eigenen MCP-Einträge mehr.

Projektbezogen gilt:

| Werkzeug | Für Two behind the wheel |
| :--- | :--- |
| godot-ai | Addon `game/addons/godot_ai/` in Version 4.4.2, gleich der Kopie in `werkzeuge\godot-addons\godot-ai-4.4.2\`. Plugin und Autoload `_mcp_game_helper` sind aktiv. Nach einem Update der globalen Fassung das Addon hier ersetzen, die Versionen müssen gleich sein. Der MCP verbindet sich nur bei offenem Editor |
| Blockbench | Ablauf bis zum `.glb` und Einstellungen (`risky_eval` aus) in `werkzeuge\mcp\mcp.md`. Testexporte nach `game/assets/test/` (per `.gitignore` ausgeschlossen), Quelldateien (`.bbmodel`) nach `assets\two-behind-the-wheel\quelle\` |
| Gemini-Bild | nur für Entwürfe und Referenzen (`assets\two-behind-the-wheel\referenzen\`), nie als finales Asset (Steam-KI-Regeln, GDD 15.5) |
| Meshy | nur Referenz und Ideenfindung, nie als Spiel-Asset; vollständig KI-generierte Modelle wären auf Steam kennzeichnungspflichtig. Rechte: kostenlose Stufe CC BY 4.0 (Namensnennung), bezahlte Stufen mit weitergehenden Rechten, veröffentlichte Community-Modelle CC0 ([Nutzungsbedingungen](https://www.meshy.ai/terms-of-use)) |

**Wichtig:** Die lokalen MCP-Server laufen auf Sebastians Rechner. Ein Claude in der Cloud erreicht sie nicht direkt. Sie sind nutzbar, wenn Claude Code **auf dem Rechner selbst** läuft, z. B. als Remote-Control-Sitzung oder lokal im Ordner `E:\Claude\Spiele-Basis\projekte\two-behind-the-wheel`.
