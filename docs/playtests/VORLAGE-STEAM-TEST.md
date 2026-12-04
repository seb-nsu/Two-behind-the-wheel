# Protokoll echter Steam-Test (Aufgabe 1.18)

- Datum, Uhrzeit: ___ · Build/Commit: ___
- Host: Ort ___, Leitung ___ · Gast: Ort ___, Leitung ___ (nicht im selben Netz)
- Start: beide mit `--testtasten` (für F6). Host drückt F9, Gast nimmt die Steam-Einladung im Overlay an

## Ablauf

1. Einladung aus dem Steam-Overlay senden. Kam sie an? ja / nein · Beitritt in ___ s
2. Eine normale Runde, so lange wie möglich.
3. Belastungstest: Host drückt im Spiel **F6** (300 Gegner), 2 Minuten fahren und schießen.
4. Nach der Runde die Messdatei `netz-messung-*.csv` beider Seiten an Claude geben (Ordner siehe Anzeige beim Beenden; Windows: `%APPDATA%\Godot\app_userdata\Zwei am Steuer\`).

## Eindruck (beide Seiten)

| Frage | Host | Gast |
| :--- | :--- | :--- |
| Ruckler (nie / selten / oft) | | |
| Verzögerung beim Lenken (keine / spürbar / störend) | | |
| Gegner springen / verschwinden | | |
| Abbruch? Wann? | | |

## Messwerte (Anzeige mit Taste N oder aus der CSV)

| Wert | normal | mit 300 Gegnern |
| :--- | :--- | :--- |
| Ping (ms) | | |
| Snapshot-Größe (Bytes) | | |
| Verlust (%) | | |
| Anteil zerlegter Pakete (%) | | |
| Korrekturen der Vorhersage pro Sekunde | | |
