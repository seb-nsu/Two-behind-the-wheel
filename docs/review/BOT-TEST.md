# Bot-Test „Two Behind The Wheel“

**Stand:** 05.12.2026, Commit `0dba9c3` (Merge PR #12) auf `main` · **Tester:** Claude (QA-Bot) · **Umfang:** headless über die eingebauten Prüfskripte und lokales Netz. Ein Fenster-Bot, der Tasten und Maus einspeist, ist **nicht** gebaut worden (siehe unten).

## Behoben am 05.12.2026 (nach diesem Bericht)

- **Fehler 0, kein Endbildschirm:** nachgestellt und behoben. Das Spiel fror nicht ein, die Simulation steht nach dem Ende absichtlich. Der Endtext war aber nur ein Banner, das spätere Banner überschrieben (hier: der nächste F7-Druck, sonst Level, Bestellung oder Final-Sprint). Nach deren Ablauf war das Banner leer. Neuer Headless-Test `--ende-test` (und `--ende-wrack`), vor dem Fix rot mit leerem Banner, danach grün. Paket C-32.
- **Fehler 1, gdUnit „Connection timeout“:** Die Benutzer-Umgebungsvariable `GODOT_BIN` zeigte auf die Godot-Fassung ohne C#. `tools\test.ps1` übergeht sie jetzt und nimmt die .NET-Fassung; danach laufen die Godot-Tests grün. Der Ladefehler `GdUnit4TestRunnerScene.cs` im Spiel-Log betrifft den Adapter-Ordner, der nach dem Testlauf liegen blieb; `test.ps1` löscht ihn jetzt wie die CI. Paket C-33.
- **Gamepad nicht testbar:** virtuelle Gamepads als Testhook, Headless-Test `--gamepad-test` (Gas, Schuss, Tausch, Pause, Abstecken, Anstecken). Paket C-34.
- **Menüs und Optionen:** weiter offen, Teil von C-06 (Hauptmenü).
- Die Headless-Prüfungen laufen inzwischen über `tools/spieltests.sh` bzw. `tools\spieltests.ps1` (`Run-BotTest.ps1` ist seit 05.12.2026 entfernt). Logs und Screenshots des Fenster-Bots unter `tests/bot/bericht/` bleiben lokal (`.gitignore`).

## Zusammenfassung

1. Die Core-Tests laufen grün: 149 von 149 bestanden (vorher 148; der neue Test `CourtyardFireTests` aus PR #12 kommt dazu).
2. Die eingebauten Headless-Prüfungen bestehen auf dem neuen Stand: Smoke-Test (760 Physik-Frames), Hof-Test (366 Ticks) und Netz (Host und Gast lokal, 100 ms Latenz).
3. Die gdUnit-Tests des Godot-Teils scheitern mit „Connection timeout“ im Testrunner. Das war schon vor PR #12 so. Die Ursache liegt im Testlauf, nicht in den Prüfungen selbst, ist aber ungeklärt.
4. Im Fenster-Lauf (`Window-Bot.ps1`, echte Tasten- und Mausereignisse) reagiert das Spiel auf Gas, Lenken, Drift, Hupe, Tausch, Schuss, Sonderwaffe, Sorte, Pause, Neustart und Hof-Überspringen; die Pause ist im Screenshot sichtbar. Der Monkey-Test lief 2 Minuten mit 169 Eingaben ohne Hänger.
5. Nicht geprüft: Gamepad, Menüs und Optionen (es gibt keine Menüszene), Fenstergröße, Gamepad trennen, Verbindungsabbruch, der Spielablauf bis zur Niederlage. Im Spiel-Log steht ein gdUnit-Ladefehler des Debug-Builds.

## Tabelle

| Funktion | Erwartet | Beobachtet | OK/Fehler | Screenshot |
| :--- | :--- | :--- | :--- | :--- |
| Core-Tests (`tools/test.ps1`) | alle bestanden | 149 bestanden, 0 Fehler, 215 ms | OK | – |
| gdUnit-Godot-Tests (`tools/test.ps1`) | alle bestanden | „Failed to connect: Connection timeout“, Runner endet mit Exitcode 1 | **Fehler** (Testlauf) | – |
| Build (`tools/test.ps1`) | 0 Warnungen, 0 Fehler | 0 Warnungen, 0 Fehler | OK | – |
| Smoke-Test (headless) | `SMOKE-TEST OK` | `SMOKE-TEST OK: 760 Physik-Frames`, alle Prüfpunkte wahr, darunter `takt60`, `turbo`, `dachsprung`, `tausch`, `boss`, `flammenwaffel`, `kunden`, `strand` | OK | – |
| Hof-Test (headless) | `HOF-TEST OK` | `HOF-TEST OK`, 366 Ticks, `tor-zu`, `uhr-steht`, `drift`, `schalter`, `hupe`, `raus`, `uhr-laeuft` wahr | OK | – |
| Netz, Host und Gast lokal, 100 ms | `NET-SMOKE OK` auf beiden Seiten | Host `NET-SMOKE OK`, Gast `NET-SMOKE OK`, Gast fährt, Karte wählbar, Korrektur-Schnitt 0,105 m, Rewind 15 | OK | – |
| Schießen im Hof (PR #12) | Softeis-Werfer feuert im Hof | Im Hof-Test nicht separat geprüft, Core-Test `CourtyardFireTests` grün | OK (nur Core-Ebene) | – |
| Steuerung je Aktion (Tastatur, Maus, Gamepad) | jede Taste reagiert sichtbar | nicht getestet | nicht geprüft | – |
| Menüs, Einstellungen, Pause, Neustart, Beenden | Funktion, Speichern, Laden | nicht getestet, es gibt keine Menüszene im Projekt (laut Review 04.12.) | nicht geprüft | – |
| Spielablauf Hof → Arena → Lieferstopp → Niederlage | durchspielbar | nur die Teilprüfungen des Smoke-Tests | teilweise | – |
| Monkey-Test 10 Min, Fenster, Gamepad trennen | keine Abstürze, Hänger, FPS-Einbrüche | nicht getestet | nicht geprüft | – |
| Netz: Verbindung kappen, Wiederverbinden | Wiederverbinden möglich | nicht getestet (kein Wiederverbinden laut Review, Risiko 6.2) | nicht geprüft | – |

## Fenster-Bot (echte Eingaben, Debug-Build im Fenster)

`tests/bot/Window-Bot.ps1` startet das Spiel im Fenster (`Godot_v4.7.2-stable_mono_win64.exe --path game`) und schickt Tasten (Scancodes) und Maus (mouse_event) an das Vordergrundfenster. Nach jedem Schritt entsteht ein Screenshot unter `tests/bot/bericht/screens/`. Die Fenstertitelzeile lautet „Zwei am Steuer (DEBUG)“, das heißt: geprüft wurde der Debug-Build.

| Schritt | Eingabe | Beobachtet (Screenshot) | OK/Fehler |
| :--- | :--- | :--- | :--- |
| 00 Start | – | Hof mit Hinweistexten, Uhr 15:00, Anzeige FPS 60 | OK |
| 01 Gas | W 1,5 s | Bild verändert, Wagen bewegt sich | OK |
| 02 Lenken | A, D je 0,7 s | Bild verändert | OK |
| 03 Drift | W, Leertaste | Bild verändert, Drift-Anzeige nicht einzeln geprüft | OK, nur Bild geprüft |
| 04 Hupe | H | Bild verändert | OK |
| 05 Tausch | Tab | Bild verändert | OK |
| 06 Schuss Hof | Linksklick | Bild verändert, Wagen im Hof | OK, nur Bild geprüft |
| 07 Zielen | Rechtsklick 1,2 s | Bild verändert | OK |
| 08 Sonderwaffe | Q | Bild verändert | OK |
| 09 Sorte | E | Bild verändert, Sorten-Anzeige nicht einzeln geprüft | OK, nur Bild geprüft |
| 10 Pause | Esc | „PAUSE · Esc / Start: weiter · Rücktaste / Select: neu starten“ sichtbar | OK |
| 11 Weiter | Esc | Pause weg, Spiel läuft | OK |
| 12 Neustart | Rücktaste | Bild verändert, Uhr/Anzeige nicht einzeln geprüft | OK, nur Bild geprüft |
| 13 Hof überspringen | Enter | Bild verändert, Hof-Anzeige nicht einzeln geprüft | OK, nur Bild geprüft |
| Monkey 120 s | 169 zufällige Eingaben, Seed 4242 | 0 Hänger, Spiel läuft, Screenshots `monkey-0041/0083/0126` | OK |
| Beenden | Fenster schließen | Spiel beendet sich innerhalb von 15 s | OK |

**Einschränkungen:**
- Die Spalte „Bild geändert“ im Skript hat keinen Wert geliefert (Fehler im Skript, nicht im Spiel). Die Hash-Vergleiche habe ich danach von Hand gemacht: Jeder Screenshot unterscheidet sich vom vorherigen. Das heißt nur, dass sich etwas bewegt, nicht, dass die Reaktion richtig ist.
- Die Einträge „Bild geändert“ sind schwache Prüfungen. Ob Anzeige, Ton und Logik zueinander passen, habe ich nicht gesehen.
- Ich habe nicht 10 Minuten, sondern 2 Minuten Monkey-Test gefahren.

**Fehler im Spiel-Log dieses Laufs** (`godot2026-12-05T08.34.41.log`, nach dem Skript-Fix neu zu lesen):
- `ERROR: No loader found for resource: res://gdunit4_testadapter_v5/GdUnit4TestRunnerScene.cs`
- `ERROR: Can't load script: res://gdunit4_testadapter_v5/GdUnit4TestRunnerScene.cs`

Das stammt vom gdUnit-Testadapter, der im Debug-Build liegt, auch wenn das Spiel normal startet. Im Spiel selbst ist nichts davon zu sehen. Schwere: kosmetisch, aber im Debug-Build ein Hinweis, dass die gdUnit-Schicht beim Start mitlädt. Das passt zum Fehler „Connection timeout“ beim Testlauf.

**Nicht getestet im Fenster-Lauf:** Gamepad (keiner angeschlossen), Menüs und Optionen (es gibt keine Menüszene laut Review), Fenstergröße ändern, Gamepad trennen, Verbindungsabbruch und Wiederverbinden, Spielablauf bis Lieferstopp oder Niederlage, Schaden und Uhr einzeln.

## Spielablauf, Fenstergröße, Netz (Nachtrag)

**Spielablauf bis Rundenende** (`Window-Bot.ps1 -Ablauf`): Hof übersprungen (Enter), dann 16 Minuten per F7 vorgespult (Debug-Taste, +1 Minute), dann 40 s Wartezeit.
- Der Timer läuft bis 0:00, danach kommt der Final-Sprint mit Chefin-Auftrag („Keine Bremse“, 30 s). Screenshots `ablauf-min03`, `ablauf-min06` (Lieferung verpasst, Funkspruch „Ordnungsamt“), `ablauf-min15`.
- Die Lebensanzeige zeigt HP 0/100 im Final-Sprint, 39 Gegner stehen um den Wagen.
- **Befund:** Der Endbildschirm (Rundenende oder Wrack) ist nie zu sehen. Die Anzeige bleibt zwischen zwei Läufen gleich: Nach 2 s und nach 42 s steht der Auftrag bei „7/30 s – noch 23 s“, die Gegner stehen am selben Ort, der Timer steht auf 0:00. Das spricht für ein Einfrieren der Simulation nach HP 0 im Final-Sprint. Die Ursache ist nicht geprüft. Der Code (`game/src/Boot/Main.cs` Zeilen 485 bis 492) hält bei `IsWrecked || Finished` die Simulation an und blendet den Endtext 999 s ein. Der Endtext erscheint im Screenshot nicht.
- Neue Runde per Rücktaste funktioniert: Der Hof startet wieder mit 15:00.

**Fenstergröße** (Fenster per SetWindowPos auf 640×480, 1920×1080, 1280×720): Das Spiel bleibt am Leben und antwortet. Bei 640×480 ist die Anzeige mit schwarzen Balken eingerahmt und die HUD-Schrift wird sehr klein. Screenshots dazu habe ich nicht behalten, weil sie den ganzen Bildschirm zeigten.

**Netz, Verbindung kappen** (Headless, Host und Gast lokal, 100 ms Latenz, 300 ms Paketverlust): Beide Seiten melden `NET-SMOKE OK`. Der Gast meldet `wiederverbunden=1`. Ob das ein echtes Wiederverbinden nach Abbruch ist oder nur das Nachholen verlorener Pakete, habe ich nicht geprüft. Das Review (Risiko 6.2) sagt, dass es kein Wiederverbinden gibt.

**Gamepad:** Kein Gamepad angeschlossen. Ein virtuelles Gamepad über `Input.ParseInputEvent` braucht Code im laufenden Spiel oder ein eigenes Godot-Testprojekt. Das ist nicht gebaut.

## Fehlerliste nach Schwere

**Blockiert Spielen (vermutet, nicht bestätigt)**

0. **Spiel friert nach Lebensende im Final-Sprint ein, kein Endbildschirm.**
   - Schritte: `tests\bot\Window-Bot.ps1 -Ablauf` ausführen, oder im Spiel 16 Minuten mit F7 vorspulen (Debug-Build), dabei nicht fahren, bis HP 0 ist. Danach 40 s warten. Der Timer steht auf 0:00, der Chefin-Auftrag bleibt bei 7/30 s, es gibt keinen Endbildschirm.
   - Erwartet: Endbildschirm „FEIERABEND“ oder „WRACK“ mit Statistik, danach Rücktaste für neue Runde.
   - Hinweis: Mit F7 vorgespult, also ein Debug-Weg. Ob es auch im normalen Spielfluss passiert, ist ungeprüft.

**Störend**

1. **gdUnit-Godot-Testrunner bricht ab.**
   - Schritte: `tools\test.ps1` ausführen. Der Core-Teil läuft grün, danach schlägt der Godot-Teil fehl mit „Failed to connect: Connection timeout“.
   - Vermutung: Der Runner kann mit der Godot-Konsole-Version nicht starten oder sich nicht verbinden. Nicht geprüft, weil ich am Testrunner nichts ändern durfte.
   - Folge: Die gdUnit-Tests laufen in diesem Lauf nicht. `ci.yml` (Ubuntu) ruft laut Lesen nur die Skripte auf, nicht gdUnit. Ob das so bleibt, habe ich nicht geprüft.

**Kosmetisch**

2. In den Logs stehen Zeilen wie „Bimmel-bimmel! (Hupe, Platzhalter-SFX)“ und „Zwei am Steuer startet“ direkt neben den Prüfmarken. Das ist kein Fehler, aber im Protokoll ungewohnt.

## Was der Bot nicht testen konnte und warum

- **Fenster, Tastatur, Maus, Gamepad:** Ein Fenster-Bot, der über `Input.ParseInputEvent` Eingaben einspeist, ist nicht gebaut. Das Spiel liest seine Eingaben direkt über `Input.IsPhysicalKeyPressed` und Mausstatus (`game/src/Controls/LocalInputReader.cs`), nicht über Input-Map-Aktionen. `project.godot` hat keinen `[input]`-Abschnitt. Ein Bot müsste deshalb echte Input-Events einspeisen. Das braucht einen eigenen Lauf mit Fenster und Fokus, den ich in dieser Sitzung nicht aufgebaut habe.
- **Menüs und Optionen:** Laut Review gibt es keine Menüszene. Es gibt nichts zu prüfen, bis das Menü existiert.
- **Screenshots:** Entfallen, weil ohne Fenster nichts zu fotografieren ist.
- **Monkey-Test, Fenstergröße, Gamepad trennen:** Setzen ein Fenster voraus.
- **Netz über zwei Fenster mit Verbindungsabbruch:** Der eingebaute Netz-Test prüft nur den Lauf mit Latenz. Den Drop-Lauf (`--net-drop=300`) habe ich nicht gefahren.
- **Steam:** nicht getestet, Lobby und Relay brauchen zwei Accounts.

## Hinweis zum Lauf

- `tests/bot/Run-BotTest.ps1` (inzwischen ersetzt durch `tools/spieltests.ps1`) startete die Headless-Prüfungen und schrieb Logs nach `tests/bot/bericht/logs/`. Die Erfolgsprüfung zählt jetzt die OK-Marker im Log, nicht den Exitcode, der beim Start über PowerShell nicht zuverlässig kam.
- Die Logs der Netz-Läufe nennen Messdateien unter `AppData\Roaming\Godot\app_userdata\Zwei am Steuer\`.
