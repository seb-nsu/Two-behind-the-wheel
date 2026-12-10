# Steam-Grafiken: Maßtabelle und Prüfung

**Paket:** Plan 3.22 (Claude-Teil) · **Stand:** 10. Dezember 2026 · Die Grafiken selbst macht Sebastian oder ein Capsule-Künstler (**S/E**).

Prüfen: Alle Dateien in einen Ordner legen, benannt wie in der Spalte „Datei“, dann

```bash
bash tools/steam-bilder.sh ordner/            # Cloud/Linux
```
```powershell
powershell -ExecutionPolicy Bypass -File tools\steam-bilder.ps1 ordner\
```

Das Skript (`tools/steam_bilder.py`, ohne Zusatzpakete) liest Maße, Format und Transparenz aus den Dateiköpfen, meldet falsche Maße, fehlende Pflicht-Grafiken, zu wenige Screenshots, nicht-16:9-Screenshots, Logos ohne Transparenz und Dateien über 5 MB. `--tabelle` gibt die Tabelle aus, `--streng` macht Warnungen zu Fehlern.

## Maßtabelle

Werte aus der Steamworks-Dokumentation (Store-Grafiken und Bibliotheks-Grafiken), gelesen 10.12.2026. Vor dem Hochladen noch einmal gegen die Seite prüfen, Valve ändert die Maße gelegentlich (zuletzt 2024 für die Store-Capsules).

| Datei | Maße (px) | Pflicht | Wo sie erscheint | Worauf achten |
| :--- | :--- | :--- | :--- | :--- |
| `header_capsule` | 920 × 430 | ja | oben auf der Store-Seite, „Empfohlen“, Tagesangebote, Big Picture | Key-Art mit Logo, nur der Titel als Text |
| `small_capsule` | 462 × 174 | ja | Suche, Bestseller, Neuerscheinungen (auch 120 × 45 und 184 × 69) | Logo füllt fast die ganze Fläche, muss winzig lesbar sein |
| `main_capsule` | 1232 × 706 | ja | großes Karussell auf der Startseite | Key-Art, Motiv mittig |
| `vertical_capsule` | 748 × 896 | ja | Startseite bei Sales | Hochformat, Logo oben oder unten |
| `page_background` | 1438 × 810 | nein | Hintergrund der Store-Seite | sonst nimmt Steam den letzten Screenshot |
| `library_capsule` | 600 × 900 | ja | Bibliothek, Sammlungen (auch 300 × 450) | Hochformat, Logo drauf |
| `library_header` | 920 × 430 | ja | Kopf in der Bibliothek | sonst Header Capsule |
| `library_hero` | 3840 × 1240 | ja | Kopfbild der Spielseite in der Bibliothek | **kein Text**, wichtige Motive in die Mitte: sicherer Bereich 860 × 380 |
| `library_logo` | 1280 breit und/oder 720 hoch | ja | über dem Hero | **PNG mit Transparenz**, nur Schriftzug und Zeichen; Lage wählt man nach dem Hochladen (links unten, oben, Mitte, unten) |
| `event_cover` | 800 × 450 | nein | Ankündigungen, Ereignisse | |
| `event_header` | 1920 × 622 | nein | Ankündigungen, Ereignisse | |
| `bundle_header` | 707 × 232 | nein | Bundle-Seite (Duo-Paket, GDD 14) | wie Key-Art |
| `screenshot_01` … | mindestens 1920 × 1080, 16:9 | mindestens 5 | Store-Seite | nur Spielszenen, keine Konzeptbilder, keine Werbetexte; mindestens 4 als „für alle Altersgruppen“ markieren |

Dazu, ohne Prüfung im Skript: Community-Icon 32 × 32 (PNG/JPG), Client-Icon als ICO mit 16 × 16 und 32 × 32, Trailer (MP4/MOV, H.264 + AAC, bis 1920 × 1080, 30 oder 60 Bilder/s, 16:9).

## Regeln für die Capsules

- **Nur der Titel als Text.** Keine Zitate, keine Preise, kein „Early Access“, keine Auszeichnungen. Zeitgebundenes (Update, Sale) gehört in die „Artwork Overrides“, die von selbst ablaufen.
- **Key-Art statt Screenshot.** Header, Main und Vertical zeigen dasselbe Motiv: der Eiswagen schräg von vorn, Fahrer und Schütze sichtbar (Schütze in der Klappe, Fahrer am Steuer), dahinter die Horde. Der Twist muss in der kleinen Fassung erkennbar sein: zwei Figuren, ein Wagen.
- **Keine KI-Bilder** für Capsules und Werbung (KI-OFFENLEGUNG.md, Abschnitt 1). Grundlage kann ein Fotomodus-Bild sein, das von Hand übermalt wird.
- **Logo lesbar auf jedem Hintergrund:** Schriftzug mit dunkler Kontur (wie die HUD-Schrift), Farben aus der 32er-Palette (ART-BIBLE.md).
- **Selten ändern.** Steam rät von häufigem Tausch ab.

## Screenshots mit dem Fotomodus

Der Fotomodus (Taste **P**, siehe [TRAILER.md](TRAILER.md)) speichert mit **F** ein PNG in `user://bilder/`. Das Spiel rendert in 960 × 540 (PS1-Look); das Foto wird pixelgenau verdoppelt und hat damit genau 1920 × 1080. Alle Screenshots haben dieselbe Pixelgröße wie im Spiel, also keine verschwommenen Hochskalierungen.

Reihe mit allen Kamerafahrten mitten in der Horde, ohne Hand:

```bash
xvfb-run -a -s "-screen 0 1920x1080x24" godot --path game --rendering-driver opengl3 -- --foto-bilder=/tmp/fotos [--biom=camping] [--wagen=muell]
```
```powershell
& $godot --path game -- --foto-bilder=C:\temp\fotos --biom=garten
```

Danach umbenennen in `screenshot_01.png` usw. und mit dem Skript prüfen. Für die Store-Seite eignen sich am besten: Kran (Übersicht über die Horde), Kreisfahrt (Wagen und Gegner nah), Vorbeiflug (Tempo), Kartenwahl mit beiden Markern (zeigt das Duo), ein Boss. Menübilder nur, wenn sie Teil des Spiels sind (Firmenzentrale, Briefing).

## Quellen

- Store-Grafiken: https://partner.steamgames.com/doc/store/assets/standard
- Bibliotheks-Grafiken: https://partner.steamgames.com/doc/store/assets/libraryassets
- Übersicht mit Formaten und Trailer-Angaben (abgerufen 10.12.2026): https://www.steampageanalyzer.com/blog/steam-page-asset-requirements
