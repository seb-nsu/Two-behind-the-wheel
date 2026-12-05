# Prüfung: Wie weit trägt das Solo-Spiel? (04.12.2026)

Frage aus dem Review (Abschnitt 10, Frage 7): Die Solo-Doppelsteuerung ist die Grundlage für Solo-Modus, Zombiemeister und Duell 1:1. Hält sie, seit der Schütze Sorten wechseln und Kunden bedienen muss?

**Kurzantwort:** Ja, das Solo-Spiel kann erhalten bleiben, aber nicht mit der heutigen Gamepad-Belegung. Der Sortenwechsel auf dem Steuerkreuz zwingt den linken Daumen vom Lenk-Stick, und das kostet in der Simulation ein Drittel der Überlebenszeit. Mit **automatischer Sorte im Solo** liegt Solo bei rund 80 % der Duo-Leistung. **Entschieden und umgesetzt am 04.12.2026** (`CombatWorld.AutoFlavor`, Sorte zusätzlich aufs Mausrad). Das ist ein vernünftiger Abstand für einen Modus „für Erfahrene, eigene Bestenliste“ (GDD 12).

## 1. Was im Code schon solo-fähig ist

| Bereich | Stand | Stelle |
| :--- | :--- | :--- |
| Steuerung beider Rollen | ein Gerät sitzt auf beiden Plätzen, Auto-Gas, LT bremst, Greifhaken auf RB | `core/Input/ControlInterpreter.cs`, `core/Input/SeatAssignment.cs` |
| Kartenwahl | eine Stimme reicht, ein Veto | `core/Cards/CardDraft.cs` (`DraftResolution.Solo`) |
| Sonderwaffe | ein Druck reicht statt zwei gleichzeitig | `Main.Run.cs` (`_special.Press(p, solo, …)`) |
| Hof-Onboarding | eine Hupe reicht | `core/Run/Courtyard.cs` |
| Chefin-Funk | eigene Auftragsliste ohne Platztausch | `core/Run/ChefRadio.cs` |
| Dachsprung | ersetzt solo den Rollentausch als Ausweichsprung | `Main.cs` (`RoofJump.Press(role, solo)`) |
| Online | solo nur lokal; online immer zwei Plätze | `Main.cs` Zeile 190 |

Regeln und Abläufe sind also durchgehend vorbereitet. Das Problem liegt allein bei den Händen.

## 2. Wo die Hände nicht reichen

Gamepad solo: linker Daumen lenkt, rechter Daumen zielt. Alles, was einen Daumen vom Stick nimmt, kostet entweder Lenken oder Zielen.

| Aufgabe | Taste solo | Folge |
| :--- | :--- | :--- |
| Feuern, Bremsen, Drift, Greifhaken | RT, LT, LB, RB | gut, Zeigefinger sind frei |
| **Sorte wechseln** | **Steuerkreuz** | linker Daumen verlässt den Lenk-Stick. Mit drei Sorten im Kreis oft zweimal drücken |
| Sonderwaffe, Hupe, Dachsprung | Y, X, B | rechter Daumen verlässt den Ziel-Stick, aber selten gebraucht |
| Aktives Nachladen | RT im richtigen Moment | gut |

Maus und Tastatur sind unkritischer: Die Sorte liegt auf E neben WASD. Besser wäre das Mausrad.

## 3. Simulation

Neue Szenarien in `tools/Simulation` (`--only=duo,solo,solo-ohne-sorten,solo-auto-sorte`). Solo-Annahmen, **nicht gemessen, sondern geschätzt**: rechter Stick dreht höchstens 300 °/s, ein neues Ziel wird erst nach 0,35 s übernommen, jeder Druck aufs Steuerkreuz nimmt den linken Daumen 0,3 s vom Stick. 16 Läufe je Szenario, gleiche Startwerte.

| Szenario | Überlebenszeit | Kills | Level | Kunden bedient | Anteil an Duo |
| :--- | :--- | :--- | :--- | :--- | :--- |
| Duo, beide spielen gut | 5,1 min | 1.955 | 17,3 | 14,2 | 100 % |
| Solo, heutige Belegung | 3,4 min | 552 | 10,2 | 8,6 | 67 % |
| Solo, ignoriert Sorten und Kunden | 3,6 min | 935 | 12,1 | 2,8 | 71 % |
| **Solo mit automatischer Sorte** (umgesetzt) | **4,1 min** | **1.310** | **14,9** | **9,9** | **80 %** |

Lesart:
- Mit heutiger Belegung ist es solo sogar besser, die Sorten zu ignorieren. Das heißt, die Sorten-Mechanik ist solo eine Strafe und kein Spiel.
- Der Bot wechselt im Duo 56-mal pro Minute die Sorte, solo 39-mal. Bei 0,3 s pro Druck fehlen solo rund 12 Sekunden Lenken pro Minute.
- Alle Szenarien sterben vor Minute 7 (bekannte Lücke, Review 4.3); über Bosse und Endphase sagt das nichts.

## 4. Empfehlung

1. **Solo: Sorte automatisch.** Die Sorte stellt sich solo auf die Mütze des anvisierten Zwergs oder den Wunsch des Kunden in Wurfweite ein. Kunden bleiben eine Aufgabe, weil der Fahrer hinfahren und zielen muss. Im Duo bleibt alles wie entschieden.
2. Maus und Tastatur zusätzlich: Sorte auch aufs Mausrad.
3. Solo-Schwierigkeit über die eigene Bestenliste auffangen, nicht über weniger Gegner. Wenn Playtests zeigen, dass Solo frustriert, Gegnerzahl solo um etwa 15 % senken.
4. Folgen für die Zusatzmodi: Zombiemeister und Duell 1:1 bauen auf derselben Solo-Steuerung auf. Mit automatischer Sorte bleiben beide möglich. Sie stehen ohnehin auf „nach 1.0“ (Review 4.4).
5. Prüfen mit Menschen: In den Duo-Tests (S-05) ein bis zwei Personen zusätzlich solo spielen lassen und die Annahmen oben messen.

Punkt 1 und 2 hat Sebastian am 04.12.2026 freigegeben; umgesetzt in `CombatWorld.Orders.cs` (`AutoFlavor`, `AutoFlavorFor`) und `LocalInputReader.cs` (Mausrad). Die Simulation nutzt dieselbe Regel.

**Nachtrag 05.12.2026 (Codex-Prüfung, Paket C-35):** Die Hand-Wahl wirkte solo zunächst gar nicht, obwohl GDD 12 sie zusagt. Jetzt gilt: Mausrad, E oder Steuerkreuz wählen solo von Hand, danach ruht die Automatik 4 Sekunden. Die Automatik sucht entlang der Schusslinie bis zur Wurfweite (Kunde bis 3 m seitlich, sonst der erste Zwerg mit Mütze bis 1,5 m seitlich), weil das Pad immer auf einen Punkt 10 m vor dem Wagen zielt und ein Kreis um diesen Punkt Kunden dahinter nicht fand.
