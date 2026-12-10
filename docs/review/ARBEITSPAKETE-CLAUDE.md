# Arbeitspakete für Claude (aus dem Review vom 04.12.2026)

**Quelle:** `docs/review/REVIEW-2026-12.md` · **Gegenstück:** `docs/review/ARBEITSPAKETE-SEBASTIAN.md` (Pakete `S-xx`)
**Stand:** 10. Dezember 2026 · **Status:** im Repo seit 04.12.2026, am 05.12.2026 ohne Festtermine nach Abhängigkeiten neu geordnet, Haken am 10.12.2026 nachgezogen

**Stand 10.12.2026:** Zwischen 07. und 09.12. sind viele Plan-Aufgaben aus Phase 5 bis 7 gebaut worden (Überblick im Umsetzungsplan, Abschnitt „Offene Pakete aus dem Review 12/2026“). Für die Pakete hier heißt das: C-19 ist bis auf die Stoppuhr-Messung erledigt (Pixeltexturen per Skript, PR 52), C-21 ist durch den gebauten Umfang faktisch überholt und wartet nur noch auf Sebastians Bestätigung (Fragen 5 und 8), C-24 wartet weiter (Godot 4.8 am 10.12. beim Release Candidate 2).

**Abends am 05.12.2026:** C-22 und C-08 erledigt (C-08 auf Sebastians Wunsch vorgezogen, mit Plants vs. Zombies und Serious Sam als Vorbild; Details GDD 10.1). Nächste Claude-Pakete ohne Wartezeit gibt es damit keine mehr; C-38 (Greybox Fahrzeug 2 und Biom 2) kann ebenso vorgezogen werden, braucht für das Fahrzeug aber GDD 17.2 Punkt 8.

**Was sich am 05.12.2026 geändert hat:** Das Steam Next Fest ist abgesagt und mit allen Fristen gestrichen (C-29 entfällt). Der Early Access startet ohne festes Datum, wenn Sebastian das Spiel für fertig hält; Messlatte ist die EA-Reife-Liste im Umsetzungsplan (Abnahme M5). Die Pakete stehen deshalb in Stufen nach Abhängigkeiten statt nach Terminen. C-06 ist vollständig erledigt (Testskripte ausgelagert), C-20 erledigt, C-19 bis auf die Textur. Neu ist C-38 (Fahrzeug 2 und Biom 2 als Greybox, vorgezogen aus Phase 5).

Hier steht alles, was Claude erledigen kann: Code, Tests, CI, Doku, Recherche, Auswertung. „Cloud“ heißt: geht in einer Cloud-Sitzung mit dem Repo. „PC“ heißt: braucht Sebastians Rechner (Spiele-Basis außerhalb des Repos, MCP-Werkzeuge, Godot-Fenster, ACE-Step).

**Priorität:** **hoch** = vor dem nächsten Meilenstein, **mittel** = vor Demo bzw. Early Access, **niedrig** = bei Gelegenheit.
**Freigabe** heißt: Claude bereitet vor, Sebastian sagt Ja, erst dann wird es umgesetzt oder gemergt.

---

## 1. Reihenfolge nach Abhängigkeiten

| Stufe | Startet, wenn | Claude-Pakete | Führt zu |
| :--- | :--- | :--- | :--- |
| **A Jetzt** | – | ~~C-22 KI-Text für Steam~~ erledigt 05.12.2026 | Store-Text und Offenlegung liegen bereit |
| **B Tests** | Sebastian testet (S-03, S-05) | C-27 Auswertung | **M1 Go/No-Go** |
| **C Nach dem Go** | M1 | C-28 Rammen-Balance, ~~C-08 neue Gegner~~ (vorgezogen, erledigt 05.12.2026), C-38 Greybox Fahrzeug 2 und Biom 2, C-16 Snapshot (Messwerte aus S-03), C-21 Umfang (Fragen 5, 8), C-19 Rest (Textur aus S-09) | Clip-Test M2, Vertical Slice |
| **D Partnerkonto** | S-01 | C-25 Upload-Skript und Absturzberichte, eigene App-ID eintragen | Steam-Seite, Tests mit Fremden über Steam, **M3** |
| **E Vor Demo und EA** | Godot 4.8 erschienen, S-15 | C-24 Godot 4.8 und .NET 10, C-30 Rest | Demo M4, EA-Reife M5 |
| **Sicherung** | Frage 12 | C-26, C-31 | Sicherung vor weiteren Modellen |

Innerhalb einer Stufe gilt die Reihenfolge der Tabelle in Abschnitt 2.

**Empfehlung aus dem Review (Abschnitt 4.5 und 8.3):** Neue Mechaniken lohnen sich eher nach den Duo-Tests (S-05), weil die Tests zeigen, was bleibt. Das ist eine Empfehlung, keine Sperre: Wenn Sebastian weiterbauen will, wird weitergebaut.

---

## 2. Übersicht

### Offen

| Reihenfolge | Paket | Priorität | Ort | Wartet auf | Stand (10.12.2026) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| 2 | C-27 Auswertung Steam-Test und Duo-Tests | hoch | Cloud | S-03, S-05 | offen |
| 3 | C-28 Rammen-Balance | hoch | Cloud | C-27 | offen |
| 5 | C-38 Fahrzeug 2 und Biom 2 als Greybox | mittel | Cloud | M1, GDD 17.2 Punkt 8 | erledigt: Biom 2 am 05.12.2026, Fahrzeug 2 (Müllwagen) am 07.12.2026 |
| 6 | C-16 Snapshot verkleinern | mittel | Cloud | Messwerte aus S-03 | offen |
| 7 | C-21 Gekürzten Umfang in GDD und Plan eintragen | hoch | Cloud | Fragen 5, 8 | faktisch überholt: 5 Biome, 6 Wagen, 7 Sprachen und die Zusatzmodi sind gebaut; Bestätigung durch Sebastian offen |
| 8 | C-19 Asset-Kette: Eiswagen ins Spiel | hoch | PC + Cloud | Stunden aus S-09 | fast erledigt: Blockout im Spiel, Pixeltexturen per Skript seit 09.12.2026 (PR 52); offen nur die Stoppuhr-Messung |
| 9 | C-25 Steam-Upload-Skript, Absturzberichte | mittel | Cloud | S-01 | offen |
| 10 | C-24 Godot 4.8 und .NET 10 | mittel | Cloud + PC | vollständiges Release von 4.8 | offen (4.8 am 10.12.2026 bei RC 2) |
| 11 | C-30 Messungen und Komfort | niedrig | Cloud / PC | S-15 | teilweise (Benchmark-Schwelle, Mobile-Renderer offen) |
| 12 | C-26 Sicherung der Spiele-Basis | hoch | PC | Frage 12 | offen |
| 13 | C-31 Alte Ordner aufräumen | niedrig | PC | Frage 12 | offen |

### Erledigt und gestrichen

| Paket | Erledigt |
| :--- | :--- |
| C-01 Doku-Fehler, C-02 zentrale Werkzeug-Dateien, C-03 Fragebogen, C-04 Netz-Messung, C-05 Art-Bible, C-07 Gegner-Archetypen, C-09 Simulation in CI, C-10 InputMap, C-11 Interpolation, C-12 Bibliotheken entfernt, C-13 Kleinigkeiten, C-14 Steam-Härtung, C-15 Wiederverbinden, C-17 Windows-Lauf, C-18 LFS-Regel, C-23 Recherche | 04.12.2026 (PR 11) |
| C-06 `Main` aufteilen: Hauptmenü, Neustart ohne Szenen-Neuladen, Testskripte ausgelagert | 05.12.2026 (PR 16, 17 und dieser PR) |
| C-20 ACE-Step eingerichtet, drei Proben, von Sebastian für gut befunden | 05.12.2026 |
| Plan 3.14 (C-Teil) Musik im Spiel: Spieler in `Game`, Übergänge im Takt, Takt-Sync, Lautstärke im Menü, Proben als Platzhalter | 05.12.2026 |
| C-22 KI-Linie „offen“: GDD, Plan, Musikliste angepasst, Texte für Steam-Formular und Store-Seite DE/EN in `docs/KI-OFFENLEGUNG.md` (Sebastian hat Ton A gewählt) | 05.12.2026 |
| C-08 Sieben neue Gegnertypen statt zwei bis drei (Eimer-Zwerg, Möwe, Böller-Zwerg, Strandkrabbe, Maulwurf, Spucker, Rettungsschwimmer), vorgezogen ohne Duo-Go, dazu Blockbench-Modelle (Plan 3.5) | 05.12.2026 |
| C-32 bis C-34 (Bot-Test), C-35 bis C-37 (Codex-Prüfung) | 05.12.2026 (PR 13, 14) |
| ~~C-29 Entscheidungsvorlage Next Fest~~ | gestrichen 05.12.2026 (kein Next Fest) |

---

## 3. Offene Pakete in Reihenfolge

### Stufe A: Jetzt, ohne Wartezeit

#### C-22 KI-Linie durchziehen · hoch · Cloud · erledigt 05.12.2026
**Erledigt:** Linie „offen“ in GDD 15.5, 16.4, 17.2, Plan 3.4, 3.20 und Musikliste; Texte für Formular und Store-Seite in `docs/KI-OFFENLEGUNG.md`. Sebastian hat am 05.12. Ton A gewählt; Feinschliff des Wortlauts vor der Store-Seite.
Review 7.3, 17.2 Punkt 3. Kann starten: Musik mit ACE-Step und ihre Offenlegung sind seit 04.12. entschieden, ein KI-Hinweis auf Steam ist damit ohnehin nötig. Den Ton des Store-Texts bestätigt Sebastian (Rest von Frage 3).
- GDD 16.4 (Zeilen 601, 602) und Plan (Zeilen 194, 381) an die gewählte Linie anpassen.
- `docs/MUSIKLISTE.md` Zeile 49: riskante Formulierung „Grafik, Code-Design und Texte sind von Menschen gemacht“ ersetzen.
- Fertigen Text für das Steam-Offenlegungsformular und die Store-Seite (Deutsch und Englisch) entwerfen.

### Stufe B: Mit den Tests (bis M1)

Wartet auf S-03 und S-05.

#### C-27 Auswertung Steam-Test und Duo-Tests · hoch · Cloud
Wartet auf **S-03** und **S-05**.
- Steam-Test: CSV aus C-04 auswerten, Empfehlung für C-16.
- Duo-Tests: Fragebögen zusammenfassen, Go/No-Go-Vorlage nach `docs/UMSETZUNGSPLAN.md` Zeilen 149 bis 154, Liste „streichen, ändern, behalten“ für die Schützen-Aufgaben und das Rammen.
- Ideen aus der Codex-Prüfung als Optionen mitbewerten (`docs/review/CODEX-REVIEW-PRUEFUNG.md`): früher Kunde abseits der sicheren Route (K6), Lieferziel mit eigener Solo- und Duo-Wertung im Final-Sprint (K7), bei Solo-Überlastung Schusshilfe oder mehr Lieferzeit (K4), Hof-Erklärung Schritt für Schritt für Solo (K3).

### Stufe C: Nach dem Go (M1)

#### C-28 Rammen-Balance · hoch · Cloud
Review 4.3, 4.5. Wartet auf C-27.
- Optionen vorbereiten und per Simulation vergleichen: Ramm-Schaden begrenzen oder voller Schaden nur bei vom Schützen eingefrorenem Ziel. Umsetzen erst nach Sebastians Wahl.
- Ergänzung aus der Codex-Prüfung (K2): dem schwächeren Sitz eine früh erreichbare, sichtbare Erfolgshandlung geben; Auswertung getrennt nach Sitzverteilung erfahren/neu.

#### C-08 Zwei bis drei neue Gegnertypen · hoch · Cloud · erledigt 05.12.2026
**Erledigt:** sieben Typen statt zwei bis drei (GDD 10.1), Spawnplan mit Obergrenze und Pause, Bot-Simulation kennt sie, Blockbench-Modelle für alle Gegner (Plan 3.5), Hinweis beim ersten Auftritt, Smoke-Test und Gegner-Galerie. Bot-Simulation: Runde „Beide spielen gut“ endet im Mittel nach 4,2 statt 5,1 Minuten, der Anteil des Schützen an den Kills steigt. Feinschliff der Balance nach den Duo-Tests.
Review 4.3, 4.5, Top 10 Nr. 9. Wartet auf C-07 und das Go aus S-05.
- Ein Typ fordert den Fahrer (blockiert, weicht aus), einer den Schützen (fliegt, greift aus der Distanz an), optional einer für beide.
- Greybox-Darstellung, bis Sebastian Modelle liefert (S-10).

#### C-38 Fahrzeug 2 und Biom 2 als Greybox · mittel · Cloud
Neu 05.12.2026 (Plan Abschnitt 2, „Was früher kommen kann“). Wartet auf M1 (Go) und für das Fahrzeug auf die Entscheidung zu GDD 17.2 Punkt 8.
- Rasenmäher-Traktor (Plan 3.3) als Greybox mit eigenen Fahrwerten, eigenem Schussfeld und eigener Schützen-Aufgabe; prüft, ob Fahrzeug-Daten und Schützen-Aufgabe ohne Sonderfälle tauschbar sind.
- Campingplatz (Plan 5.2) als Greybox-Layout mit Zonen und Gegnermix aus der Archetypen-Tabelle; prüft Biom-Daten und Biom-Wechsel.
- Keine Modelle und Texturen; die kommen nach der Zeitmessung aus S-09.
- **Fertig, wenn:** beides wählbar und mit Smoke-Test abgedeckt ist.
- **Stand 05.12.2026:** Campingplatz fertig als Greybox (auf Sebastians Wunsch vorgezogen): im Menü und mit `--biom=camping` wählbar, online übertragen, eigener Gegnermix, Gasflaschen-Kette, Stinkwolke, Test `--camping-test`. Fahrzeug 2 offen.
- **Stand 07.12.2026:** Fahrzeug 2 ist der Müllwagen statt des Traktors (Sebastians Freigabe „Müllwagen spielbar“): eigene Fahrwerte, Schussfeld vorn, Mülltrennung am Förderband, Anwohner mit Tonne, Pressladung, im Menü und mit `--wagen=muell` wählbar, online übertragen, Bot-Abgleich gegen den Eiswagen, Test `--muell-test`. Fahrzeug-Daten laufen über `core/Vehicle/VehicleKind.cs` ohne Sonderfälle in Karten und Werkstatt. Damit ist C-38 erledigt; Blockbench-Modell offen.

#### C-16 Snapshot verkleinern · mittel · Cloud
Review 6.2. Nach C-04 und den Messwerten aus S-03.
- Delta gegen zuletzt bestätigten Stand, Quantisierung, Begrenzung auf eine Paketgröße unter ca. 1,2 KB oder Aufteilung in unabhängige Teile.

#### C-21 Gekürzten Umfang in GDD und Plan eintragen · hoch · Cloud
Review 5.4, 5.5, Top 10 Nr. 6. Wartet auf Sebastians Antworten (S-Fragen 5 und 8; Frage 4 hat sich mit dem Wegfall des Next Fest erledigt).
- **Stand 10.12.2026:** Faktisch überholt. Sebastian hat seit dem 07.12. fünf Biome, sechs Wagen, sieben Sprachen (Entwurf), Replay-Export, Streamer-Modus, Rennen, Zombiemeister und Duell bauen lassen. Statt der Kürzung braucht es nur noch seine Bestätigung, welcher Teil davon zum EA-Start gehört (z. B. Hafen, Fahrschulwagen, Zusatzmodi).
- GDD 14 und 17.1, Plan Phase 5: Early Access mit 2 Biomen, 2 Fahrzeugen, Deutsch und Englisch; Replay-Export gestrichen; Streamer-Modus und Zusatzmodi nach 1.0; Musik Demo 5 bis 6, 1.0 ca. 20 Tracks; Meta zum Start nur Freischaltungen und Kartenpool; Abschlussbosse als stärkere Varianten.
- `docs/MUSIKLISTE.md` an die gekürzte Zahl anpassen.
- Schätzungen im Plan nachziehen, sobald die Stunden aus S-09 vorliegen (Termine gibt es seit 05.12. keine mehr).

#### C-19 Asset-Kette: Eiswagen ins Spiel · hoch · PC + Cloud · teilweise
Review 3.2, 5.5, 8.3, Top 10 Nr. 4. Wartet auf **S-08** (Palette) und begleitet **S-09**.
- Blockout über Blockbench-MCP (nur bei offenem Blockbench), Export, gltfpack mit `-noq`, Godot-Import, PS1-Shader, Austausch der Greybox im Spiel.
- Jeden Schritt in `docs/WERKZEUGE.md` als Anleitung festhalten.
- Mit Sebastian die gemessenen Stunden in den Plan übertragen (kalibriert alles Weitere).
- **Stand 05.12.2026:** Blockout per Blockbench-MCP, Export, gltfpack, Import und PS1-Material erledigt (PR 15); Sebastian gefällt der Eiswagen als Grafik. Offen: Pixel-Textur aus S-09 einbauen und die gemessenen Stunden in den Plan übertragen.
- **Stand 09.12.2026:** Pixeltexturen für Eiswagen und alle anderen Modelle per `tools/blockbench/pixeltexturen.py` (PR 52). Offen bleibt die Stunden-Messung für Handarbeit (S-09).

### Stufe D: Mit dem Partnerkonto (S-01)

#### C-25 Steam-Upload-Skript und Absturzberichte · mittel · Cloud
Review 8.2. Nach **S-01**.
- `steamcmd`-Skript für Testbuilds über Steam-Branches (Plan 4.6, vorgezogen).
- Absturzberichte (z. B. Sentry, Plan 4.8), möglichst vor Tests mit Fremden.

### Stufe E: Vor Demo und Early Access

#### C-24 Godot 4.8 und .NET 10 · mittel · Cloud + PC
Review 3.2, 6.2, 6.4, 8.1, Top 10 Nr. 10. Erst wenn Godot 4.8 vollständig erschienen ist (Sebastian, 04.12.), möglichst vor M3; freigegeben über S-17.
- Vorab prüfen: gdUnit4Net, Steamworks.NET, beide Addons, Jolt-Verhalten.
- `global.json` anlegen, `.csproj`, `ci.yml` (Zeilen 30, 44), `setup-cloud.sh`, `.godot-version`, `werkzeuge\godot\` anpassen. Installation auf dem PC mit Sebastian.
- Wenn gdUnit4Net hakt: streichen, die Headless-Skripte reichen.

#### C-30 Messungen und Komfort · niedrig · Cloud / PC · teilweise (Abdeckung in der CI erledigt)
Review 3.2, 6.2, 8.2.
- Testabdeckung messen (coverlet), Benchmark-Schwelle in CI.
- Renderer Forward Plus gegen Mobile messen (Steam Deck, wartet auf S-15).

### Ohne feste Stufe: Sicherung

Wartet auf Frage 12. Sinnvoll vor weiteren Modellen (S-10).

#### C-26 Sicherung der Spiele-Basis · hoch · PC
Review 3.2, 3.5. Wartet auf **S-Frage 12** (gibt es schon ein Backup, wohin soll es gehen).
- Variante A: `assets\` als eigenes privates Git-Repo mit LFS. Variante B: tägliches Backup-Skript (z. B. Robocopy auf zweites Laufwerk oder Cloud-Ordner) als geplante Aufgabe.
- Vor dem ersten echten Modell (S-09) fertig.

#### C-31 Alte Ordner aufräumen · niedrig · PC
Review 3.3, 3.4. Wartet auf **S-Frage 12**.
- `E:\Claude\Werkzeuge` löschen; leeren Alt-Eintrag des Pfads `E:/Claude/Two-behind-the-wheel` in `~/.claude.json` entfernen; gltfpack nur noch an einer Stelle.

---

## 4. Erledigte und gestrichene Pakete

### Erledigt am 04.12.2026 (PR 11 und folgende)

#### C-01 Doku-Fehler im Repo berichtigen, Fest-Termine eintragen · hoch · Cloud · erledigt 04.12.2026
Review 3.4, 5.1, 5.5.
- `docs/UMSETZUNGSPLAN.md` Zeile 58: feste Next-Fest-Termine eintragen (Anmeldeschluss 25.04.2027, Prüfung ca. 10.05., Presse-Vorschau 03.06., Fest 14. bis 21.06.; Februar-Fest 2027 gestrichen; nur eine Teilnahme pro Spiel). **25.04.2027 als Entscheidungstag** aufnehmen.
- `docs/UMSETZUNGSPLAN.md`: Zeile 86 `sim/` → `tools/Simulation`; Zeile 343 „Komponist oder Lizenz“ → ACE-Step; Kapitel 13 um GDD 17.2 Punkte 8 und 9 ergänzen.
- `docs/GDD.md`: Zeilen 507 und 627 „Godot 4.3+“ → 4.7.2; Zeilen 520, 529, 533 als „geplant, noch nicht gebaut“ kennzeichnen (Reconnect, Replay-Puffer, `--simulate`); Zahlen in 4.1 an `tools/Simulation/out/bericht.md` angleichen.
- `docs/SETUP.md` Zeile 12: Simulation erwähnen.
- **Fertig, wenn:** PR offen, keine bekannten Widersprüche zwischen GDD, Plan und Code mehr.

#### C-02 Zentrale Werkzeug-Dateien berichtigen · hoch · PC · erledigt 04.12.2026
Review 3.3, 3.4, 3.5.
- `werkzeuge\engine.md`, `werkzeuge\programme.md`: `gltfpack -cc` entfernen, `-noq` und „nie `-c`/`-cc`“ eintragen. **Zuerst**, weil das sonst unbrauchbare Modelle erzeugt.
- `werkzeuge\ton.md`: ACE-Step als Hauptwerkzeug, Lyria nur noch Notiz.
- `werkzeuge\engine.md`: LimboAI und „C#-Tests noch nicht eingerichtet“ streichen.
- `werkzeuge\mcp\mcp.md`: Hinweis auf alten Projektpfad streichen.
- Eine Quelle festlegen: zentral = Installation, im Repo = nur Two-spezifisches. Die vier Werkzeug-Tabellen zusammenführen und auf die andere Stelle verlinken.
- Hinweis: Die Spiele-Basis ist kein Git-Repo. Vorher Kopie der Dateien anlegen (oder nach C-26).

#### C-03 Playtest-Fragebogen und Berichtsvorlage · hoch · Cloud · erledigt 04.12.2026
Review 4.2, 8.2, Top 10 Nr. 2. Voraussetzung für **S-05**.
- Fragebogen für fremde Duos: Rollen-Auslastung je Sitz, welche der drei Schützen-Aufgaben (Sorten, Kunden, Überhitzung) Spaß macht und welche nervt, Rammen gegen Schießen, Verständnis ohne Erklärung, „würdet ihr es kaufen, zu welchem Preis“.
- Beobachtungsbogen für Sebastian (was er still notiert: wo stockt das Duo, wann reden sie).
- Berichtsvorlage `docs/playtests/VORLAGE.md` plus kurze Ablaufkarte (Dauer, Reihenfolge, Gerät).
- Protokollvorlage für den Steam-Test **S-03**.

#### C-04 Netz-Messung für den Steam-Test · hoch · Cloud · erledigt 04.12.2026
Review 6.2 (Steam-Pfad, Snapshot-Größe), 6.4, Top 10 Nr. 1. Voraussetzung für **S-03**.
- Laufzeit-Protokoll: Snapshot-Größe in Bytes, Pakete pro Sekunde, Verlustquote, Anteil zerlegter Pakete (> ca. 1,2 KB), Ping, Vorhersage-Korrekturen.
- Ausgabe als CSV neben dem Spiel plus kleine Debug-Anzeige.
- Testablauf mit 300 Gegnern auf Knopfdruck (Debug-Taste oder Startparameter).
- Kurze Anleitung für S-03 in `docs/PROTOTYP.md`.

#### C-23 Recherche: Steam-Fristen, Friend's Pass, Konkurrenz · hoch · Cloud · erledigt 04.12.2026
Review 7.5, 4.5, 2.
- Steam-Fristen an der Primärquelle prüfen: Wartezeit nach App-Gebühr, Mindestdauer „Demnächst“, Prüfzeiten für Store-Seite und Demo. Daraus den spätesten Termin für **S-01** rückwärts rechnen.
- Anfrage an Valve zum Friend's Pass vorformulieren (Deutsch und Englisch) für **S-02**, inklusive Rückfallplan (Remote Play Together plus Duo-Paket).
- KI-Offenlegung: Primärseite im Steamworks-Partnerbereich lesen, sobald Zugang da ist (vorher nur Presseberichte).
- GDD Kapitel 2 um Drive Together und TerraTech Legion erweitern; Driveloop: Survivors, Dungeons & Drivers, Co-Drive Chaos, Rogue Tanks einzeln nachprüfen. Liefert die Spielliste für **S-07**.

#### C-05 Art-Bible-Entwurf · hoch · Cloud · erledigt 04.12.2026
Review 8.2, Top 10 Nr. 4. Gegenstück **S-08**.
- Eine Seite: Palette (Vorschlag, Sebastian legt fest), Formensprache, Texturgröße (z. B. 64 × 64), Schattierung, PS1-Shader-Werte, Polygon-Budget je Objektklasse, Benennung und Ordner.
- Ablage `docs/ART-BIBLE.md`.

#### C-07 Gegner-Archetypen als Daten · hoch · Cloud · erledigt 04.12.2026
Review 4.3, 6.2, 6.4. Voraussetzung für C-08 und C-09.
- Schalter `Elite`, `Inspector`, `Boss` in `core/Combat/EnemyField.cs` durch Archetyp-Index plus Datentabelle ersetzen (Tempo, Leben, Verhalten, Darstellung), wie in GDD 15.3 geplant.
- Verhalten als schlichte `enum`-Zustandsmaschine im Kern.
- Tests für jeden vorhandenen Typ unverändert grün.

#### C-09 Simulation für Minute 7 bis 15, in CI · mittel · Cloud · erledigt 04.12.2026
Review 4.5, 6.4, 3.2.
- Lauf mit `--unverwundbar` oder stärkeren Bots, damit Bosse, Lieferstopps und Endphase gemessen werden.
- Ausgabe als CI-Artefakt statt in versionierte Dateien unter `tools/Simulation/out/`.
- Aufnahme in `ci.yml` (Meilenstein M3) und in `tools/test.ps1`/`test.sh`.

#### C-10 Eingabe-Aktionen (InputMap) · mittel · Cloud · erledigt 04.12.2026
Review 3.2, 6.4. Nach C-06.
- Benannte Aktionen in `project.godot`, Debug-Tasten F2 bis F12 nur im Debug-Build. Grundlage für Tastenbelegung, Steam Deck, Remote Play Together.

#### C-11 Darstellung interpolieren · mittel · Cloud · erledigt 04.12.2026
Review 6.2, 6.4. Nach C-06.
- `_renderer.Render` und `UpdateHud` aus `_PhysicsProcess` nach `_Process`, Interpolation zwischen den letzten zwei Simulationsständen. Prüfen auf 144 Hz und (mit S-15) Steam Deck.

#### C-12 Unbenutzte Bibliotheken und Addons entfernen · mittel · Cloud · erledigt 04.12.2026
Review 6.2, 8.1, 8.2. **Freigabe über S-17**, weil die Werkzeugwahl am 04.12. getroffen wurde.
- GroveGames.BehaviourTree und Chickensoft LogicBlocks samt `core/Ai/` und `AiTests.cs` entfernen (oder LogicBlocks im Spielablauf aus C-06 einsetzen).
- Phantom Camera samt Autoload entfernen.
- `godot_ai` aus dem Export ausschließen (`export_presets.cfg`); nach vier Wochen ohne Nutzung entfernen.
- `docs/WERKZEUGE.md` nachziehen.

#### C-13 Kleinigkeiten · niedrig · Cloud · erledigt 04.12.2026
Review 3.3, 6.2, 6.4. Zusammen unter einem halben Tag.
- Doppelzeile `_hofScript?.Check(_tick);` (`Main.cs` 454/455); Gitter nur einmal pro Tick aufbauen (`CombatWorld.cs` 136, `EnemyField.cs` 157).
- Feste deutsche Texte in `texte.csv` (`Main.cs` 155, 157, 338, 402, 583; `Main.Run.cs` 326).
- Leck-Warnungen am Ende des Benchmarks beheben.
- Speicher-Anforderungen pro Tick abbauen (`Main.Net.cs` 65, 169; `SteamTransport.cs` 224; HUD-Texte; Kamera-Suche).
- Gegner-Kennung `ushort` auf Überlauf absichern.

#### C-14 Steam-Härtung · mittel · Cloud · erledigt 04.12.2026
Review 6.2, 6.4, 7.1. Eigene App-ID kommt aus **S-01**.
- App-ID aus Konfiguration statt fest 480; `RestartAppIfNecessary`; Lobby nach Beitritt schließen; Besitzerwechsel der Lobby behandeln.
- Native Steam-Bibliothek mit Prüfsumme laden oder einmalig ablegen; prüfen, ob `steam_api64.dll` im Windows-Export neben der EXE liegt.
- Besitzprüfung für Vollversion, Demo und Friend's Pass vorbereiten (abhängig von **S-02**).

#### C-15 Wiederverbinden · mittel · Cloud · erledigt 04.12.2026
Review 6.2, 6.4. Vor der Demo.
- Gast kann innerhalb von ca. 60 Sekunden zurück in die laufende Runde; Host pausiert solange.

#### C-17 Windows-Lauf in CI · mittel · Cloud · erledigt 04.12.2026
Review 3.2, 8.3.
- Wöchentlicher und manueller Lauf auf Windows, der die EXE mit `--smoke-test` startet.

#### C-18 LFS-Regel einschränken · mittel · Cloud · erledigt 04.12.2026
Review 3.4, 3.5. **Vor C-19**, Freigabe über **S-17**.
- `.gitattributes`: kleine PNG und `.glb` ohne LFS, LFS nur für Musik und Videos, damit Cloud-Sitzungen echte Dateien sehen.

### Erledigt am 05.12.2026

Bot-Test (`docs/review/BOT-TEST.md`), Codex-Prüfung (`docs/review/CODEX-REVIEW-PRUEFUNG.md`), Hauptmenü, Neustart, Testskripte, ACE-Step.

#### C-06 `Main` aufteilen, Spielablauf-Schicht · hoch · Cloud · erledigt 05.12.2026
Review 6.2, 6.4, Top 10 Nr. 8.
- `game/src/Boot/Main*.cs` (1.907 Zeilen) schneiden in: Spielablauf (Menü, Runde, Ergebnis, Pause), Sitzung und Netz, Anzeige, Debug.
- Kleines Hauptmenü, Pause, Neustart ohne Szene neu zu laden; Grundlage für Einstellungen, Speicherstand, Demo- und Friend's-Pass-Variante.
- Testskripte (`Main.Tests.cs`, `Main.Hof.cs`) hinter ein Debug-Symbol oder in eine eigene Assembly.
- Smoke-, Hof- und Netz-Test müssen danach weiter grün sein.
- Hinweis: Wenn LogicBlocks bleiben soll (C-12), wäre der Spielablauf der richtige Einsatzort.
- **Erledigt:** HUD-Presenter und Pause (04.12.), Hauptmenü nach Spielart (`Main.Menu.cs`), Neustart über `Game.tscn` ohne Szenen-Neuladen (05.12.), Testskripte ausgelagert (05.12.): Smoke-, Hof-, Ende-, Gamepad-, Menü- und Netztests sowie der Benchmark liegen als `RunScript` in `game/src/Testing/`; `Main` kennt nur die Basisklasse (`Boot/RunScript.cs`) und gibt den Skripten über `Main.TestAccess.cs` Zugriff. Build-Schalter `Testskripte` (Standard an; `Testskripte=false` baut ohne Skripte, z. B. für Steam). `tools/spieltests.sh`/`.ps1` führt alle Spieltests aus, mit `--exe` gegen einen exportierten Build; die CI nutzt es für Editor, Linux-Export und Windows-EXE.

#### C-20 ACE-Step einrichten · hoch · PC · erledigt 05.12.2026
Review 3.2, 7.3, 8.1, Top 10 Nr. 5. Zusammen mit **S-11**.
- Weg für AMD RX 7900 XT klären: ROCm unter Windows mit Python 3.12 (laut AMD) oder WSL. Installationsschritte, die Adminrechte brauchen, macht Sebastian.
- Drei Probe-Tracks erzeugen (Menü, Kampf, Boss), Laufzeit und Speicher notieren, Ergebnis in `werkzeuge\ki-lokal\ki-lokal.md`.
- Lizenzlage der Gewichte (Hugging-Face-Diskussion) nachverfolgen und festhalten.

#### C-32 Endbildschirm bleibt stehen · hoch · Cloud · erledigt 05.12.2026
- Befund: Nach HP 0 im Final-Sprint oder nach 15:00 stand die Simulation (gewollt), aber ohne Endbildschirm.
- Ursache: Der Endtext war ein Banner mit 999 s. `WatchState` und F7 setzten danach weitere Banner, das letzte lief ab, das Banner blieb leer.
- Lösung: `PrototypeHud.ShowEnd`, danach ändert `Flash` nichts mehr; F7 nach dem Ende gesperrt. Test `--ende-test` (Feierabend) und `--ende-test --ende-wrack`, gegen den alten Code rot.

#### C-33 gdUnit-Testlauf auf dem PC · mittel · PC · erledigt 05.12.2026
- Befund: `tools\test.ps1` → „Failed to connect: Connection timeout“.
- Ursache: Benutzer-Umgebungsvariable `GODOT_BIN` zeigt auf `4.7.2-stable\Godot_v4.7.2-stable_win64_console.exe` (ohne C#).
- Lösung: `test.ps1` übergeht ein `GODOT_BIN` ohne „mono“ mit Warnung und löscht `game/gdunit4_testadapter*` nach dem Lauf.

#### C-34 Testhook für virtuelle Gamepads · mittel · Cloud · erledigt 05.12.2026
- `game/src/Controls/PadSource.cs`: `Pads.Source` (echte Geräte oder `VirtualPads`), genutzt von `LocalInputReader` und der Gerätezuordnung.
- Test `--gamepad-test` über den normalen Eingabeweg.

#### C-35 Solo-Sorte · hoch · Cloud · erledigt 05.12.2026
- Befund (K8): Solo ignorierte Mausrad und E, obwohl GDD 12 „automatisch, zusätzlich von Hand“ zusagt. Am Pad suchte die Automatik nur 6 m um einen festen Punkt 10 m vor dem Wagen.
- Lösung: Von Hand geht solo immer, danach ruht die Automatik 4 s (`CombatWorld.ManualFlavorHold`). Die Automatik sucht entlang der Schusslinie bis zur Wurfweite (Kunde bis 3 m seitlich, sonst erster Zwerg bis 1,5 m seitlich). Tests in `OrdersTests.cs`.

#### C-36 Pause, Neustart, Geräte · hoch · Cloud · erledigt 05.12.2026
- Befund (T2, T4, K3): Start startete online beide Rechner neu, Select startete ohne Rückfrage neu, jedes Pad löste das aus. Hotplug verteilte Sitze still um, F2/F4 gingen beim Neustart verloren.
- Lösung: online keine Pause und kein Neustart über Start; Select/Rücktaste im laufenden Run erst beim zweiten Druck; nur zugeordnete Pads; An- und Abstecken pausiert mit Anzeige der neuen Zuordnung; F2 und F4 bleiben über den Neustart. `--gamepad-test` prüft das. Hauptmenü mit Modus- und Gerätewahl bleibt in C-06.

#### C-37 Kleinfunde · niedrig · Cloud · erledigt 05.12.2026
- Greifhaken-Seil zieht über `MoveAndCollide` statt per Teleport, Drehung hängt an `dt` (T6).
- `LocalInputReader.Reset()` beim Start und Gerätewechsel (T7).
- Greybox mit wenigen Segmenten (T3): Zwerg-Kapsel 12 Segmente statt 64.
- CI bricht ab, wenn der exportierte Build „Failed to instantiate an autoload“ meldet (T1).
- Doku: GDD 2, 11.2, 11.3, 12; WERKZEUGE/SETUP zu Meshy; `docs/ASSETS.md`; `CLAUDE.md`; Paketstatus in dieser Datei.

### Gestrichen

#### C-29 Entscheidungsvorlage zum 25.04. · gestrichen 05.12.2026
Review 5.5. Fertig bis ca. **15.04.2027**.
- Stand von Wunschlisten, Demo-Qualität, Playtest-Ergebnissen, offenen Paketen; Empfehlung Juni oder Oktober mit Folgen für den Early-Access-Termin.
- **Gestrichen:** Sebastian hat das Next Fest am 05.12.2026 abgesagt. Ersatz ist die EA-Reife-Liste (Plan, Abnahme M5), über die Sebastian den Start entscheidet.

## 5. Abhängigkeiten zu Sebastians Paketen

| Claude liefert | damit Sebastian kann |
| :--- | :--- |
| C-03 Fragebogen (erledigt) | S-05 fünf Duos testen |
| C-04 Netz-Messung (erledigt) | S-03 Steam-Test |
| C-19 Asset-Kette | S-09 Eiswagen messen, S-14 Clip-Test |
| C-22 KI-Text | S-13 Steam-Seite |
| C-23 Anfragetext, Fristen (erledigt) | S-01, S-02 |
| C-27 Auswertung | Go/No-Go (M1) |

| Claude wartet auf | Sebastians Paket |
| :--- | :--- |
| C-08, C-27, C-28, C-38 | S-05 (Go/No-Go), S-03 |
| C-16 | S-03 Messwerte |
| C-25, eigene App-ID | S-01 |
| C-21 | Fragen 5, 8 |
| C-26, C-31 | Frage 12 |
| C-19 (Rest) | S-09 |
| C-30 (Teil) | S-15 Steam Deck |
| C-38 (Fahrzeug) | GDD 17.2 Punkt 8 (Schützen-Aufgabe Fahrzeug 2) |
