# Werkzeuge: gltfpack, gdUnit4Net, Phantom Camera, Gegner-KI

**Stand:** 4. Dezember 2026 · ergänzt [SETUP.md](SETUP.md)

Alles hier läuft **gleich auf Sebastians Windows-Rechner und in der Cloud**. Für jeden Schritt gibt es ein Skript-Paar mit derselben Bedienung: `.ps1` für Windows, `.sh` für Linux (Cloud und CI). Läuft der PC, wird dort gearbeitet; sonst übernimmt die Cloud mit demselben Repo-Stand.

| Werkzeug | Wofür | Wo es liegt | Windows | Linux / Cloud | CI |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **gltfpack 1.3** (meshoptimizer, MIT) | Meshy-/Blockbench-Exporte verkleinern | `tools/bin/` (nicht eingecheckt) | `tools\install-tools.ps1` | `tools/install-tools.sh`, ruft `setup-cloud.sh` automatisch auf | nicht nötig |
| **gdUnit4Net** (API 5.0.0, Adapter 3.0.0, MIT) | Godot-Tests in C# (`game/test/`) | NuGet, kommt beim Build | `tools\test.ps1` | `tools/test.sh` | Schritt „Godot-Tests“ |
| **Phantom Camera 0.12.1.1** (MIT) | Kamerafahrten, Kamera-Prioritäten, Splitscreen | `game/addons/phantom_camera/` (eingecheckt) | im Repo, nichts zu tun | im Repo | wird mitgebaut |
| **GroveGames.BehaviourTree 1.1.5**, **Chickensoft.LogicBlocks 6.2.3** (MIT) | Gegner-Verhalten, Boss-Phasen (statt LimboAI) | NuGet in `core/` | kommt beim Build | kommt beim Build | Core-Tests |

## Einmalig einrichten

**Windows (PC):** im Repo-Ordner `E:\Claude\Spiele-Basis\projekte\two-behind-the-wheel`. Godot und gltfpack kommen aus `E:\Claude\Spiele-Basis\werkzeuge\` (Godot in der Version aus `.godot-version`, gltfpack wird nur kopiert, wenn die Version passt, sonst heruntergeladen). Liegt die Spiele-Basis woanders: `SPIELE_BASIS` setzen.

```powershell
powershell -ExecutionPolicy Bypass -File tools\install-tools.ps1
powershell -ExecutionPolicy Bypass -File tools\test.ps1
```

Danach Godot öffnen. Phantom Camera und godot-ai sind schon aktiv (Projekt → Projekteinstellungen → Plugins). Beim ersten Öffnen einmal „Build“ drücken.

**Cloud:** `tools/setup-cloud.sh` (Setup-Skript der Umgebung) installiert gltfpack mit. Von Hand: `bash tools/install-tools.sh`, Tests mit `bash tools/test.sh`.

## gltfpack: Meshy-Export → Godot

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

Ablauf: Meshy-/Blockbench-Export unverändert nach `art/…` legen, mit gltfpack nach `game/assets/…` schreiben, nur die verkleinerte Fassung ins Spiel einbinden.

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

- Ausführen: `tools/test.sh` bzw. `tools\test.ps1` (beides), mit `core` oder `godot` nur eine Ebene. Godot läuft dabei ohne Fenster (`--headless`, siehe `game/.runsettings`).
- Godot wird über `GODOT_BIN` gefunden. Auf dem PC sucht `test.ps1` sonst unter `E:\Claude\Spiele-Basis\werkzeuge\godot\<.godot-version>\`.
- Die Pakete hängen nur an der Konfiguration **Debug** (`game/Directory.Build.targets`). Beim Export fallen Testcode und Pakete heraus; zusätzlich schließt `export_presets.cfg` `test/*` aus.
- Der Test-Adapter legt beim Lauf `game/gdunit4_testadapter_v5/` an. Der Ordner ist in `game/.gitignore`.
- `gdUnit4.analyzers` ist bewusst nicht dabei: braucht einen neueren C#-Compiler als das .NET-8-SDK.
- gdUnit4.api 5.0.0 ist offiziell für Godot 4.4 gebaut; mit 4.7.2 hier getestet (3 Tests grün). Adapter 3.2.0 wäre für 4.7 gebaut, braucht aber die Vorabversion 5.1.0-rc der API. Wechseln, sobald 5.1.0 stabil ist.

## Phantom Camera

Addon liegt fertig unter `game/addons/phantom_camera/` (ohne Beispiel-Szenen), Plugin und Autoload `PhantomCameraManager` sind in `project.godot` eingetragen. PNG/TTF des Addons liegen bewusst **nicht** in Git LFS (Ausnahme in `game/addons/.gitattributes`), damit sie auch per git bundle vollständig auf dem PC ankommen.

Nutzung aus C#: Das Addon ist GDScript, bringt aber C#-Hüllen mit (Namensraum `PhantomCamera`).

```csharp
using PhantomCamera;
var pcam = GetNode<Node3D>("PhantomCamera3D").AsPhantomCamera3D();
pcam.Priority = 10;
pcam.FollowTarget = fahrzeug;
```

Einige Eigenschaften (z. B. `FollowMode`) sind in der Hülle nur lesbar; die stellt man im Inspektor oder mit `node.Set("follow_mode", …)` ein. Für Splitscreen bekommt jede Ansicht eine eigene `Camera3D` mit `PhantomCameraHost`; die Zuordnung läuft über `host_layers`.

Die bestehende `KoopCameraRig` (GDD 5.5, Anhang B) bleibt vorerst die Spielkamera. Phantom Camera ist für Zwischensequenzen, Boss-Auftritte, Splitscreen im Duell-Modus und Kamerawechsel gedacht. Ob die Koop-Kamera darauf umzieht, entscheiden wir, wenn Splitscreen ansteht.

## Gegner-KI: GroveGames.BehaviourTree und Chickensoft LogicBlocks

Ersatz für LimboAI (entschieden 04.12.2026). Beide Pakete sind reines C# (MIT), kommen per NuGet in `core/` und laufen damit gleich auf PC, in der Cloud, in der CI und in der Bot-Simulation, ohne Godot. Nichts zu installieren: `dotnet build` lädt sie.

| Paket | Version | Wofür | Beispiel im Code | Tests |
| :--- | :--- | :--- | :--- | :--- |
| [GroveGames.BehaviourTree](https://github.com/grovegs/BehaviourTree) | 1.1.5 | Verhalten von Elite- und Sondergegnern (Behavior Tree) | `core/Ai/EliteBrain.cs` | `EliteBrainTests` |
| [Chickensoft.LogicBlocks](https://github.com/chickensoft-games/LogicBlocks) | 6.2.3 | Boss-Phasen, Abläufe (hierarchische Zustandsmaschine) | `core/Ai/BossPhaseLogic.cs` | `BossPhaseLogicTests` |

**Behavior Tree (`EliteBrain`):** Selector mit „wenig Leben → fliehen“, „in Reichweite → angreifen (Abklingzeit)“, „in Sicht → verfolgen“, „sonst warten“. Der Baum liefert nur die Absicht (`EnemyIntent`), die Bewegung rechnet weiter der Kampf-Code. Alle Blätter melden sofort Erfolg, damit der Baum jeden Tick von oben neu entscheidet. Für die bis zu 400 Mob-Gegner im `EnemyField` bleibt die einfache Struct-Logik; ein Baum je Gegner wäre dort zu teuer.

```csharp
var brain = EliteBrain.Create();
EnemyIntent intent = brain.Think(gegnerPos, fahrzeugPos, hpAnteil, delta);
```

**Zustandsmaschine (`BossPhaseLogic`):** Auftritt (unverwundbar) → Phase 1 → ab halbem Leben „Wut“ → Besiegt. Eingaben `Tick`/`Damaged`, Ausgaben `PhaseStarted`/`BossDefeated` für Kamera, Funk der Chefin und Musik.

```csharp
var boss = new BossPhaseLogic(new BossPhaseSettings(IntroSeconds: 3f, RageBelowHp: 0.5f));
using var binding = boss.Bind();
binding.OnOutput((in BossPhaseState.Output.PhaseStarted o) => GD.Print(o.Phase));
boss.Start<BossPhaseState.Intro>();
boss.Input(new BossPhaseState.Input.Damaged(0.4f));   // → Wut
```

Hinweise: Ausgabe-Handler brauchen `in` vor dem Parameter. Einen grafischen Editor wie LimboAI gibt es nicht, die Bäume und Zustände stehen im Code. LogicBlocks kann mit `[StateDiagram]` und dem Paket `Chickensoft.LogicBlocks.DiagramGenerator` Zustandsdiagramme erzeugen, falls wir das später wollen. Die bestehende Krabben-Boss-Logik ist noch nicht umgestellt; das passiert, wenn der nächste Boss ansteht.

## LimboAI: geprüft, nicht eingebaut

Geprüft am 04.12.2026 anhand von LimboAI 1.8.1 (Doku `getting-started/c-sharp.rst`, `deps.env`):

- **C# geht nur mit der Modul-Version.** Das ist ein eigener Godot-Build (Editor und Export-Vorlagen) mit eingebautem LimboAI. Die aktuelle Modul-Version baut auf Godot 4.7, als .NET-Variante gibt es sie mit eigenen NuGet-Paketen.
- **Die GDExtension-Version** (normales Godot, Addon in den Ordner) ist laut Autor mit C# **nicht erfolgreich getestet**. C#-Code könnte Bäume nur über `Call("…")` starten; eigene Aufgaben (Tasks) müssten in GDScript geschrieben werden. Sie ist außerdem gegen die API von Godot 4.6 gebaut.
- Für uns hieße das: entweder unser Godot gegen einen Fremd-Build tauschen (auch für CI, Export und Sebastians PC) oder die KI in GDScript schreiben. Beides passt nicht zur Entscheidung für C# mit dem offiziellen Godot.

Stattdessen: GroveGames.BehaviourTree und Chickensoft LogicBlocks, siehe oben. Neu prüfen, falls LimboAI offizielle C#-Bindungen für die GDExtension liefert.

## godot-ai (Editor-MCP)

Addon `game/addons/godot_ai/` (hi-godot/godot-ai 4.4.2, MIT), unverändert kopiert aus `Spiele-Basis\werkzeuge\godot-addons\godot-ai-4.4.2\`. Der MCP-Server `godot-ai` ist global eingetragen (`werkzeuge\mcp\mcp.md`) und verbindet sich mit jedem offenen Editor, dessen Addon dieselbe Version hat. Plugin und Autoload `_mcp_game_helper` (Screenshots und Logs aus dem laufenden Spiel) sind in `project.godot` aktiv. In exportierten Builds bleibt der Autoload untätig, weil der Debugger-Kanal fehlt. Update: neue Version erst global in der Spiele-Basis, dann den Ordner hier ersetzen.
