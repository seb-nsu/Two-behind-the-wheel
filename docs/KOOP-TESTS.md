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

Eingebaut in `netz`, `netz-abbruch`, `netz-einstieg`, `netz-neustart`, `netz-neustart-host`, `netz-zm`, `netz-duell` und `netz-duell-2v2`.

**Grenze:** Zerbrochene Kisten kommen als eigenes Ereignis und dürfen deshalb bis zu 30 Stände nachhinken.

## 2. Koop-Fehlerfälle

`tests/ZweiAmSteuer.Core.Tests/KoopFehlerTests.cs` spielt Host und Gast in einem Prozess über `LatencyTransport` mit
Verzögerung und Verlust. Vorbild: `tools/bots/coopbots/fakecoop.py`. Zu jedem Fall gibt es eine Gegenprobe, die den
Fehler absichtlich herstellt und prüft, dass der Vergleich ihn meldet.

| Fall | Ergebnis |
| --- | --- |
| doppelt aufgehoben (Drop, Karte, Tastendruck) | kein Fehler gefunden |
| doppelt getroffen | **Fehler 2** (falsches Ziel nach einem Tod), behoben |
| wiederbelebter Gegner | kein Fehler gefunden |
| eingefrorener Gast | **Fehler 1** (früher Neustart), behoben |

### Gefundene Fehler

Fehler 1 und 2 sind seit dem 29.12.2026 behoben, die Tests dazu laufen mit.

1. **Behoben: Der Gast fror ein, wenn die Runde in den ersten 10 Sekunden neu startete.** Der Host zählt nach dem Neustart
   wieder ab null, ein Nachzügler der alten Runde hob den Filter des Gasts aber wieder an. Danach verwarf er rund 6 s lang
   alles, im Duell genauso. Jetzt steht die Nummer der Runde in jedem Snapshot (Protokoll 35): Eine ältere Runde fällt weg,
   eine neuere gilt sofort, auch wenn die Neustart-Nachricht verloren ging. Stelle: `core/Net/SnapshotOrder.cs`. Mit zwei
   echten Prozessen prüfen das `netz-neustart` (Gast startet neu) und `netz-neustart-host` (Host startet neu).
2. **Behoben: Explosionen außerhalb des Kampf-Ticks konnten ihr Ziel verfehlen.** Stirbt ein Gegner oder packt ihn der
   Greifhaken, rückt der letzte der Liste auf seinen Platz. Das Suchgitter blieb bis zum nächsten Tick alt, Fass, Wurf und
   Dachsprung-Druckwelle trafen den nachgerückten Gegner nicht. Jetzt baut der nächste Zugriff das Gitter neu auf. Stelle:
   `core/Combat/EnemyField.cs`.
3. **Offen, nur gelesen, nicht nachgestellt:** Bricht die Verbindung ab, könnten Ereignisse über zerbrochene Kisten verloren
   gehen. Ein Gast mit neu gestartetem Programm sähe dann alle Kisten heil.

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
| Host entscheidet, nichts zählt doppelt | Snapshots ohne Reihenfolge, Eingabe doppelt, Rewind zu weit, Karte mehrfach, Rammen und Kontakt ohne Pause; seit der Behebung auch: alte Runde zählt mit, Suchgitter bleibt alt | 3 von 6 | 8 von 8 |

Unbemerkt waren: Snapshots ohne Reihenfolge, Karte wirkt beim Gast mehrfach (beide jetzt in `KoopFehlerTests`) und
Rewind über 500 statt 150 ms (jetzt `Rewind_reicht_hoechstens_150_ms_zurueck`).

## 5. Absturz beim Beenden (Linux, behoben 29.12.2026)

Seit dem 06.12.2026 brachen Tests in der Linux-CI mit `malloc_consolidate(): unaligned fastbin chunk detected` oder
einem Segfault ab. Es sah nach einem Absturz beim Start aus, weil im exportierten Build die letzten Zeilen noch im Puffer
standen und im Log fehlten. Tatsächlich war der Test da schon bestanden.

- **Ursache:** Beim Beenden waren noch viele C#-Verweise auf Godot-Objekte offen. Der Finalizer-Thread von .NET gab sie
  frei, während die Engine ihre C#-Schicht abbaute. Betroffen waren vor allem Rechner mit sehr großem L3-Cache (Intel
  Xeon 6973P/6975P/8573C), weil .NET dort bis zum Schluss kaum aufräumt.
- **Behebung:** `Game._ExitTree` räumt vor dem Abbau auf (lokal gemessen 12 bis 25 ms).
- **Beleg** auf GitHub-Rechnern mit 256 MB Vorrat (`DOTNET_GCgen0size`), damit der Fehler überall auftritt:

  | Fassung | Test | ohne Aufräumen | mit Aufräumen |
  |---|---|---|---|
  | Godot | Demo und Müllwagen | 40 von 40 abgestürzt | 0 von 40 |
  | Export | Netz-Host | 12 von 12 abgestürzt | 0 von 12 |

- **Tests:** `beenden` und `beenden-netz`. Die Spieltests prüfen jetzt außerdem den Rückgabewert. Vorher galt ein Lauf,
  der nach seiner OK-Zeile abstürzte, als bestanden. Der zweite Versuch nach einem Absturz ist entfallen.
