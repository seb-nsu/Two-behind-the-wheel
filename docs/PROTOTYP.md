# Prototyp (Phase 1)

**Stand:** 3. Dezember 2026 (Woche 1 gemergt, Woche 2 im PR) · gehört zu [UMSETZUNGSPLAN.md](UMSETZUNGSPLAN.md), Phase 1

## Woche 1: Fahrzeug, Kamera, Physik (Aufgaben 1.1–1.5)

| # | Aufgabe | Stand | Wo im Code |
| :--- | :--- | :--- | :--- |
| 1.1 | Fahrzeug-Controller: Arcade-Drift, Drift-Turbo (1,5 s → 2 s), Bremsen, Rammen | fertig, Werte warten auf 1.6 | `core/Vehicle/ArcadeDriveModel.cs`, `game/src/Vehicle/VehicleController.cs` |
| 1.2 | `KoopCameraRig` nach Anhang B, F1 −52°/−70° | fertig | `game/src/CameraRig/KoopCameraRig.cs` |
| 1.3 | 3-Stufen-Kollision, Anker-Poller, Katapult-Rampen | fertig | `core/World/CollisionTier.cs`, `game/src/World/` |
| 1.4 | Dachsprung-Dodge: Anfrage, Bestätigung, 0,8 s Sprung, Druckwelle, 12 s Abklingzeit | fertig | `core/Vehicle/RoofJumpController.cs` |
| 1.5 | Input-Schicht: zwei Gamepads oder Gamepad + M/T, `PlayerInputPacket` | fertig | `core/Input/`, `game/src/Controls/` |
| 1.6 | Fahrgefühl anspielen und Werte nachjustieren | **Sebastian** | `game/data/vehicles/eiswagen_tuning.tres` |

Bewusste Platzhalter laut GDD 16.1: kein Multiplayer, keine Menüs, Greybox.

## Woche 2: Gegner, Waffen, Greifhaken (Aufgaben 1.7–1.11)

| # | Aufgabe | Stand | Wo im Code |
| :--- | :--- | :--- | :--- |
| 1.7 | Gegner-Array (Structs), Spatial Hash 4 × 4 m, `MultiMeshInstance3D`, 300 Kapseln | fertig | `core/Combat/EnemyField.cs`, `SpatialHashGrid.cs`, `game/src/Combat/CombatRenderer.cs` |
| 1.8 | Softeis-Werfer (zielbar), Waffelrad, Streuselkanone, Projektil-Pool 600 | fertig | `core/Combat/CombatWorld.cs`, `ProjectilePool.cs` |
| 1.8+ | Schussfeld Eiswagen: rundum, Ausgabe-Klappe rechts +30 % (Entscheidung 03.12.) | fertig | `core/Combat/FiringArc.cs` |
| 1.9 | Greifhaken: Ziehen, Schleudern, Stoßstangen-Bombe, Anker-Schwung, XP-Staubsauger, Tank anzapfen | fertig | `core/Combat/HookController.cs`, `game/src/Combat/HookSystem.cs` |
| 1.10 | XP- und Treibstoff-Drops, Reserve-Stottern, Gummiband-Schutz | fertig | `core/Combat/DropField.cs`, `RunResources.cs` |
| 1.11 | Performance-Messung | fertig: 60 FPS bei 300 Gegnern auf Sebastians Rechner | `--benchmark`, siehe unten |
| 1.12 | Kampfgefühl anspielen | **Sebastian** | – |

Die Ramm-Puppen aus Woche 1 sind ersetzt: Blaue Kapseln sind der Gartenzwerg-Mob, lila Kapseln Elite-Gegner (mehr HP, droppen
Gold-XP und einen Kanister). Rote Zylinder sind explosive Fässer. Level-ups werden nur angezeigt, die Kartenwahl kommt in Woche 3.

**Greifhaken (Schütze, LT bzw. rechte Maustaste):** Der gelbe Ring zeigt das Ziel, das der Haken gerade erfasst (Soft-Lock 5 m um den Zielpunkt, Reichweite 18 m).
- Fass oder Gegner: kurz drücken = heranziehen und in Zielrichtung schleudern. Gedrückt halten (0,6 s) = Fass klebt als Stoßstangen-Bombe vorne und explodiert beim nächsten Ramm-Treffer.
- Gelber Poller oder grauer Fels: gedrückt halten = Anker-Schwung (bis 1,6 s), dabei lenkt der Fahrer ein.
- Ohne Ziel kurz antippen = XP-Staubsauger im 12-m-Kegel.
- Unter 15 % Tank gibt ein gepackter Elite-Gegner +15 % Treibstoff.

**Neue Taste:** `F6` schaltet den Stresstest an (dauerhaft 300 Gegner).

**Was beim Anspielen (1.12) wichtig ist:** Fühlt sich ein Treffer mit dem Softeis an? Ist der Soft-Lock des Greifhakens zu großzügig oder zu knapp?
Macht das Schleudern von Fässern Spaß? Ist der Anker-Schwung verständlich? Reicht der Tank (ca. 150 s Vollgas), und ist das Reserve-Stottern fair?

### Performance (1.11)

`godot --headless --path game -- --benchmark` hält 300 Gegner, fährt Kreise und schießt 20 s lang.

| Messung (03.12.2026) | Gegner | Kampf-Tick Ø | p99 | max |
| :--- | :--- | :--- | :--- | :--- |
| Cloud-Container, 4 Kerne Xeon 2,3 GHz, headless | 298–300 | 0,39 ms | 0,68 ms | 2,0 ms |
| Sebastians Rechner, mit Grafik | 300 | – | – | – |

Auf Sebastians Rechner (03.12.2026): **60 FPS Ø** bei 300 Gegnern. Ziel erreicht; 60 ist vermutlich durch VSync gedeckelt, also Luft nach oben.
Steam Deck ist noch nicht gemessen.

Ein Tick hat bei 60 Hz ein Budget von 16,7 ms. Die Kampf-Simulation braucht davon also gut 2 %. Die Bildrate lässt sich in der Cloud nicht
messen (nur Software-Rendering). **Bitte einmal auf deinem Rechner messen:** `Godot_v4.7.2-stable_mono_win64_console.exe --path game -- --benchmark`
(mit Grafik, ohne `--headless`). Die letzte Zeile `BENCHMARK: …` zeigt FPS Ø; Ziel sind 60.

## Starten

Godot 4.7.2 .NET öffnen → `game/project.godot` → einmal **Build** → **F5**. Die Arena wird beim Start aus Code
gebaut (`ArenaBuilder`, fester Seed), deshalb ist sie im Editor leer.

## Geräte

| Angeschlossen | Spieler 1 | Spieler 2 |
| :--- | :--- | :--- |
| zwei Gamepads | Gamepad 1 | Gamepad 2 |
| ein Gamepad | Gamepad | Maus + Tastatur |
| kein Gamepad | Solo-Doppelsteuerung auf Maus + Tastatur | – |

Spieler 1 fährt zuerst. `F4` tauscht, welches Gerät Spieler 1 ist. `F2` schaltet die Solo-Doppelsteuerung (GDD 12) an und aus.

## Steuerung

| | Gamepad | Maus + Tastatur |
| :--- | :--- | :--- |
| Lenken | linker Stick | A / D |
| Gas / Bremse (Fahrer) | RT / LT | W / S |
| Drift (Fahrer) | A oder LB halten und lenken | Leertaste oder Shift |
| Zielen (Schütze) | rechter Stick | Maus |
| Feuern (Softeis) / Greifhaken (Schütze) | RT / LT | linke / rechte Maustaste |
| Tausch anfragen / bestätigen | B | Tab |
| Hupe | X | H |

Solo mit Gamepad: Auto-Gas, LT bremst, LB driftet, rechter Stick zielt, RB Greifhaken.

Waffelrad und Streuselkanone feuern automatisch.

Sonstige Tasten: `F6` Stresstest mit 300 Gegnern, `F1` Kamera schräg/steil, `F3` Fahrwerte aus der `.tres` neu laden (im Editor ändern, speichern,
im laufenden Spiel F3 drücken), Rücktaste oder Start: Neustart.

## Was beim Anspielen (1.6) wichtig ist

Am besten zu zweit, 30–60 Minuten. Rückmeldung als Liste („zu träge“, „zu rutschig“ …), gern mit Zahlen aus der `.tres`.

1. **Geradeaus und Kurven:** Fühlt sich der Eiswagen „ausgewogen, etwas träge“ an? Werte: `MaxSpeed`, `Acceleration`, `TurnRate`, `Grip`.
2. **Drift:** Bricht das Heck kontrolliert aus, lässt sich der Drift mit Gegenlenken halten? Werte: `DriftGrip`, `MaxDriftAngle`, `DriftTurnMultiplier`, `DriftDrag`.
3. **Drift-Turbo:** Ist 1,5 s Driften gut erreichbar, fühlt sich der 2-s-Schub wie eine Belohnung an? Werte: `DriftChargeTime`, `TurboSpeedMultiplier`.
4. **Rammen:** Fliegen die Puppen befriedigend weg, im Drift breiter? Werte: `RamWidth`, `RamWidthDrifting`, `RamKnockback`.
5. **Kollision:** Zäune, Schirme, Mülleimer zersplittern; blaue Buden und Hecken bremsen, außer im Drift/Turbo; gelbe Poller und graue Felsen lassen dich abgleiten.
6. **Katapult:** In die orangen Rampen am Rand fahren. Schleudert es angenehm zurück, oder ist es zu wild?
7. **Kamera:** Abstand, Look-Ahead, F1 schräg/steil. Was ist angenehmer? Werte im Inspektor am `CameraRig`.
8. **Dachsprung:** Einer drückt Tausch, der andere bestätigt innerhalb von 1,5 s. Ist das Timing gut, ist der Rollentausch verständlich?
9. **Zwei Gamepads:** Stört ein Gerät das andere? Zielt der Schütze mit dem rechten Stick sauber?

## Rückmeldungen

**03.12.2026, erstes Anspielen (Sebastian):** Der Eiswagen war zu flott und direkt, und der Turbo war kaum zu sehen. Puppen und Kamera passen.
Geändert: `MaxSpeed` 18 → 16, `Acceleration` 14 → 9, `TurnRate` 2,6 → 2,0, `FullTurnSpeed` 6 → 8, `Grip` 30 → 18,
`TurboSpeedMultiplier` 1,45 → 1,7, `TurboAccelerationMultiplier` 2,5 → 4. Sichtbar ist der Turbo jetzt so:
Funken an den Hinterrädern beim Driften (orange, blau sobald geladen), eine flackernde Flamme hinten und ein
FOV-Kick der Kamera (+10°, `TurboFovKick`).

## Automatischer Test

`godot --headless --path game -- --smoke-test` fährt ein Skript ab: Gas durch einen Zaun, Drift mit Turbo,
Dachsprung mit Bestätigung durch Spieler 2 (Rollentausch), Katapult-Zone, Rückfahrt durch eine Puppengruppe.
Mit Grafik und `--capture=<Ordner>` speichert er Bildschirmfotos. Die Logik ohne Engine testet `dotnet test tests/ZweiAmSteuer.Core.Tests`.
