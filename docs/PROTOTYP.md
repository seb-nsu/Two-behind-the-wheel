# Prototyp (Phase 1)

**Stand:** 3. Dezember 2026 · gehört zu [UMSETZUNGSPLAN.md](UMSETZUNGSPLAN.md), Phase 1

## Woche 1: Fahrzeug, Kamera, Physik (Aufgaben 1.1–1.5)

| # | Aufgabe | Stand | Wo im Code |
| :--- | :--- | :--- | :--- |
| 1.1 | Fahrzeug-Controller: Arcade-Drift, Drift-Turbo (1,5 s → 2 s), Bremsen, Rammen | fertig, Werte warten auf 1.6 | `core/Vehicle/ArcadeDriveModel.cs`, `game/src/Vehicle/VehicleController.cs` |
| 1.2 | `KoopCameraRig` nach Anhang B, F1 −52°/−70° | fertig | `game/src/CameraRig/KoopCameraRig.cs` |
| 1.3 | 3-Stufen-Kollision, Anker-Poller, Katapult-Rampen | fertig | `core/World/CollisionTier.cs`, `game/src/World/` |
| 1.4 | Dachsprung-Dodge: Anfrage, Bestätigung, 0,8 s Sprung, Druckwelle, 12 s Abklingzeit | fertig | `core/Vehicle/RoofJumpController.cs` |
| 1.5 | Input-Schicht: zwei Gamepads oder Gamepad + M/T, `PlayerInputPacket` | fertig | `core/Input/`, `game/src/Controls/` |
| 1.6 | Fahrgefühl anspielen und Werte nachjustieren | **Sebastian** | `game/data/vehicles/eiswagen_tuning.tres` |

Bewusste Platzhalter laut GDD 16.1: kein Multiplayer, keine Waffen, keine Menüs, Greybox. Die lila Kapseln sind
Ramm-Puppen zum Ausprobieren (einfache `RigidBody3D`), das echte Gegner-Array kommt mit Aufgabe 1.7.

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
| Feuern / Greifhaken (Schütze) | RT / LT (zeigt im Moment nur den Zielring) | linke / rechte Maustaste |
| Tausch anfragen / bestätigen | B | Tab |
| Hupe | X | H |

Solo mit Gamepad: Auto-Gas, LT bremst, LB driftet, rechter Stick zielt, RB Greifhaken.

Sonstige Tasten: `F1` Kamera schräg/steil, `F3` Fahrwerte aus der `.tres` neu laden (im Editor ändern, speichern,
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
