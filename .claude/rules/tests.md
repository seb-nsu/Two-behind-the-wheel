---
paths:
  - "tests/**"
  - "game/test/**"
  - "**/*Tests.cs"
  - "**/*Test.cs"
---

# Tests

Zwei Wege, je nach Code:

- **Reine Logik ohne Godot-Typen** liegt in `core/` und wird mit xUnit unter `tests/ZweiAmSteuer.Core.Tests/`
  getestet (`dotnet test tests/ZweiAmSteuer.Core.Tests`). Schnell, ohne Engine. Neue Logik möglichst hierhin.
- **Code mit Godot-Typen** (Knoten, Szenen, Addons) wird mit gdUnit4Net unter `game/test/` getestet. Die Pakete
  kommen nur im Debug-Build dazu (`game/Directory.Build.targets`), der Aufruf braucht `GODOT_BIN` und läuft headless
  (`game/.runsettings`). Am einfachsten über `tools/test.sh` bzw. `tools\test.ps1`.

Regeln:

- **Namen sagen Fall und Erwartung:** Klasse `<System>Tests` (xUnit) bzw. `<System>Test` (gdUnit4Net), Methode
  `<Fall>_<Erwartung>` in PascalCase, zum Beispiel `InReichweiteGreiftAn_DannAbklingzeit`.
- **Aufbau:** Vorbereiten, Ausführen, Prüfen, als Kommentare sichtbar, wenn der Test länger ist.
- **Genaue Prüfungen:** auf den erwarteten Wert prüfen, nicht nur auf „kleiner als“ oder „nicht null“.
- **Keine Waisen:** In gdUnit4Net erzeugte Knoten mit `AutoFree(...)` anlegen oder selbst freigeben.
- **Unabhängig:** keine Abhängigkeit von Dateisystem, Netz oder gemeinsamem veränderlichem Zustand.
  Testdaten im Test, Zufall mit festem Seed.
- **Jeder Fehlerfix bekommt einen Regressionstest, und den sieht man scheitern:** erst gegen den ungefixten Code
  laufen lassen und rot sehen, dann fixen und grün sehen.
- `godot --import` und `--quit-after` enden auch bei Parse-Fehlern mit 0 und sind keine Prüfung. Die echte
  Prüfung sind die Tests und die Smoke-Tests in der CI (`--smoke-test`, `--hof-test`, Netz-Smoke).

Quelle: `.claude/rules/tests.md` aus `projekte/_vorlage-dotnet` der Spiele-Basis (dort aus claude-code-game-studios,
MIT), auf xUnit plus gdUnit4Net in diesem Projekt zugeschnitten, 04.12.2026.
