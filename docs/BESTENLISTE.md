# Bestenliste (Plan 5.7)

Stand 08.12.2026. Die Bestenliste ist lokal fertig. Steam kommt dazu, sobald Steamworks eingerichtet ist; dafür ist der Anschluss vorbereitet.

## Was es gibt

- **Zehn Tafeln:** Solo und Duo, je Biom (Strandpromenade, Campingplatz, Kleingartenkolonie, Hafen, Vulkan-Freizeitpark). Biome sind verschieden schwer, eine gemeinsame Tafel wäre unfair. Der Wagen steht im Eintrag, ist aber keine eigene Tafel.
- **Zehn Plätze je Tafel.** Sortiert nach Punkten (Schlusswertung inklusive, GDD 11.2.1). Bei Gleichstand bleibt der ältere Lauf vorn.
- **Je Eintrag:** Punkte, Rang, Wagen, Dauer, Lieferstopps, beste Kette, Sterne, Kills, Schlussbestellung ausgeliefert ja/nein, Datum.
- **Was nicht zählt:** Runden ohne Punkte, Zombiemeister-Runden (ein Mensch schickt die Wellen), Testläufe.
- **Anzeige:** Endbildschirm (Platz, „Neuer Rekord!“) und Firmenzentrale → Bestenliste.
- **Datei:** `user://bestenliste.txt` (Windows: `%APPDATA%\Godot\app_userdata\Zwei am Steuer\`). Textformat, eine Zeile je Eintrag; kaputte Zeilen werden übersprungen. Die alte `bestenliste.cfg` (bis 07.12.2026, nur Punkte) wird beim ersten Start übernommen und beim Strand einsortiert.

## Code

| Teil | Datei |
| :--- | :--- |
| Logik, Speicherformat, Steam-Details, Anschluss-Schnittstelle (enginefrei, getestet) | `core/Run/Leaderboard.cs`, Tests in `tests/.../LeaderboardTests.cs` |
| Laden, Speichern, Übernahme der alten Liste | `game/src/Run/LeaderboardStore.cs` |
| Eintrag am Rundenende, Menüseite | `game/src/Boot/Main.Leaderboard.cs` |
| Spieltests | `--menue-test` (Seite), `--ende-test` (Eintrag) |

## Steam anschließen (später)

**Sebastian in Steamworks** (App-Admin → Stats & Achievements → Leaderboards), je Tafel ein Leaderboard:

| Name | Sortierung | Anzeige |
| :--- | :--- | :--- |
| `solo_beach`, `solo_camping`, `solo_garden`, `solo_harbour`, `solo_volcano` | absteigend | numerisch |
| `duo_beach`, `duo_camping`, `duo_garden`, `duo_harbour`, `duo_volcano` | absteigend | numerisch |

Plan 5.7 fordert nur die Solo-Tafeln. Die Duo-Tafeln kosten nichts extra und sind dann gleich mit dabei; wer sie nicht will, legt nur die fünf Solo-Tafeln an. „Writes“ auf „Trusted“ lassen ist bei einem Koop-Spiel ohne Server nicht möglich, also „Not trusted“ (Client darf schreiben).

**Claude im Code:** eine Klasse `SteamLeaderboardBackend : ILeaderboardBackend` in `game/src/Net/`, die beim Start mit `SteamUserStats.FindLeaderboard(board.Id)` die Tafeln sucht und in `Submit` `UploadLeaderboardScore(handle, KeepBest, entry.Points, entry.ToDetails())` aufruft. Registrieren in `LeaderboardStore.Board.Backends`. `ToDetails()` liefert schon das Zusatz-Array (12 Werte, Version 1), `LeaderboardEntry.FromDetails` liest es für eine spätere Anzeige der Freundesliste wieder. Endbildschirm, Menü und lokale Liste bleiben unverändert; ohne Steam arbeitet alles wie heute.

## Auto-Gas (Solo-Doppelsteuerung)

Am Gamepad rollt der Wagen solo immer vorwärts (GDD 12). Der linke Trigger hat seit 08.12.2026 zwei Zonen: bis 35 % Weg nimmt er stufenlos Gas weg, ohne zu bremsen; tiefer bremst er bis zur Vollbremsung und fährt im Stand rückwärts. Werte in `ControlInterpreter.AutoThrottle` (`AutoThrottleDeadZone` 0,05, `AutoThrottleLiftZone` 0,35). Gilt in der Schicht, im Duell und in der Bot-Simulation. Ob 35 % passt, zeigt erst ein Test am Pad.
