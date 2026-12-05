# Zwei am Steuer – Umsetzungsplan

**Stand:** 2. Dezember 2026, fortgeschrieben bis 5. Dezember 2026 (Review-Pakete, Hauptmenü, Eiswagen-Blockout, ACE-Step) · **Grundlage:** [GDD.md](GDD.md) (Gesamtstand inkl. Entscheidungen aus Kapitel 17.1)

Dieser Plan beschreibt den Weg vom ersten Code bis Version 1.0. Jede Aufgabe ist markiert, wer sie erledigt und was dafür von außen gebraucht wird. Kalenderdaten sind **Vorschläge** und werden nach jedem Go/No-Go neu gesetzt.

---

## Inhalt

1. [Legende: Wer macht was?](#1-legende-wer-macht-was)
2. [Zeitplan auf einen Blick](#2-zeitplan-auf-einen-blick)
3. [Phase 0: Einrichtung](#3-phase-0-einrichtung)
4. [Phase 1: Prototyp (3 Wochen)](#4-phase-1-prototyp-3-wochen)
   - [Offene Pakete aus dem Review 12/2026](#offene-pakete-aus-dem-review-122026)
5. [Phase 2: Clip-Test (1 Woche)](#5-phase-2-clip-test-1-woche)
6. [Phase 3: Vertical Slice (6 Wochen)](#6-phase-3-vertical-slice-6-wochen)
7. [Phase 4: Demo, Friend's Pass, Steam Next Fest (4 Wochen + Fest)](#7-phase-4-demo-friends-pass-steam-next-fest-4-wochen--fest)
8. [Phase 5: Early-Access-Inhalt (6 Wochen)](#8-phase-5-early-access-inhalt-6-wochen)
9. [Phase 6: Early-Access-Start und Betrieb](#9-phase-6-early-access-start-und-betrieb)
10. [Phase 7: Version 1.0](#10-phase-7-version-10)
11. [Externe Systeme und Accounts: Übersicht](#11-externe-systeme-und-accounts-übersicht)
12. [Was Sebastian selbst tun muss: Übersicht](#12-was-sebastian-selbst-tun-muss-übersicht)
13. [Offene Entscheidungen mit Frist](#13-offene-entscheidungen-mit-frist)
14. [Arbeitsweise mit Claude Code](#14-arbeitsweise-mit-claude-code)
15. [Risiken für den Plan](#15-risiken-für-den-plan)

---

## 1. Legende: Wer macht was?

| Kürzel | Bedeutung | Beispiele |
| :--- | :--- | :--- |
| **C** | **Claude Code macht es selbst im Repo.** Code, Szenen, Daten, Shader, Skripte, Tests, CI, Texte als Entwurf, Dokumentation. Ergebnis kommt als Pull Request. | C#-Systeme, `.tscn`, `.tres`, Bot-Simulation, Build-Pipeline |
| **S** | **Braucht Sebastians Hände oder Entscheidung.** Spielgefühl beurteilen, Pixel-Art und Feinschliff, Verträge, Geld, Accounts, Freigaben, Review und Merge. | Prototyp anspielen, Modelle finalisieren, Go/No-Go |
| **E** | **Braucht ein externes System, Werkzeug, Konto oder Menschen.** Steht immer mit *was genau* und *ab wann*. | Steamworks-Partnerkonto, Sprecherin, Übersetzer, Playtester |

Viele Aufgaben sind kombiniert, z. B. **C + S**: Claude baut, Sebastian beurteilt. Bei **E** steht dabei, wer das externe System bedient.

**Grundregel:** Claude Code legt keine Accounts an, bezahlt nichts, unterschreibt nichts und speichert keine Zugangsdaten im Repo. Alles, was ein Login, Geld oder eine Unterschrift braucht, ist **S** oder **E**.

---

## 2. Zeitplan auf einen Blick

Vorschlag, gerechnet ab Dezember 2026. Die Feiertage sind als eine Woche Puffer eingeplant.

| Phase | Dauer | Zeitraum (Vorschlag) | Meilenstein | Go/No-Go-Frage |
| :--- | :--- | :--- | :--- | :--- |
| 0 Einrichtung | 1 Woche | 03.–11.12.2026 | M0: Projekt baut in CI, Werkzeuge laufen | Läuft die Pipeline Claude → Repo → Build? |
| 1 Prototyp | 3 Wochen + 1 Puffer | 14.12.2026 – 15.01.2027 | M1: spielbarer Online-Koop-Prototyp | Ist Fahren plus Schießen zu zweit lustig? |
| 2 Clip-Test | 1 Woche | 18.–22.01.2027 | M2: 5 Clips veröffentlicht, ausgewertet | Reagieren Menschen auf den Hook? |
| 3 Vertical Slice | 6 Wochen | 25.01. – 05.03.2027 | M3: ein Biom final, Steam-Seite online | Hält der finale Look, wachsen Wunschlisten? |
| 4 Demo | 4 Wochen + Fest | 08.03. – 02.04.2027, Next Fest Juni 2027 | M4: Demo + Friend's Pass bei Valve freigegeben | Spielzeit > 30 min, Wunschlisten-Sprung? |
| 5 EA-Inhalt | 6 Wochen | April – Mai 2027 (parallel zur Fest-Vorbereitung) | M5: EA-Build feature-complete | Ist der EA-Umfang fertig und stabil? |
| 6 EA-Start | laufend | Juli 2027 (nach dem Next Fest) | M6: Early Access live | > 85 % positive Reviews in Woche 1? |
| 7 Version 1.0 | 4–6 Monate nach EA | November 2027 – Januar 2028 | M7: 1.0 live | Inhalt komplett, Reviews stabil? |

**Warum Juli 2027 statt fünf Monate ab heute:** Das Februar-Fest 2027 hat Valve gestrichen, also zielt der Plan auf das Next Fest im Juni 2027 und startet den Early Access danach.

**Feste Termine Steam Next Fest Juni 2027** (Steamworks, geprüft 04.12.2026):

| Datum | Was |
| :--- | :--- |
| **25.04.2027, 23:59 PDT** (26.04. morgens in Deutschland) | **Anmeldeschluss.** Marketing-Material aktuell. **Entscheidungstag: Juni- oder Oktober-Fest** |
| 03.05.2027 | Steam holt Trailer für den offiziellen Fest-Trailer |
| 10.05.2027 | Demo-Build und Store-Seite zur Prüfung einreichen (für die Presse-Vorschau) |
| 24.05.2027 | letzte Frist für alle Prüfungen |
| 03.06.2027 | Presse-Vorschau beginnt |
| 14.–21.06.2027 | Next Fest |

Bedingungen: öffentliche Store-Seite, öffentliche Demo zum Fest-Start, Spiel erscheint erst nach dem 21.06.2027, **jedes Spiel nur einmal im Next Fest**. Nächstes Fest: Oktober 2027 (Termin offen).

Vorlauf außerhalb unserer Kontrolle: 21 Tage Wartezeit zwischen App-Gebühr und Veröffentlichung, Steuerprüfung bis zu 30 Tage, Store-Seite 7 Werktage vor Wunschtermin zur Prüfung einreichen, „Demnächst“-Seite mindestens 2 Wochen vor dem Start. Details in `docs/RECHERCHE-STEAM.md`.

```mermaid
gantt
    dateFormat  YYYY-MM-DD
    title Zwei am Steuer – Vorschlag
    section Entwicklung
    Einrichtung          :p0, 2026-12-03, 7d
    Prototyp             :p1, 2026-12-14, 33d
    Clip-Test            :p2, 2027-01-18, 5d
    Vertical Slice       :p3, 2027-01-25, 40d
    Demo                 :p4, 2027-03-08, 26d
    EA-Inhalt            :p5, 2027-04-05, 42d
    section Steam
    Steam-Seite online   :milestone, 2027-03-05, 0d
    Next Fest (Juni)     :crit, 2027-06-14, 7d
    EA-Start             :milestone, 2027-07-12, 0d
    Version 1.0          :milestone, 2027-12-01, 0d
```

---

## 3. Phase 0: Einrichtung

**Ziel:** Bevor die erste Mechanik entsteht, steht die Pipeline. Claude kann bauen, testen und Pull Requests öffnen; Sebastian kann jeden Build anspielen.

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 0.1 | Godot-Projekt anlegen: Ordnerstruktur (`game/`, `tools/` mit `tools/Simulation`, `docs/`), `.csproj`, `.gitignore`, `.gitattributes` mit Git LFS für Binärdateien | **C** | – | sofort |
| 0.2 | Godot 4.7.2 .NET (aktuelle stabile Version, festgelegt in Phase 0) und .NET 8 SDK lokal installieren | **S + E** | Download godotengine.org (Variante „.NET“), .NET 8 SDK von Microsoft | sofort |
| 0.3 | Godot .NET + .NET SDK im Cloud-Container verfügbar machen (Setup-Skript der Umgebung), damit Claude kompilieren und headless testen kann | **C + S** | Claude schreibt das Setup-Skript; Sebastian trägt es in den Umgebungs-Einstellungen ein und erlaubt Netzwerkzugriff auf die Download-Quellen | sofort |
| 0.4 | GitHub Actions: Build (Windows + Linux), Unit-Tests, headless Smoke-Test; Build-Artefakte zum Herunterladen | **C** | GitHub Actions im Repo aktiviert (**S**, ein Klick) | nach 0.1 |
| 0.5 | Git LFS für `.glb`, `.png`, `.wav`, `.ogg` einrichten | **C + E** | GitHub LFS-Kontingent (1 GB frei; bei Bedarf Datenpaket ca. 5 $/Monat, **S** bucht) | nach 0.1 |
| 0.6 | Test-Framework für C# (z. B. GdUnit4 oder xUnit für reine Logik) und erste Tests für `ModifiableStat` | **C** | – | nach 0.1 |
| 0.7 | Blockbench installieren, MCP-Plugin einrichten | **S + E** | Blockbench (kostenlos), MCP-Plugin für Blockbench. Läuft auf Sebastians Rechner; Claude steuert es über eine Remote-Control-Sitzung auf diesem Rechner | bis Ende Phase 1 (Modelle erst ab Phase 3 final) |
| 0.8 | Aseprite kaufen und installieren, CLI-Pfad prüfen | **S + E** | Aseprite-Lizenz (ca. 20 $, Steam oder itch.io) | bis Phase 3 |
| 0.9 | FFmpeg installieren (lokal und im Container) | **C + E** | FFmpeg (kostenlos); Claude ergänzt es im Setup-Skript | bis Phase 3 |
| 0.10 | Python 3 für SFX-Generator und Tools | **C** | im Container vorhanden; lokal bei Sebastian nur, wenn er Tools selbst ausführen will | sofort |
| 0.11 | Konkurrenz anspielen: RIGMAROLE und Co-Drive Chaos, je eine Runde zu zweit, Notizen zum Abstand | **S + E** | beide Spiele kaufen (Steam), ein Mitspieler | vor Ende Phase 1 (offener Punkt 17.2/6) |
| 0.12 | Zweiten Steam-Account bzw. zweiten PC für P2P-Tests klären | **S** | Ein Testpartner mit eigenem Steam-Account oder zweiter Rechner mit zweitem Account | bis Woche 3 des Prototyps |

**Abnahme M0**

- `main` baut in GitHub Actions grün für Windows und Linux.
- Claude kann im Container `dotnet build` und einen headless Godot-Start ausführen.
- Sebastian kann ein Build-Artefakt herunterladen und starten.

---

## 4. Phase 1: Prototyp (3 Wochen)

**Ziel (GDD 16.1):** Beweisen, dass Fahren plus Schießen zu zweit Spaß macht. Greybox, ein Biom, ein Fahrzeug, kein Meta.

**Stand und Anleitung zum Anspielen:** [PROTOTYP.md](PROTOTYP.md) (Woche 1, Aufgaben 1.1–1.5, Woche 2, Aufgaben 1.7–1.10, und Woche 3, Aufgaben 1.13–1.17, umgesetzt am 03.12.2026; 3D-Physik seit Woche 3 mit Jolt).

**Wichtig für die Accounts:** Für P2P-Tests braucht der Prototyp **noch keine eigene App-ID**. Steamworks-Entwickler testen Netzwerk-Code üblicherweise mit der öffentlichen Test-App-ID 480 („Spacewar“). Das Partnerkonto sollte trotzdem jetzt beantragt werden, weil die Prüfung von Identität, Bank- und Steuerdaten Zeit braucht (siehe 4.13).

### Woche 1: Fahrzeug, Kamera, Physik

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 1.1 | Fahrzeug-Controller: Arcade-Drift, Drift-Turbo (1,5 s → 2 s Schub), Bremsen, Rammen | **C** | – | KW 51 |
| 1.2 | `KoopCameraRig` nach GDD Anhang B, F1-Umschalter −52°/−70° | **C** | – | KW 51 |
| 1.3 | 3-Stufen-Kollision mit Greybox-Props, Anker-Poller, Katapult-Rampen an der Arenagrenze | **C** | – | KW 51 |
| 1.4 | Dachsprung-Dodge (lokal, zwei Eingabegeräte): Anfrage, Bestätigung, 0,8 s Sprung, Druckwelle, 12 s Abklingzeit | **C** | – | KW 51 |
| 1.5 | Input-Schicht: zwei Gamepads oder Gamepad + M/T, neutrale `PlayerInputPacket`s schon lokal | **C** | – | KW 51 |
| 1.6 | **Fahrgefühl anspielen und Werte nachjustieren** (Haftung, Drift-Winkel, Kamera-Abstand) | **S** | Gamepad, 30–60 min pro Iteration; Rückmeldung als Liste „zu träge / zu rutschig …“ | Ende KW 51 |

### Woche 2: Gegner, Waffen, Greifhaken

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 1.7 | Gegner-Array (Structs), Spatial Hash Grid 4 × 4 m, `MultiMeshInstance3D`, 300 Kapsel-Gegner | **C** | – | KW 52 |
| 1.8 | Softeis-Werfer (zielbar), Waffelrad, Streuselkanone; Projektil-Pool (600) | **C** | – | KW 52 |
| 1.9 | Magnet-Greifhaken: Ziehen, Schleudern, Stoßstangen-Bombe, Anker-Schwung, XP-Staubsauger | **C** | – | KW 52 |
| 1.10 | XP- und Treibstoff-Drops, Reserve-Stottern, Gummiband-Schutz | **C** | – | KW 52 |
| 1.11 | Performance-Messung: 300 Gegner, 60 FPS, Profiler-Bericht im PR | **C** | Ein Messlauf auf Sebastians Rechner oder Steam Deck (**S**), falls vorhanden | KW 52 |
| 1.12 | **Kampfgefühl anspielen** (Treffer-Feedback, Greifhaken-Soft-Lock) | **S** | wie 1.6 | Ende KW 52 |

### Woche 3: Netzwerk und Karten

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 1.13 | Steamworks-Anbindung in C# (Steamworks.NET oder Facepunch.Steamworks), Lobby, Einladung, Networking Sockets über Relay | **C + E** | Steamworks SDK (Download nach Login auf partner.steamgames.com, **S** stellt es bereit oder Claude nutzt die NuGet-Pakete), Test-App-ID 480 | KW 1/2027 |
| 1.14 | Host-autoritative Simulation, Peer-zu-Rolle-Zuordnung, Client-Side Prediction, 150 ms Rewind-Toleranz | **C** | – | KW 1 |
| 1.15 | Netzwerk-Simulation mit künstlicher Latenz (50/100/200 ms) als automatischer Test | **C** | – | KW 1 |
| 1.16 | Kartenwahl: 6 s Bullet-Time, Teamgeist-Bonus, Kapitäns-Token, Veto; 6 Kompromiss- und 2 Sonderkarten als `.tres` | **C** | – | KW 1 |
| 1.17 | 15-Minuten-Timer, Lieferstopp-Zone (Platzhalter), Platzhalter-SFX, DE/EN-Texte | **C** | – | KW 1 |
| 1.18 | **Echter Online-Test über zwei Steam-Accounts**, möglichst große Entfernung | **S + E** | Testpartner mit Steam-Account, beide im Steam-Client eingeloggt | KW 2 |
| 1.19 | **Playtest mit 5 externen Duos** | **S + E** | 10 Personen (5 Duos), die nicht am Projekt beteiligt sind; Build per Steam-Testzugang oder Download-Link; Fragebogen (Entwurf **C**) | KW 2–3/2027 |

**Abnahme M1 (Go/No-Go)**

- Fahren und Zielen funktionieren für den Gast ohne spürbaren Lag (Selbsttest 1.18 und Rückmeldungen 1.19).
- Mindestens 4 von 5 Duos wollen sofort eine zweite Runde.
- 300 Gegner bei stabilen 60 FPS auf dem Referenzrechner.
- Entscheidung **S**: weiter, nachbessern (max. 2 Wochen) oder Konzept ändern.

**Parallel in Phase 1 (nicht blockierend)**

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 1.20 | **Steamworks-Partnerkonto beantragen** | **S + E** | partner.steamgames.com: Firmen- oder Personendaten, Identitätsprüfung, Bankverbindung, Steuerfragebogen (für Deutschland u. a. Steuer-ID/USt-ID), App-Credit-Gebühr 100 $ pro App (wird nach 1.000 $ Umsatz erstattet) | Dezember 2026 |
| 1.21 | Gewerbe/Steuer klären: Gewerbeanmeldung, Kleinunternehmer oder Regelbesteuerung, Steuerberatung | **S + E** | Gewerbeamt, ggf. Steuerberater | vor Steam-Einnahmen, sinnvoll jetzt |
| 1.22 | Namensprüfung: „Zwei am Steuer“ / „Two Behind The Wheel“ in DPMA/EUIPO, Steam-Suche, Domain | **S + E** | Recherche DPMA-Register, EUIPO eSearch, Domain-Registrar; Claude kann eine Vorrecherche als Bericht liefern (**C**) | vor Phase 3 (Steam-Seite) |

### Offene Pakete aus dem Review 12/2026

Am 04.12.2026 in die nächste Phase übernommen (Entscheidung Sebastian). Details zu jedem Paket: [review/ARBEITSPAKETE-CLAUDE.md](review/ARBEITSPAKETE-CLAUDE.md) und [review/ARBEITSPAKETE-SEBASTIAN.md](review/ARBEITSPAKETE-SEBASTIAN.md), Hintergrund im [Review](review/REVIEW-2026-12.md). Empfehlung aus dem Review: neue Mechaniken eher nach den fünf Duo-Tests (S-05). Keine Sperre; Sebastian entscheidet, wann weitergebaut wird.

**Claude**

| Paket | Inhalt | Wartet auf | Bis |
| :--- | :--- | :--- | :--- |
| C-06 (Rest) | Hauptmenü erledigt 05.12.2026 (`Main.Menu.cs`, Test `--menue-test` in der CI). Neustart ohne Szenen-Neuladen erledigt 05.12.2026 (`Game.tscn` bleibt, tauscht nur den Run `Main.tscn` aus). Offen: Testskripte auslagern (der EXE-Smoke-Test in der CI braucht sie weiter) | – | vor der Demo |
| C-08 | Zwei bis drei neue Gegnertypen (Archetypen-Tabelle aus C-07 steht) | Duo-Tests S-05 | nach Go/No-Go |
| C-16 | Snapshot verkleinern (heute ca. 2,7 KB bei 300 Gegnern, also fragmentiert) | Messwerte aus dem Steam-Test S-03 | 31.03.2027 |
| C-19 | Asset-Kette: Eiswagen per Blockbench-MCP ins Spiel. Blockout, Export, gltfpack, Import und PS1-Material erledigt 05.12.2026; offen: Pixel-Textur (S-09) und die Stunden in den Plan übertragen | Textur und Zeitmessung aus S-09 | Clip-Test |
| C-20 | ACE-Step eingerichtet (05.12.2026), drei Proben erzeugt, von Sebastian für gut befunden (S-11) | – | erledigt |
| C-21, C-22 | Gekürzten Umfang und KI-Linie in GDD und Plan eintragen | Antworten auf die 13 Fragen (S-00) | – |
| C-24 | Godot 4.8 und .NET 10 | vollständiges Release von Godot 4.8 | – |
| C-25 | Steam-Upload-Skript, Absturzberichte | Partnerkonto S-01 | vor Tests mit Fremden |
| C-26, C-31 | Sicherung der Spiele-Basis, alte Ordner aufräumen | Frage 12 | – |
| C-27, C-28 | Auswertung Steam-Test und Duo-Tests, Rammen-Balance | S-03, S-05 | nach den Tests |
| C-29 | Entscheidungsvorlage Next Fest Juni oder Oktober | – | ca. 15.04.2027 |
| C-30 (Rest) | Benchmark-Schwelle in der CI, Forward Plus gegen Mobile | Steam-Deck-Messung S-15 | – |

**Aus dem Bot-Test 05.12.2026** ([Bericht](../tests/bot/bericht/BOT-TEST.md), Skripte unter `tests/bot/`)

| Paket | Inhalt | Stand |
| :--- | :--- | :--- |
| C-32 | Endbildschirm verschwand nach Rundenende oder Wrack, das Spiel wirkte eingefroren. Ursache: spätere Banner (F7, Level, Bestellung, Final-Sprint) überschrieben den Endtext, nach ihrer Zeit war das Banner leer. Behoben (Endtext bleibt stehen, F7 nach dem Ende gesperrt), neuer Headless-Test `--ende-test` und `--ende-test --ende-wrack` in der CI | erledigt 05.12.2026 |
| C-33 | gdUnit-Testlauf auf dem PC brach mit „Connection timeout“ ab. Ursache: `GODOT_BIN` zeigte systemweit auf die Godot-Fassung ohne C#. `tools\test.ps1` nimmt dann die .NET-Fassung laut `.godot-version` und räumt den Adapter-Ordner `gdunit4_testadapter_v5` nach dem Lauf weg | erledigt 05.12.2026 |
| C-34 | Gamepad ohne Gerät prüfbar: virtuelle Gamepads (`VirtualPads`) hinter `LocalInputReader`, Headless-Test `--gamepad-test` (Gas, Schuss, Tausch, Pause, Abstecken und Anstecken) in der CI | erledigt 05.12.2026 |
| C-06 (Rest) | Menüs und Optionen ließen sich nicht testen, weil es keine Menüszene gibt. Hauptmenü steht, Headless-Test `--menue-test` prüft Fokus, Online-Seite, Sprache, Einzelspieler und Neustart über `Game` | erledigt 05.12.2026 |

**Aus der Codex-Prüfung 05.12.2026** ([Bericht](review/CODEX-REVIEW-PRUEFUNG.md))

| Paket | Inhalt | Stand |
| :--- | :--- | :--- |
| C-35 | Solo-Sorte: Mausrad, E und Steuerkreuz wirken solo wieder (danach 4 s ohne Automatik), die Automatik sucht entlang der Schusslinie bis zur Wurfweite statt um einen festen Punkt | erledigt 05.12.2026 |
| C-36 | Online startet Start nicht mehr beide Rechner neu, Select/Rücktaste fragt im Run nach, nur zugeordnete Pads zählen, An- und Abstecken pausiert mit Anzeige, F2 und F4 bleiben über den Neustart | erledigt 05.12.2026 |
| C-37 | Seil mit Kollision, Eingabe-Reset, sparsame Greybox, CI-Prüfung auf Autoload-Fehler im Export, Doku (GDD, ASSETS.md, CLAUDE.md, Paketstatus) | erledigt 05.12.2026 |

**Sebastian**

| Paket | Inhalt | Bis |
| :--- | :--- | :--- |
| S-00 | Die 13 offenen Fragen aus dem Review beantworten | diese Woche (1, 3, 12, 13 zuerst) |
| S-01 | Partnerkonto, Gewerbe, Steuer, Namensprüfung | Dezember 2026 |
| S-02 | Friend's Pass bei Valve anfragen | nach S-01 |
| S-03 | Echter Steam-Test zu zweit (Netz-Messung mit Taste N, CSV wird gespeichert) | 20.12.2026 |
| S-04, S-05 | Testpersonen finden, fünf fremde Duos spielen lassen | 15.01.2027 (Go/No-Go) |
| S-06 | Wöchentliche Anspiel-Sitzung | laufend |
| S-07 | Konkurrenz anspielen | 20.12.2026 |
| S-09 | Eiswagen komplett mit Stoppuhr (Blockout macht Claude, siehe C-19) | Clip-Test 18.–22.01.2027 |
| S-10 bis S-13 | Modelle, Demo-Musik, Funksprüche, Store-Material | 05.03. bzw. 31.03.2027 |
| S-14 | Clip-Test | 18.–22.01.2027 |
| S-15, S-16 | Steam-Deck-Messung, Erfolgsziel | vor der Demo |
| S-18 | Entscheidungstag Next Fest | 25.04.2027 |

Schon erledigt am 04.12.2026: S-08 (Palette mit 32 Farben bestätigt, Art-Bible sonst Entwurf), S-17 (Freigaben C-12, C-18; C-24 später), Solo-Entscheidung (Eissorte solo automatisch, zusätzlich Mausrad; [SOLO-PRUEFUNG.md](SOLO-PRUEFUNG.md)).

---

## 5. Phase 2: Clip-Test (1 Woche)

**Ziel:** Prüfen, ob der Hook ohne Erklärung wirkt.

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 2.1 | Replay-Puffer und Export als 1080 × 1920 MP4 (Vorstufe des späteren Replay-Features), oder Aufnahme per OBS | **C** (Replay) / **S + E** (OBS) | FFmpeg; alternativ OBS Studio (kostenlos) | Anfang Phase 2 |
| 2.2 | Fünf Clip-Ideen mit Drehbuch (je 10 s, Hook in Sekunde 1) | **C** | – | Anfang Phase 2 |
| 2.3 | **Clips aufnehmen und schneiden** | **S** | Zwei Spieler, Schnittprogramm (z. B. DaVinci Resolve, kostenlos) | Phase 2 |
| 2.4 | **Social-Accounts anlegen und Clips posten** | **S + E** | Accounts auf TikTok, X, YouTube (Shorts); optional Instagram | spätestens Phase 2 |
| 2.5 | Optional: Setting-Test mit Standbildern (Fahrschule, Umzug, Wohnmobil) gegen Eiswagen | **C + S** | Claude baut Greybox-Szenen; Sebastian entscheidet, ob es den Test gibt (offener Punkt 17.2/2) | Phase 2 |
| 2.6 | Auswertung: Aufrufe, Teilen, Kommentare vom Typ „wo kann ich das spielen?“ | **C + S** | Sebastian exportiert die Zahlen; Claude wertet aus und schreibt den Bericht | Ende Phase 2 |

**Abnahme M2:** Mindestens ein Clip läuft deutlich besser als der Kanal-Durchschnitt. Entscheidung **S**.

---

## 6. Phase 3: Vertical Slice (6 Wochen)

**Ziel:** Ein Biom (Strandpromenade) in finaler Qualität, zwei Fahrzeuge, alle Kartentypen, ein Boss, finaler Look. Die Steam-Seite geht online.

### Spiel

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 3.1 | PS1-Render-Pipeline: 960 × 540 intern, Nearest-Upscaling, Vertex-Snapping, Affine-Texturen, Dither-Transparenz | **C** | – | Woche 1 |
| 3.2 | **32-Farben-Master-Palette festlegen** | **S** | Aseprite | erledigt 04.12.2026 (`docs/art/two-palette-32.*`) |
| 3.3 | Fahrzeug-Blockouts Eiswagen und Rasenmäher-Traktor in Blockbench, gruppiert (`chassis`, `wheel_fl`, `turret_mount`), Export `.glb` | **C + E** | Blockbench mit MCP-Plugin auf Sebastians Rechner, Remote-Control-Sitzung | Eiswagen erledigt 05.12.2026 (Gruppen `karosserie`, `raeder`, `tuete`; im Spiel, Ablauf in [WERKZEUGE.md](WERKZEUGE.md)); Rasenmäher-Traktor offen |
| 3.4 | **Feinschliff jedes Modells von Hand** (Pflicht für Steam ohne KI-Hinweis) | **S** | Blockbench, ca. 0,5–1 Tag pro Fahrzeug, 0,5 Tag pro Gegner | Woche 2–5 |
| 3.5 | Gegner-Blockouts: Möwe, Strandkrabbe, Gartenzwerg, Quallen-Pfütze, Sonnencreme-Spucker, Klammer-Kraken | **C + E** | wie 3.3 | Woche 2–3 |
| 3.6 | **Texturen 64 × 64 / 128 × 128, Effekt-Loops, UI-Pixel-Art** | **S** (Pixel-Art) + **C** (Batch-Export, Atlas, Import) | Aseprite + CLI | Woche 2–5 |
| 3.7 | Prozedurale Animation: Federphysik für Body Roll, Hoppel-Shader, Squash & Stretch | **C** | – | Woche 2 |
| 3.8 | Strandpromenade: Arena 350 × 350 m, Sonnenschirme, Sonnencreme-Fässer, Sandburgen | **C** (Layout, Logik) + **S** (Abnahme Lesbarkeit) | – | Woche 2–4 |
| 3.9 | Alle Kartentypen: Standard, Kompromiss, Duo-Synergie, Chaotische Sonderkarten; Evolutionen Flammenwaffel und Hirnfrost-Kanone | **C** | – | Woche 2–4 |
| 3.10 | Boss Riesen-Strandkorb-Krabbe inkl. Evolutions-Kiste | **C** | – | Woche 3–4 |
| 3.11 | Lieferstopp final, Ordnungsamt-Inspektor, Zusatzaufträge der Chefin, Blame-Tracker | **C** | – | Woche 3–4 |
| 3.12 | Diegetisches Onboarding im Hof | **C** | – | Woche 4 |
| 3.13 | Retro-SFX per Python-Skript, Funkfilter-Kette per FFmpeg | **C** | – | Woche 3 |
| 3.14 | **Musik** (Surf-Rock, Schlager-Parodie) | **S** (Erzeugen, Auswahl, Schnitt) + **C** (Godot-Einbindung, Beat-Takt) | Plan mit Trackliste und Prompts: [MUSIKLISTE.md](MUSIKLISTE.md). Lokal mit ACE-Step 1.5 (MIT-Lizenz), final verwendet und im Steam-Formular offengelegt (entschieden 04.12.2026) | Demo-Paket (13 Tracks) bis Ende Phase 4. ACE-Step läuft seit 05.12.2026, drei Proben in [musik_log.csv](musik_log.csv) |
| 3.15 | Chefin-Funksprüche: Texte entwerfen (**C**), finale Texte (**S**), Aufnahme (**S** oder Sprecherin, offener Punkt 17.2/4) | **C + S + E** | Für Vertical Slice reichen ca. 20 Sätze DE; Mikrofon oder Sprecherin über Casting-Plattform | Entscheidung Woche 1, Aufnahme Woche 4 |
| 3.16 | Headless-Balancing-Simulation (`--simulate=5000`), Ramm- und Artillerie-Bot, Telemetrie-CSV, Bericht | **C** | – | Woche 4–5 |
| 3.17 | **Balancing-Entscheidungen** anhand des Berichts | **S** | – | Woche 5 |
| 3.18 | Zweites Prototyp-Playtest mit neuen Duos | **S + E** | 3–5 neue Duos | Woche 6 |

### Steam-Seite

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 3.19 | **App-ID anlegen** (Hauptspiel) | **S + E** | freigeschaltetes Partnerkonto (1.20), 100 $ App-Credit | Woche 1 |
| 3.20 | **Steam-KI-Regeln prüfen** und Offenlegungs-Fragebogen ausfüllen (offener Punkt 17.2/3) | **S** (Entscheidung, Fragebogen) + **C** (Zusammenfassung der aktuellen Regeln aus der Steamworks-Doku) | Zugriff auf Steamworks-Dokumentation | Woche 1–2 |
| 3.21 | Store-Texte DE/EN (Kurz- und Langbeschreibung, Tags inkl. „Bullet Heaven“, Koop-Kennzeichnung) | **C** (Entwurf) + **S** (final) | – | Woche 3 |
| 3.22 | Capsule-Grafiken (Header, Small, Main, Vertical, Library Hero, Logo) in den von Steam verlangten Formaten | **S** oder **E** | Grafik-Programm oder Capsule-Künstler (bezahlt); Claude liefert Maßtabelle und Prüfskript für Formate (**C**) | Woche 3–5 |
| 3.23 | Screenshots (mind. 5) und Trailer (30–60 s, Hook in den ersten Sekunden) | **S** (Aufnahme, Schnitt) + **C** (Kamerafahrten/Debug-Modus für schöne Aufnahmen, Drehbuch) | OBS, Schnittprogramm | Woche 4–6 |
| 3.24 | Inhaltsfragebogen (Altersfreigabe-Angaben), Systemanforderungen, Sprachen | **S** (Ausfüllen) + **C** (Vorlage) | Steamworks | Woche 5 |
| 3.25 | **Store-Seite zur Prüfung einreichen und als „Demnächst“ veröffentlichen** | **S + E** | Valve-Prüfung (mehrere Werktage einplanen) | Woche 5–6 |
| 3.26 | **Next-Fest-Termin und Anmeldefrist prüfen und anmelden** | **S + E** | Steamworks → Veranstaltungen | sobald App-ID existiert |
| 3.27 | Discord-Server einrichten (Regeln, Kanäle, Bug-Report-Vorlage) | **S + E** (Server anlegen) + **C** (Struktur, Texte, Vorlagen) | Discord-Account | Woche 6 |
| 3.28 | Presskit-Seite (Fakten, Screenshots, Logo, Kontakt) | **C** (statische Seite im Repo) + **S** (Hosting, Impressum) | z. B. GitHub Pages oder eigene Domain; deutsches Impressum nötig | Woche 6 |

**Abnahme M3 (Go/No-Go)**

- Ein Biom, zwei Fahrzeuge, alle vier Kartentypen, ein Boss, finaler Look, keine Platzhalter-Grafik mehr im Slice.
- Steam-Seite ist live („Demnächst“), Wunschlisten wachsen ohne bezahlte Werbung.
- Bot-Simulation läuft automatisch in CI und meldet Ausreißer.

**Entscheidung zu Ende Phase 3 (S):** Eigenveröffentlichung oder Publisher (offener Punkt 17.2/5). Ein Publisher-Pitch ist mit Vertical Slice, Trailer und Wunschlistenzahl am stärksten. Claude kann Pitch-Deck und Kennzahlen-Übersicht vorbereiten (**C**), Gespräche und Vertrag sind **S** (bei Vertrag: Anwalt, **E**).

---

## 7. Phase 4: Demo, Friend's Pass, Steam Next Fest (4 Wochen + Fest)

**Ziel:** Kostenlose Demo (ein Biom, ein Fahrzeug) und Friend's Pass, rechtzeitig zum Next Fest im Juni 2027.

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 4.1 | Build-Varianten: Vollversion, Demo, Friend's Pass aus einem Code-Stand (Feature-Flags, getrennte Export-Presets) | **C** | – | Woche 1 |
| 4.2 | **Friend's-Pass-Konzept bei Valve klären:** ob als Demo-App mit Lobby-Beitritt zulässig ist und wie die Besitzprüfung des Hosts laufen soll | **S + E** | Anfrage über den Steamworks-Support; frühzeitig, da Freigabe nicht sicher ist | Anfang Phase 3, spätestens Woche 1 Phase 4 |
| 4.3 | Friend's-Pass-Logik: nur Lobby-Beitritt bei Host mit Vollversion, kein Hosten, kein eigener Meta-Fortschritt | **C** | Ergebnis aus 4.2 | Woche 1–2 |
| 4.4 | **Demo-App-ID und ggf. Friend's-Pass-App-ID anlegen** | **S + E** | Steamworks (Demos haben keine eigene App-Credit-Gebühr) | Woche 1 |
| 4.5 | Remote Play Together testen | **S + C** | Steam-Client, zwei Accounts; Claude prüft Eingabe-Zuordnung im Code | Woche 2 |
| 4.6 | SteamPipe-Upload automatisieren (`steamcmd`, `app_build`-Skripte, Depots für Windows/Linux) | **C + S** | Claude schreibt Skripte und CI-Job; **Sebastian legt einen eigenen Build-Account mit eingeschränkten Rechten an und hinterlegt die Zugangsdaten als GitHub-Secret** (Steam Guard beachten) | Woche 2 |
| 4.7 | Steam Deck: Steuerung, Lesbarkeit, 60 FPS, Linux-Build | **C** (Optimierung) + **S + E** (Test auf echtem Gerät) | Steam Deck (eigenes oder geliehenes); die Verifizierung selbst macht Valve nach Einreichung | Woche 2–3 |
| 4.8 | Absturzberichte und Telemetrie (nur anonym, Opt-in) | **C** | Entscheidung **S**, ob ein externer Dienst (z. B. Sentry) genutzt wird; Datenschutzerklärung | Woche 2 |
| 4.9 | Datenschutzerklärung und Impressum (DSGVO), falls Telemetrie oder Website | **S + E** | Generator oder Anwalt | Woche 2 |
| 4.10 | Demo-Feinschliff: Ende-Bildschirm mit Wunschlisten-Hinweis, Duo-Karte zum Teilen | **C** | – | Woche 3 |
| 4.11 | **Demo-Builds zur Prüfung einreichen** | **S + E** | Valve-Prüfung (mehrere Werktage) | Woche 4 |
| 4.12 | Streamer- und Presse-Liste (Koop- und Survivors-Kanäle), Anschreiben-Vorlagen DE/EN | **C** (Liste aus öffentlichen Quellen, Vorlagen) + **S** (Versand, Kontakt) | ggf. Keymailer oder Lurkit für Keys | ab Woche 3, Versand 2–3 Wochen vor dem Fest |
| 4.13 | **Next Fest durchführen:** Livestream auf der Store-Seite, Discord betreuen, Feedback sammeln | **S** + **C** (Auswertung) | Streaming-Software; Zeit während der Fest-Woche | Juni 2027 |

**Abnahme M4**

- Demo und Friend's Pass sind von Valve freigegeben und funktionieren zusammen mit der Vollversion.
- Mittlere Spielzeit der Demo über 30 Minuten, deutlicher Wunschlisten-Sprung zum Fest.

---

## 8. Phase 5: Early-Access-Inhalt (6 Wochen)

**Ziel:** Biome 1–3, vier Fahrzeuge, Meta-Fortschritt, Solo-Doppelsteuerung, sieben Sprachen. Läuft zeitlich teils parallel zur Fest-Vorbereitung.

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 5.1 | **Entscheidung Abschlussboss im EA** (eigener Boss pro Biom oder stärkere Varianten, offener Punkt 17.2/7) | **S** | Claude liefert Aufwandsschätzung beider Varianten (**C**) | Woche 1 |
| 5.2 | Biom 2 Campingplatz und Biom 3 Kleingartenkolonie: Layout, Props, Gegnermix | **C** + **S** (Feinschliff Modelle, Texturen) | Blockbench, Aseprite | Woche 1–4 |
| 5.3 | Boss König der Möwen + EA-Abschlussbosse nach 5.1 | **C** | – | Woche 2–4 |
| 5.4 | Fahrzeuge Müllwagen und Hochzeitslimousine (Blockout **C**, Feinschliff **S**), Sonderfähigkeiten | **C + S** | Blockbench | Woche 1–3 |
| 5.5 | Meta-Fortschritt: Firmenzentrale, Werkstatt, Kartenpool, Biom-Freischaltung, Duo-Statistik als Bild | **C** | – | Woche 2–4 |
| 5.6 | Steam-Cloud-Speicherstände, Steam-Errungenschaften (inkl. Icons **S**) | **C + S** | Steamworks-Konfiguration durch **S** | Woche 3 |
| 5.7 | Solo-Doppelsteuerung mit Auto-Gas und eigener Bestenliste (Steam Leaderboard) | **C** | Leaderboard in Steamworks anlegen (**S**) | Woche 3 |
| 5.8 | Replay-Taste (15 s, Hochformat) final, Streamer-Modus | **C** | Twitch-Chat-Voting: Twitch-Entwickler-App mit Client-ID (**S + E**, kostenlos) | Woche 4 |
| 5.9 | Lokalisierungs-Pipeline: Godot-`.csv`, Überlauf-Check, Schriftarten mit CJK- und Kyrillisch-Abdeckung (z. B. Noto, freie Lizenz) | **C** | – | Woche 1 |
| 5.10 | KI-Übersetzungsentwürfe für EN, zh-Hans, ja, es, pt-BR, ru | **C** | finale deutsche Texte von **S** als Quelle | Woche 3 |
| 5.11 | **Muttersprachler-Prüfung** der sechs Fremdsprachen | **S + E** | sechs Prüfer oder eine Agentur; Textmenge wird aus der `.csv` gezählt (**C**, Schätzung 6.000–10.000 Wörter); Budget je nach Anbieter | Beauftragung Woche 2, Lieferung bis Woche 5 |
| 5.12 | Chefin-Sprachaufnahmen komplett (DE, ggf. EN) | **S + E** | wie 3.15 | Woche 3–5 |
| 5.13 | Store-Seite in allen sieben Sprachen | **C** (Entwurf) + **E** (Prüfung, mit 5.11) | – | Woche 5 |
| 5.14 | Geschlossener EA-Test (Steam Playtest oder Beta-Branch) mit Discord-Community | **S + E** | Steam-Playtest-Funktion oder Beta-Branch mit Passwort; 20–50 Tester | Woche 5–6 |
| 5.15 | Bugfix-Runde und Stabilität (Reconnect, Speicherstände, Latenz) | **C** | Bug-Berichte aus 5.14 | Woche 5–6 |

**Abnahme M5:** EA-Umfang laut GDD vollständig, keine bekannten Absturzfehler, Sprachen geprüft, Steam Deck spielbar.

---

## 9. Phase 6: Early-Access-Start und Betrieb

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 6.1 | Early-Access-Fragen auf der Store-Seite (Warum EA, Dauer, geplante Inhalte, Preis) | **C** (Entwurf) + **S** | – | 4 Wochen vor Start |
| 6.2 | **Preis setzen** (7,99 $, Start mit 20 % Rabatt), Regionalpreise, Duo-Paket als Bundle | **S + E** | Steamworks Preisverwaltung | 4 Wochen vor Start |
| 6.3 | **Release-Build zur Prüfung einreichen**, Starttermin setzen | **S + E** | Valve-Prüfung; Steam verlangt eine Mindestzeit als „Demnächst“ vor dem Start | 2–3 Wochen vor Start |
| 6.4 | Launch-Trailer, Patchnotes-Vorlage, Ankündigung DE/EN | **S** (Trailer) + **C** (Texte) | – | 2 Wochen vor Start |
| 6.5 | **Start-Knopf drücken** | **S** | – | EA-Start |
| 6.6 | Wöchentliche Fehlerbehebung: Bug-Triage aus Discord und Steam-Foren, Fixes, Patchnotes | **C** (Triage, Fix, Notes) + **S** (Freigabe, Upload) | Sebastian leitet Berichte weiter oder gibt Lesezugriff; Upload über CI (4.6) | ab Start, wöchentlich |
| 6.7 | Inhalts-Update „Seebrücke und Hafen“ | **C + S** | wie Phase 5 | 2–3 Wochen nach Start |
| 6.8 | Inhalts-Updates Pizza-Roller (eigenes Balancing für Seiten-Schussfeld) und Feuerwehr-Oldtimer | **C + S** | wie Phase 5 | alle 2–3 Wochen |
| 6.9 | Fahrschulwagen freischaltbar (Zeitpunkt offen; Vorschlag: mit dem Hafen-Update) | **C + S** | Entscheidung zum Zeitpunkt (**S**) | EA |
| 6.10 | Kennzahlen-Bericht nach Woche 1 und monatlich (Reviews, Verkäufe, Spielzeit, Koop-Anteil) | **C** (Auswertung) | Sebastian exportiert Steamworks-Zahlen (**S**) | ab Start |

**Abnahme M6:** über 85 % positive Reviews in der ersten Woche.

---

## 10. Phase 7: Version 1.0

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 7.1 | Biom 5 Vulkan-Freizeitpark: Lava, Achterbahn-Abkürzungen, Magma-Fässer, Piñatas | **C + S** | Blockbench, Aseprite | EA-Monat 2–4 |
| 7.2 | Finalboss „Der Kunde“ mit Phasen Verfolgung/Abwehr | **C** + **S** (Modell-Feinschliff, Spielgefühl) | – | EA-Monat 3–4 |
| 7.3 | Schwierigkeitsstufen („Schichten“) | **C** | – | EA-Monat 3 |
| 7.4 | Neue Texte für alle Sprachen, Muttersprachler-Prüfung | **C + E** | wie 5.11 | EA-Monat 4 |
| 7.5 | Steam-Deck-Verifizierung beantragen bzw. Status prüfen | **S + E** | Valve | vor 1.0 |
| 7.6 | 1.0-Trailer, Pressemitteilung, Streamer-Aktion | **S** + **C** (Texte, Listen) | – | 4 Wochen vor 1.0 |
| 7.7 | Release-Build 1.0 einreichen und veröffentlichen | **S + E** | Valve-Prüfung | 1.0 |

**Nach 1.0 (Ausblick):** kleine Erweiterungen (Preis offen, eher unter 2,99 $), danach Konsolen-Ports. Für Switch und PlayStation braucht es eigene Entwicklerverträge mit Nintendo und Sony, Devkits, eine Altersfreigabe über IARC/USK und für Godot meist einen Porting-Dienstleister, weil die Konsolen-Exporte nicht frei verfügbar sind (**S + E**). Das wird erst nach 1.0 geplant.

---

## 11. Externe Systeme und Accounts: Übersicht

Sortiert nach dem Zeitpunkt, ab dem es gebraucht wird. Kosten sind Richtwerte (Stand Ende 2026) und vor dem Kauf zu prüfen.

| System / Werkzeug / Partner | Wofür | Wer bedient es | Kosten (Richtwert) | Gebraucht ab |
| :--- | :--- | :--- | :--- | :--- |
| **GitHub** (Repo, Actions, LFS) | Code, CI-Builds, Pull Requests | C arbeitet darin; S aktiviert Actions, verwaltet Secrets | frei; LFS-Zusatzpaket optional ca. 5 $/Monat | Phase 0 |
| **Cloud-Umgebung von Claude Code** (Setup-Skript, Netzwerkfreigaben) | Godot .NET, .NET SDK, FFmpeg im Container | S trägt Setup-Skript ein, C schreibt es | im Abo enthalten | Phase 0 |
| **Godot 4 .NET + .NET 8 SDK** | Engine | C (Container), S (lokal) | frei | Phase 0 |
| **Steam-Client + zwei Steam-Accounts** | P2P-Tests mit App-ID 480, später eigene App | S + Testpartner | frei | Prototyp Woche 3 |
| **Steamworks SDK** (bzw. Steamworks.NET / Facepunch.Steamworks) | Lobby, Networking, Cloud, Errungenschaften | C | frei | Prototyp Woche 3 |
| **Steamworks-Partnerkonto** | App-IDs, Store-Seite, Builds, Next Fest | S | 100 $ pro App (rückerstattbar ab 1.000 $ Umsatz); Identitäts-, Bank- und Steuerprüfung | **jetzt beantragen** (Dezember 2026) |
| **Gewerbeamt / Steuerberatung** | Einnahmen aus Steam korrekt versteuern | S | Gebühr Gewerbeanmeldung ca. 20–60 €; Beratung nach Aufwand | vor erster Steam-Einnahme |
| **Playtester (externe Duos)** | Go/No-Go-Tests | S organisiert, C liefert Fragebogen und Auswertung | Zeit, ggf. kleine Dankeschöns | Prototyp Woche 3, danach jede Phase |
| **RIGMAROLE, Co-Drive Chaos** | Konkurrenz-Abgleich | S | Kaufpreis beider Spiele | Phase 1 |
| **Social Media** (TikTok, X, YouTube) | Clip-Test, Marketing | S | frei | Phase 2 |
| **OBS Studio, Schnittprogramm** | Clips, Trailer | S | frei (z. B. DaVinci Resolve) | Phase 2 |
| **Blockbench + MCP-Plugin** | 3D-Blockout durch Claude, Feinschliff durch Sebastian | C über Remote Control auf Sebastians Rechner; S für Feinschliff | frei | Phase 3 (Test schon in Phase 1) |
| **Aseprite (inkl. CLI)** | Texturen, Effekte, UI | S (Pixel-Art), C (Batch-Export) | ca. 20 $ einmalig | Phase 3 |
| **FFmpeg** | Funkfilter, Replay-Export | C | frei (Lizenz LGPL beachten, wenn mit dem Spiel ausgeliefert) | Phase 2–3 |
| **Musik** (lokal mit ACE-Step, entschieden 04.12.2026; KI-Offenlegung bei Steam) | Soundtrack, Streamer-Modus | S | je nach Vertrag, offen | Auswahl Phase 3, Lieferung bis Phase 4 |
| **Sprecherin der Chefin** (oder selbst) | Funksprüche | S (Entscheidung 17.2/4) | je nach Umfang und Plattform | Entscheidung Phase 3 Woche 1 |
| **Capsule-Künstler** (optional) | Steam-Grafiken | S | je nach Auftrag | Phase 3 |
| **Domain + Hosting** (oder GitHub Pages) | Presskit, Impressum | S | Domain ca. 10–20 €/Jahr | Phase 3 |
| **Discord-Server** | Community, Bug-Berichte | S legt an, C strukturiert | frei | Phase 3 |
| **Markenregister** (DPMA, EUIPO) | Namensprüfung, ggf. Anmeldung | S | Prüfung frei; Anmeldung DPMA ab ca. 290 €, EU ab ca. 850 € | vor Steam-Seite |
| **Valve-Support** | Friend's-Pass-Freigabe klären | S | – | Phase 3/4 |
| **Steam Deck** | Leistungs- und Steuerungstest | S | eigenes oder geliehenes Gerät | Phase 4 |
| **Keymailer / Lurkit** (optional) | Streamer-Keys | S | Grundfunktionen frei | Phase 4 |
| **Sentry o. Ä.** (optional) | Absturzberichte | S entscheidet, C integriert | Freikontingent | Phase 4 |
| **Twitch-Entwickler-App** | Zuschauer-Voting im Streamer-Modus | S legt an, C integriert | frei | Phase 5 |
| **Übersetzer / Muttersprachler** (6 Sprachen) | Lokalisierung prüfen | S beauftragt, C liefert Dateien und Wortzahl | nach Wortzahl, offen | Phase 5 |
| **Publisher** (optional) | Finanzierung, Marketing, Konsolen | S (Gespräche, Vertrag mit Anwalt) | Umsatzbeteiligung | Entscheidung Ende Phase 3 |
| **Nintendo/Sony-Entwicklerprogramme, Porting-Partner** | Konsolen-Ports | S | offen | nach 1.0 |

---

## 12. Was Sebastian selbst tun muss: Übersicht

Kompakt, damit nichts zwischen den Phasen verloren geht.

**Sofort (Dezember 2026)**

1. Steamworks-Partnerkonto beantragen (1.20).
2. Godot .NET und .NET 8 lokal installieren (0.2), GitHub Actions aktivieren (0.4).
3. Setup-Skript von Claude in den Umgebungs-Einstellungen eintragen (0.3).
4. Testpartner mit zweitem Steam-Account für Prototyp Woche 3 finden (0.12).
5. RIGMAROLE und Co-Drive Chaos anspielen (0.11).
6. Gewerbe- und Steuerfragen anstoßen (1.21).

**Regelmäßig in jeder Phase**

- Pull Requests von Claude prüfen und mergen.
- Spielgefühl anspielen und konkrete Rückmeldung geben (Fahren, Treffer, Lesbarkeit).
- Go/No-Go am Phasenende entscheiden.

**Handarbeit, die nicht an Claude geht**

- Feinschliff jedes 3D-Modells (Voraussetzung für eine Steam-Seite ohne KI-Hinweis).
- 32-Farben-Palette, Pixel-Art, finale Texte, Musik-Auswahl.
- Clips, Trailer, Screenshots aufnehmen und schneiden.
- Alles in Steamworks: App-IDs, Store-Seite, Preise, Fragebögen, Einreichungen, Start.
- Verträge, Zahlungen, Kontakt zu Streamern, Presse, Übersetzern, Sprecherin, Publisher.

---

## 13. Offene Entscheidungen mit Frist

Aus GDD Kapitel 17.2, jeweils mit dem spätesten sinnvollen Zeitpunkt.

| # | Offener Punkt | Spätestens bis | Warum dann | Vorbereitung durch Claude |
| :--- | :--- | :--- | :--- | :--- |
| 1 | Konkurrenz anspielen (RIGMAROLE, Co-Drive Chaos) | Ende Phase 1 (Mitte Januar 2027) | Ergebnis fließt in den Clip-Test und die Store-Texte | Vergleichsraster als Notizvorlage |
| 2 | Setting-Test mit Standbildern ja/nein | Anfang Phase 2 | Test läuft nur im Clip-Test | Greybox-Standbilder |
| 3 | Steam-KI-Regeln: Reicht „KI-Blockout, Feinschliff von Hand“ ohne Hinweis? | Phase 3 Woche 2 | vor Einreichung der Store-Seite | Zusammenfassung der aktuellen Regeln |
| 4 | Chefin: selbst einsprechen oder Sprecherin | Phase 3 Woche 1 | Aufnahmen für Vertical Slice in Woche 4 | Skript mit allen Funksprüchen, Länge in Minuten |
| 5 | Eigenveröffentlichung oder Publisher | Ende Phase 3 | Pitch mit Vertical Slice am stärksten; Publisher müsste vor dem Next Fest an Bord sein | Pitch-Deck, Kennzahlen |
| 6 | Abschlussboss im EA (eigener Boss pro Biom oder Varianten) | Phase 5 Woche 1 | bestimmt den Aufwand der EA-Inhaltsphase | Aufwandsschätzung beider Varianten |
| 7 | Zeitpunkt Fahrschulwagen | Phase 5 | Freischalt-Bedingung und Balancing | Vorschlag mit Werten |
| 8 | Preis der Erweiterungen | vor 1.0 | erst relevant nach 1.0 | Vergleich ähnlicher Indie-DLCs |
| 9 | Schützen-Aufgaben der übrigen Fahrzeuge (GDD 17.2 Punkt 8) | beim Bau von Fahrzeug 2 | nur für Fahrzeug 2 entscheiden, Rest beim jeweiligen Bau | Vorschläge in GDD 4.2 |
| 10 | Zeitpunkt der Zusatzmodi Zombiemeister und Duell (GDD 17.2 Punkt 9) | vor Phase 5 | Review-Empfehlung: nach 1.0 | Aufwandsschätzung |
| 11 | **Juni- oder Oktober-Fest** | **25.04.2027** | Anmeldeschluss, nur eine Teilnahme pro Spiel | Entscheidungsvorlage bis ca. 15.04. |

Neue Entscheidungen werden in GDD 17.1 eingetragen und dieser Plan angepasst.

---

## 14. Arbeitsweise mit Claude Code

**Wie eine Aufgabe läuft**

1. Sebastian (oder dieser Plan) benennt die Aufgabe, z. B. „1.9 Magnet-Greifhaken“.
2. Claude arbeitet auf einem eigenen Branch, schreibt Code und Tests, lässt Build und Tests laufen und öffnet einen Pull Request mit Beschreibung und, wo sinnvoll, einem Video oder Screenshot aus dem headless Build.
3. Sebastian spielt den Build aus der CI an, gibt Rückmeldung oder merged.

**Was Claude selbst prüfen kann:** Kompilieren, Unit-Tests, headless Simulation, Performance-Zahlen im headless Lauf, Netzwerk-Tests mit simulierter Latenz zwischen zwei lokalen Instanzen, Format- und Überlaufprüfungen für Texte und Grafiken.

**Was Claude nicht prüfen kann:** Ob sich etwas gut anfühlt, ob es lesbar aussieht, echte Steam-Verbindungen zwischen zwei Accounts, Steam Deck auf echter Hardware, alles hinter einem Login.

**Zugänge, die Claude braucht**

| Zugang | Wofür | Hinweis |
| :--- | :--- | :--- |
| Schreibzugriff auf das Repo (vorhanden) | Branches, Pull Requests | – |
| Container mit Godot .NET, .NET SDK, FFmpeg | Bauen und Testen | Setup-Skript in Phase 0 |
| Remote Control auf Sebastians Rechner | Blockbench-MCP, Aseprite-CLI, Test mit echtem Steam-Client | nur während Sebastian es freigibt |
| Steam-Build-Account als GitHub-Secret | automatischer Upload | eigener Account mit minimalen Rechten, nie im Repo |

**Konventionen im Repo (Vorschlag)**

- `game/` Godot-Projekt, `game/data/` alle `.tres`-Daten, `sim/` Balancing-Bots, `tools/` Python- und Export-Skripte, `docs/` GDD, Plan, Berichte.
- Jede Plan-Aufgabe hat ein GitHub-Issue mit Nummer aus diesem Plan (z. B. „[1.9] Magnet-Greifhaken“). Claude kann die Issues für eine Phase auf Wunsch anlegen.
- Testberichte und Playtest-Auswertungen landen unter `docs/berichte/`.

---

## 15. Risiken für den Plan

| Risiko | Auswirkung | Gegenmaßnahme |
| :--- | :--- | :--- |
| Partnerkonto-Prüfung dauert lange | Steam-Seite verschiebt sich | jetzt beantragen; Prototyp nutzt App-ID 480 |
| Valve lässt den Friend's Pass in der geplanten Form nicht zu | Hauptweg für Mitspieler fällt weg | früh beim Support klären (4.2); Rückfall: Remote Play Together + Duo-Paket |
| Next-Fest-Frist verpasst | Demo-Effekt verpufft, EA verschiebt sich auf Oktober | Termin direkt nach App-ID prüfen (3.26), Demo-Umfang klein halten |
| Handarbeit an Modellen ist der Engpass (eine Person) | Vertical Slice und EA verzögern sich | Modellliste früh festlegen, Gegner-Varianten über Farbe und Skalierung, Feinschliff in festen Blöcken pro Woche |
| Godot .NET im Container nicht lauffähig | Claude kann nicht selbst testen | Phase 0 klärt das zuerst; Rückfall: CI-Builds in GitHub Actions |
| Steam-KI-Regeln ändern sich | KI-Hinweis nötig | Regeln vor jeder Store-Änderung neu prüfen; Herkunft der Assets im Repo dokumentieren |
| Übersetzungen kommen zu spät | EA-Start ohne alle Sprachen | Beauftragung in Phase 5 Woche 2; notfalls Start mit DE/EN und Nachlieferung |
| Go/No-Go fällt negativ aus | Plan ab dieser Phase hinfällig | bewusst eingeplant: Nachbessern max. 2 Wochen, dann neu entscheiden |
