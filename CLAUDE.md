# Zwei am Steuer: Hinweise für Claude

Koop-Survivors-like für genau zwei Spieler in einem Fahrzeug (Godot 4.7.2 mit C#, Jolt-Physik). Sebastian schreibt Deutsch; Doku, Commits und Spieltexte sind Deutsch (Spieltexte zusätzlich Englisch in `game/locale/texte.csv`).

## Wo was steht

- `docs/GDD.md`: Gesamtstand des Designs. **Kapitel 17.1 sind getroffene Entscheidungen**, 17.2 offene Punkte. Vor Vorschlägen prüfen, ob etwas schon entschieden ist.
- `docs/UMSETZUNGSPLAN.md`: Phasen, Meilensteine, offene Pakete. `docs/review/ARBEITSPAKETE-*.md`: Pakete C-xx (Claude) und S-xx (Sebastian) mit Status.
- `docs/PROTOTYP.md`: was gebaut ist, Tasten, Testparameter. `docs/SOLO-PRUEFUNG.md`: Solo-Entscheidung.
- `docs/KOOP-TESTS.md`: Vergleich von Host und Gast, gefundene Koop-Fehler, Bewegungsprüfer, Gegenprobe. `docs/BILDVERSUCHE.md`: Entscheidung zu Glow, Explosionen, Lichtnetz und Tonwertkurve, dazu die Bildbewertung.
- `docs/ASSETS.md`: Herkunft jedes Assets, vor dem Einbinden eintragen.
- `docs/steam/`: Store-Texte, Capsule-Maße (Prüfskript `tools/steam-bilder.sh`), Fotomodus und Trailer-Drehbuch; `presskit/` ist die Presseseite.
- Code: `core/` ist enginefrei (Fahren, Kampf, Runde, Netz), `game/src/` verbindet es mit Godot. Arena und Hof entstehen aus Code. Hauptszene ist `game/scenes/Game.tscn` (bleibt bestehen, hält Retro-Look); sie hängt je Run eine `Main.tscn` darunter und tauscht sie beim Neustart aus.

## Bauen und testen

```powershell
dotnet test tests/ZweiAmSteuer.Core.Tests
```
```powershell
dotnet build game/ZweiAmSteuer.sln -warnaserror
```
```powershell
powershell -ExecutionPolicy Bypass -File tools\test.ps1            # Core + Godot; "komplett" auch die Spieltests
```

Headless-Spieltests (Godot laut `.godot-version`, unter Windows in `E:\Claude\Spiele-Basis\werkzeuge\godot\`): alle mit `bash tools/spieltests.sh` bzw. `tools\spieltests.ps1` (einzelne per Name, gegen einen Export mit `--exe`), oder direkt `--smoke-test`, `--hof-test`, `--ende-test`, `--gamepad-test`, `--menue-test`, `--texte-test` (Überlauf und Schriften in allen Sprachen), `--musik-test`, `--replay-test`, `--camping-test` (mit `--biom=camping`), `--garten-test` (mit `--biom=garten`), `--hafen-test` (mit `--biom=hafen`), `--vulkan-test` (mit `--biom=vulkan`), `--boss-test` (alle fünf Abschlussbosse), `--schicht-test` (mit `--schicht=5`, Schwierigkeitsstufen), `--foto-test` (Fotomodus und Kamerafahrten), `--varianten-test` (mit `--variante=demo` oder `--variante=friendspass`: Menü, Biom, Demo-Ende), `--muell-test` (mit `--wagen=muell`), `--traktor-test` (mit `--wagen=traktor`), `--limo-test` (mit `--wagen=limo`), `--pizza-test` (mit `--wagen=pizza`), `--feuerwehr-test` (mit `--wagen=feuerwehr`), `--fahrschule-test` (mit `--wagen=fahrschule`), `--zombiemeister-test`, `--duell-test` (mit `--zwei-gegen-zwei` für 2:2), `--renn-test` (mit `--zu-zweit`, `--zwei-wagen`, `--grosser-preis`, `--strecke=NAME`), z. B. `godot --headless --path game -- --gamepad-test`. Vorher einmal `--import`. Die Testskripte liegen in `game/src/Testing/` und hängen über `RunScript` an `Main`. Nach Änderungen an Netz, Dachsprung oder Kartenwahl zusätzlich `bash tools/gegenprobe.sh` (absichtlich falscher Code muss einen Kern-Test umwerfen). Bot-Simulation: `tools/Simulation`, `dotnet run -c Release -- --runs=16` (andere Wagen: `--wagen=muell|traktor|limo|pizza|feuerwehr|fahrschule`, Duell: `--modus=duell`, Abschlussboss früher: `--boss-ab=SEKUNDEN`, Schwierigkeitsstufe: `--schicht=N`).

## Arbeitsweise

- Zeilenenden LF (`.gitattributes`), Dateien UTF-8.
- Neue Spieltexte in `game/locale/texte.csv` (DE und EN), nicht fest im Code.
- Kern-Logik mit xUnit-Tests absichern; Abdeckung des Kerns ist in der CI auf mindestens 85 % gesetzt.
- Die Spiele-Basis (`E:\Claude\Spiele-Basis`) ist kein Git-Repo; zentrale Werkzeug-Dateien dort vor Änderungen sichern.
- Branch und Pull Request für Änderungen, nicht direkt auf `main`.
