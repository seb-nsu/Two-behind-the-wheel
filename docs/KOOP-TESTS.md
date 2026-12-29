# Koop-Tests: Host und Gast vergleichen, Bewegung prüfen, Tests prüfen

**Stand:** 29. Dezember 2026. Ziel: Koop-Fehler fallen im Test auf, nicht beim Spielen.

Die Ideen stammen aus [cranebeaker/coop-anything](https://github.com/cranebeaker/coop-anything) (MIT, Commit
`0d47b39`). Der Code dort wurde nur gelesen, nichts davon ausgeführt oder kopiert.

## 1. Zustand von Host und Gast vergleichen

`core/Net/SyncState.cs` schreibt den Spielzustand als Liste aus Pfad und Wert (Wagen, Rolle, HP, XP, Karten, Gegner,
Drops, Kunden, Duell). Der Host legt sie vor jedem Snapshot in eine Austauschdatei, der Gast vergleicht direkt nach
dem Übernehmen (`game/src/Testing/NetCompare.cs`). Eine Abweichung lässt den Test durchfallen und steht so in der Ausgabe:

```text
gegner/12/leben: Host 0.5 | Gast 1
```

Ein leerer Vergleich oder zu wenige verglichene Stände gelten als Fehler. Bleibt der Gast mehr als 45 Snapshots zurück,
meldet der Vergleich ihn als eingefroren. Vorbild: `tools/bots/coopbots/core.py`.

Eingebaut in `netz`, `netz-abbruch`, `netz-einstieg`, `netz-zm`, `netz-duell` und `netz-duell-2v2`.

**Grenze:** Zerbrochene Kisten kommen als eigenes Ereignis und dürfen deshalb bis zu 30 Stände nachhinken.

## 2. Koop-Fehlerfälle

`tests/ZweiAmSteuer.Core.Tests/KoopFehlerTests.cs` spielt Host und Gast in einem Prozess über `LatencyTransport` mit
Verzögerung und Verlust. Vorbild: `tools/bots/coopbots/fakecoop.py`. Zu jedem Fall gibt es eine Gegenprobe, die den
Fehler absichtlich herstellt und prüft, dass der Vergleich ihn meldet.

| Fall | Ergebnis |
| --- | --- |
| doppelt aufgehoben (Drop, Karte, Tastendruck) | kein Fehler gefunden |
| doppelt getroffen | **Fehler 2** (falsches Ziel nach einem Tod) |
| wiederbelebter Gegner | kein Fehler gefunden |
| eingefrorener Gast | **Fehler 1** (früher Neustart) |

### Gefundene Fehler (nur gemeldet, nicht behoben)

1. **Der Gast friert ein, wenn die Runde in den ersten 10 Sekunden neu startet.** Der Host zählt wieder ab null, ein
   Nachzügler der alten Runde hebt den Filter des Gasts aber wieder an. Danach verwirft er alles, bis der Host den alten
   Zähler überholt. Nachgestellt im Kern-Test und mit zwei echten Prozessen: Neustart bei Tick 300, danach rund 6 s
   Stillstand. Das Duell nutzt denselben Filter. Stelle: `core/Net/SnapshotOrder.cs`. Vorführen:
   `bash tools/spieltests.sh netz-neustart` (schlägt bis zur Behebung fehl, darum nicht in der Standardliste).
2. **Explosionen außerhalb des Kampf-Ticks können ihr Ziel verfehlen.** Stirbt ein Gegner, rückt der letzte der Liste
   auf seinen Platz, das Suchgitter bleibt bis zum nächsten Tick alt. Fass, Wurf und Dachsprung-Druckwelle treffen den
   nachgerückten Gegner dann nicht. Stelle: `EnemyField` (`RemoveDead` ohne neues Gitter).
3. **Nur gelesen, nicht nachgestellt:** Bricht die Verbindung ab, könnten Ereignisse über zerbrochene Kisten verloren
   gehen. Ein Gast mit neu gestartetem Programm sähe dann alle Kisten heil.

Zu 1 und 2 gibt es je einen fertigen Test, der mit `Skip` und Begründung ausgesetzt ist. Nach der Behebung nur `Skip` entfernen.

## 3. Bewegungsprüfer

**Taugt `tools/animcheck` als Vorbild?** Für die Fehlerarten und die Mindestdauern ja, direkt nutzbar nein: Es braucht
Knochen und Animationsnamen. Die Figuren hier haben beides nicht, sie bewegen sich als Ganzes per Code. Neu geschrieben
prüft `core/Diagnostics/MovementCheck.cs` die gezeichneten Lagen: Rutschen heißt „kommt voran, ohne die Haltung zu
ändern“, die T-Pose entspricht einer starren Haltung.

Aufruf: `bash tools/spieltests.sh bewegung` (rund eine Minute, zwölf Gegnerarten und elf Bosse). In den Netztests geht
es mit `--bewegung` auch beim Gast. Der Test gibt eine Liste aus und kein Urteil; er schlägt nur fehl, wenn eine Art
nie zu sehen war.

Ergebnis vom 29.12.2026 (24.857 Lagen, 23 Arten; keine starre Haltung, kein Zittern, kein Einsinken, keine Sprünge):

| Fund | Wert | Einschätzung |
| --- | --- | --- |
| Maulwurf rutscht | bis 6 m/s, bis 11,9 s | Absicht: Er gräbt, zu sehen ist der Erdhügel. Ein Wackeln des Hügels würde es klarer machen |
| Der Kunde schwebt | bis 0,40 m, 2,0 s | ansehen |
| Magma-Maskottchen schwebt | bis 0,29 m, 0,7 s | Hüpfen kommt durch die Glättung nicht ganz auf den Boden, kaum sichtbar |
| Grillkönig schwebt | bis 0,24 m, 0,5 s | wie Magma-Maskottchen |

Beim Gast mit 100 ms Verzögerung: 12.031 Lagen, kein Fund. Dort waren nur Zwerge unterwegs.
**Nicht erfasst:** Kunden am Straßenrand, der Wagen selbst, Duell und Rennen.

## 4. Gegenprobe: Taugen die Tests etwas?

`bash tools/gegenprobe.sh` baut je Zeile aus `tools/gegenprobe.txt` einen Fehler in eine Kopie im Temp-Ordner ein. Ein
Kern-Test muss anschlagen, der Lauf ohne Fehler muss grün sein. Das Repo bleibt unberührt. Dauer rund 50 Sekunden.
Vorbild: `tools/mutants`, dort mit Schaltern im Spielcode, hier ohne.

| Regel | Eingebaute Fehler | Vorher bemerkt | Jetzt |
| --- | --- | --- | --- |
| Dachsprung mit Rollentausch | Tausch ohne Partner, ganz unverwundbar, Anfrage läuft nie ab | 3 von 3 | 3 von 3 |
| Kartenwahl zu zweit | Partner statt Kapitän, Kapitän wechselt nicht, Veto unbegrenzt | 3 von 3 | 3 von 3 |
| Host entscheidet, nichts zählt doppelt | Snapshots ohne Reihenfolge, Eingabe doppelt, Rewind zu weit, Karte mehrfach, Rammen und Kontakt ohne Pause | 3 von 6 | 6 von 6 |

Unbemerkt waren: Snapshots ohne Reihenfolge, Karte wirkt beim Gast mehrfach (beide jetzt in `KoopFehlerTests`) und
Rewind über 500 statt 150 ms (jetzt `Rewind_reicht_hoechstens_150_ms_zurueck`).
