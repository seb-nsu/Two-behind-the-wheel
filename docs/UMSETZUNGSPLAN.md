# Zwei am Steuer – Umsetzungsplan

**Stand:** 2. Dezember 2026, fortgeschrieben bis 10. Dezember 2026 (ohne Next Fest, Reihenfolge nach Abhängigkeiten statt Festterminen) · **Grundlage:** [GDD.md](GDD.md) (Gesamtstand inkl. Entscheidungen aus Kapitel 17.1)

Dieser Plan beschreibt den Weg vom ersten Code bis Version 1.0. Jede Aufgabe ist markiert, wer sie erledigt und was dafür von außen gebraucht wird. Seit 05.12.2026 gibt es **keine Festtermine** mehr: kein Next Fest, und der Early Access startet, wenn Sebastian das Spiel für fertig hält. Die Phasen stehen in der Reihenfolge ihrer Abhängigkeiten; „Ab wann“ heißt deshalb „wenn das Vorherige steht“, nicht ein Kalenderdatum.

---

## Inhalt

1. [Legende: Wer macht was?](#1-legende-wer-macht-was)
2. [Reihenfolge auf einen Blick](#2-reihenfolge-auf-einen-blick)
3. [Phase 0: Einrichtung](#3-phase-0-einrichtung)
4. [Phase 1: Prototyp (3 Wochen)](#4-phase-1-prototyp-3-wochen)
   - [Offene Pakete aus dem Review 12/2026](#offene-pakete-aus-dem-review-122026)
5. [Phase 2: Clip-Test (1 Woche)](#5-phase-2-clip-test-1-woche)
6. [Phase 3: Vertical Slice (6 Wochen)](#6-phase-3-vertical-slice-6-wochen)
7. [Phase 4: Demo und Friend's Pass (4 Wochen)](#7-phase-4-demo-und-friends-pass-4-wochen)
8. [Phase 5: Early-Access-Inhalt (6 Wochen)](#8-phase-5-early-access-inhalt-6-wochen)
9. [Phase 6: Early-Access-Start und Betrieb](#9-phase-6-early-access-start-und-betrieb)
10. [Phase 7: Version 1.0](#10-phase-7-version-10)
11. [Externe Systeme und Accounts: Übersicht](#11-externe-systeme-und-accounts-übersicht)
12. [Was Sebastian selbst tun muss: Übersicht](#12-was-sebastian-selbst-tun-muss-übersicht)
13. [Offene Entscheidungen und ihr spätester Zeitpunkt](#13-offene-entscheidungen-und-ihr-spätester-zeitpunkt)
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

## 2. Reihenfolge auf einen Blick

**Seit 05.12.2026 ohne Festtermine.** Sebastian hat das Steam Next Fest abgesagt; es ist mit allen Fristen (Anmeldeschluss, Presse-Vorschau, Demo-Prüfung) aus dem Plan gestrichen. Der Early Access hat kein festes Datum mehr: Er startet, wenn Sebastian das Spiel für fertig, ausgereift und gut hält. Der Plan ordnet deshalb nach Abhängigkeiten. Jede Phase nennt, was vorher stehen muss; die Dauern sind Schätzungen der Arbeit, keine Termine.

| Phase | Geschätzte Arbeit | Startet, wenn | Stand 10.12.2026 | Meilenstein | Go/No-Go-Frage |
| :--- | :--- | :--- | :--- | :--- | :--- |
| 0 Einrichtung | 1 Woche | – | **erledigt** 02.12.2026 | M0: Projekt baut in CI, Werkzeuge laufen | Läuft die Pipeline Claude → Repo → Build? |
| 1 Prototyp | 3 Wochen | M0 | Code **fertig**; offen sind Steam-Test (1.18) und Duo-Tests (1.19) | M1: spielbarer Online-Koop-Prototyp | Ist Fahren plus Schießen zu zweit lustig? |
| 2 Clip-Test | 1 Woche | M1 und Eiswagen mit Textur (S-09) | offen; Replay-Export für Clips gebaut (5.8), Eiswagen hat Pixeltexturen per Skript (09.12.) | M2: 5 Clips veröffentlicht, ausgewertet | Reagieren Menschen auf den Hook? |
| 3 Vertical Slice | 6 Wochen | M1; Steam-Seite zusätzlich App-ID (S-01) | alle reinen Code-Aufgaben vorgezogen und **fertig**; Blockbench-Modelle und Pixeltexturen für alle Wagen, Gegner und Bosse per Skript (bis 09.12.); offen: Handfeinschliff, Musik, Funk, Balancing, Steam-Seite | M3: ein Biom final, Steam-Seite online | Hält der finale Look, wachsen Wunschlisten? |
| 4 Demo und Friend's Pass | 4 Wochen | M3 und öffentliche Store-Seite; Friend's Pass nach der Valve-Antwort (S-02) | offen | M4: Demo und Friend's Pass freigegeben | Spielzeit über 30 min, Wunschlisten-Sprung zum Demo-Start? |
| 5 EA-Inhalt | 6 Wochen und mehr | Greybox-Teile ab M1, Modelle nach der Zeitmessung aus S-09, der Rest nach M3; **läuft parallel zu Phase 4** | weit vorgezogen (07.–09.12.): 5 Biome, 6 Wagen, Abschlussboss je Biom, Meta, Bestenliste lokal, Replay, 7 Sprachen als Entwurf; offen: Steam-Anbindung (5.6, 5.7), Sprachprüfung (5.11), Funk (5.12), EA-Test (5.14) | M5: EA-Reife erreicht (Liste in Abschnitt 8) | Ist der EA-Umfang fertig, stabil und gut? |
| 6 EA-Start | laufend | M5 und Sebastians Entscheidung | – | M6: Early Access live | über 85 % positive Reviews in Woche 1? |
| 7 Version 1.0 | Richtwert 4–6 Monate nach EA-Start | M6 | – | M7: 1.0 live | Inhalt komplett, Reviews stabil? |

```mermaid
flowchart LR
    M0["M0 Einrichtung (erledigt)"] --> P1["Prototyp-Code (erledigt)"]
    P1 --> T["Steam-Test S-03 und Duo-Tests S-05"] --> M1{"M1 Go/No-Go"}
    M1 --> S09["Eiswagen mit Textur, Zeitmessung S-09"] --> M2["M2 Clip-Test"]
    M1 --> VS["Vertical Slice"] --> M3{"M3"}
    M1 --> GB["Greybox: Fahrzeug 2, Biom 2"]
    S01["Partnerkonto S-01"] --> APP["App-ID"] --> STORE["Steam-Seite 'Demnächst'"]
    S01 --> S02["Friend's Pass bei Valve S-02"]
    M3 --> DEMO["M4 Demo und Friend's Pass"]
    STORE --> DEMO
    S02 --> DEMO
    M3 --> EA["EA-Inhalt"]
    GB --> EA
    S09 --> EA
    EA --> M5{"M5 EA-Reife"}
    M5 --> START["Sebastian entscheidet: EA-Start M6"]
    STORE --> START
    START --> M7["M7 Version 1.0"]
```

**Was früher kommen kann (geprüft 05.12.2026).** Neue Fahrzeuge und Biome standen bisher erst in Phase 5, nach der Demo. Das hing an der Fest-Frist: Die Demo musste zuerst fertig sein. Ohne Frist gilt:

- **Phase 5 läuft parallel zu Phase 4** und beginnt direkt nach M3. Die Demo ist kein Tor mehr vor dem EA-Inhalt.
- **Ab M1 (nach dem Go) als Greybox, ohne Handarbeit:** Fahrzeug 2 (Rasenmäher-Traktor, gehört zum Vertical Slice, Aufgabe 3.3) mit eigenem Schussfeld und eigener Schützen-Aufgabe, dazu Biom 2 (Campingplatz) als Greybox-Layout (Teil von 5.2). Beides prüft früh, ob Fahrzeug-Daten, Schussfeld, Schützen-Aufgabe und Biom-Wechsel ohne Sonderfälle funktionieren. Für Fahrzeug 2 braucht es dann die Entscheidung zu GDD 17.2 Punkt 8.
- **Nicht vor M1:** Die Duo-Tests können Schützen-Aufgaben oder das Rammen ändern, und das wirkt auf jedes neue Fahrzeug. Das ist eine Empfehlung, keine Sperre; Sebastian entscheidet, wann gebaut wird.
- **Weiter spät:** Modelle und Texturen der neuen Inhalte (Handarbeit ist der Engpass, erst nach der Zeitmessung aus S-09), Übersetzungen, Sprachaufnahmen.

**Vorlauf bei Steam, der weiter gilt** (Steamworks, geprüft 04.12.2026): 21 Tage Wartezeit zwischen App-Gebühr und Veröffentlichung, Steuerprüfung bis zu 30 Tage, Store-Seite 7 Werktage vor dem Wunschtermin zur Prüfung einreichen, „Demnächst“-Seite mindestens 2 Wochen vor dem Start. Das betrifft jetzt nur noch Steam-Seite, Demo und EA-Start. Details in `docs/RECHERCHE-STEAM.md`; die Next-Fest-Termine stehen dort nur noch als Archiv.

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
| 0.12 | Zweiten Steam-Account bzw. zweiten PC für P2P-Tests klären | **S** | Ein Testpartner mit eigenem Steam-Account oder zweiter Rechner mit zweitem Account | vor dem Steam-Test (1.18), offen als S-04 |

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
| 1.1 | Fahrzeug-Controller: Arcade-Drift, Drift-Turbo (1,5 s → 2 s Schub), Bremsen, Rammen | **C** | – | erledigt 03.12.2026 |
| 1.2 | `KoopCameraRig` nach GDD Anhang B, F1-Umschalter −52°/−70° | **C** | – | erledigt 03.12.2026 |
| 1.3 | 3-Stufen-Kollision mit Greybox-Props, Anker-Poller, Katapult-Rampen an der Arenagrenze | **C** | – | erledigt 03.12.2026 |
| 1.4 | Dachsprung-Dodge (lokal, zwei Eingabegeräte): Anfrage, Bestätigung, 0,8 s Sprung, Druckwelle, 12 s Abklingzeit | **C** | – | erledigt 03.12.2026 |
| 1.5 | Input-Schicht: zwei Gamepads oder Gamepad + M/T, neutrale `PlayerInputPacket`s schon lokal | **C** | – | erledigt 03.12.2026 |
| 1.6 | **Fahrgefühl anspielen und Werte nachjustieren** (Haftung, Drift-Winkel, Kamera-Abstand) | **S** | Gamepad, 30–60 min pro Iteration; Rückmeldung als Liste „zu träge / zu rutschig …“ | erledigt 03.12.2026 |

### Woche 2: Gegner, Waffen, Greifhaken

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 1.7 | Gegner-Array (Structs), Spatial Hash Grid 4 × 4 m, `MultiMeshInstance3D`, 300 Kapsel-Gegner | **C** | – | erledigt 03.12.2026 |
| 1.8 | Softeis-Werfer (zielbar), Waffelrad, Streuselkanone; Projektil-Pool (600) | **C** | – | erledigt 03.12.2026 |
| 1.9 | Magnet-Greifhaken: Ziehen, Schleudern, Stoßstangen-Bombe, Anker-Schwung, XP-Staubsauger | **C** | – | erledigt 03.12.2026 |
| 1.10 | XP- und Treibstoff-Drops, Reserve-Stottern, Gummiband-Schutz | **C** | – | erledigt 03.12.2026 |
| 1.11 | Performance-Messung: 300 Gegner, 60 FPS, Profiler-Bericht im PR | **C** | Ein Messlauf auf Sebastians Rechner oder Steam Deck (**S**), falls vorhanden | erledigt 03.12.2026 (60 FPS bei 300 Gegnern auf Sebastians Rechner) |
| 1.12 | **Kampfgefühl anspielen** (Treffer-Feedback, Greifhaken-Soft-Lock) | **S** | wie 1.6 | erledigt 03.12.2026 |

### Woche 3: Netzwerk und Karten

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 1.13 | Steamworks-Anbindung in C# (Steamworks.NET oder Facepunch.Steamworks), Lobby, Einladung, Networking Sockets über Relay | **C + E** | Steamworks SDK (Download nach Login auf partner.steamgames.com, **S** stellt es bereit oder Claude nutzt die NuGet-Pakete), Test-App-ID 480 | erledigt 03.12.2026 |
| 1.14 | Host-autoritative Simulation, Peer-zu-Rolle-Zuordnung, Client-Side Prediction, 150 ms Rewind-Toleranz | **C** | – | erledigt 03.12.2026 |
| 1.15 | Netzwerk-Simulation mit künstlicher Latenz (50/100/200 ms) als automatischer Test | **C** | – | erledigt 03.12.2026 |
| 1.16 | Kartenwahl: 6 s Bullet-Time, Teamgeist-Bonus, Kapitäns-Token, Veto; 6 Kompromiss- und 2 Sonderkarten als `.tres` | **C** | – | erledigt 03.12.2026 |
| 1.17 | 15-Minuten-Timer, Lieferstopp-Zone (Platzhalter), Platzhalter-SFX, DE/EN-Texte | **C** | – | erledigt 03.12.2026 |
| 1.18 | **Echter Online-Test über zwei Steam-Accounts**, möglichst große Entfernung | **S + E** | Testpartner mit Steam-Account, beide im Steam-Client eingeloggt | sobald ein Testpartner da ist (S-04); Netz-Messung steht (C-04) |
| 1.19 | **Playtest mit 5 externen Duos** | **S + E** | 10 Personen (5 Duos), die nicht am Projekt beteiligt sind; Build per Steam-Testzugang oder Download-Link; Fragebogen (Entwurf **C**) | sobald zehn Testpersonen da sind (S-04); Fragebogen steht (C-03) |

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

Am 04.12.2026 in die nächste Phase übernommen (Entscheidung Sebastian), am 05.12.2026 ohne Festtermine nach Abhängigkeiten neu geordnet. Details zu jedem Paket: [review/ARBEITSPAKETE-CLAUDE.md](review/ARBEITSPAKETE-CLAUDE.md) und [review/ARBEITSPAKETE-SEBASTIAN.md](review/ARBEITSPAKETE-SEBASTIAN.md), Hintergrund im [Review](review/REVIEW-2026-12.md). Empfehlung aus dem Review: neue Mechaniken eher nach den fünf Duo-Tests (S-05). Keine Sperre; Sebastian entscheidet, wann weitergebaut wird.

**Reihenfolge der offenen Pakete**

| Stufe | Sebastian | Claude | Ergebnis |
| :--- | :--- | :--- | :--- |
| **A Jetzt, ohne Wartezeit** | S-00 restliche Fragen, S-01 Partnerkonto und Formalien, S-04 Testpersonen, S-07 Konkurrenz, S-09 Eiswagen-Textur mit Stoppuhr | C-22 KI-Text für Steam (Musik-Offenlegung steht), bei Bedarf Greybox-Vorarbeit für Fahrzeug 2 | Formalien laufen, Tests sind vorbereitet |
| **B Tests** | S-03 Steam-Test (nach S-04), S-05 fünf Duos (nach S-04), S-06 wöchentlich anspielen | C-27 Auswertung | **M1 Go/No-Go** |
| **C Nach dem Go** | S-14 Clip-Test (nach S-09), S-10 Modelle (nach der Zeitmessung aus S-09), S-12 Funksprüche | C-28 Rammen-Balance, C-16 Snapshot (nach S-03), C-21 Umfang eintragen (nach Fragen 5 und 8), Greybox Fahrzeug 2 und Biom 2 | M2, Vertical Slice |
| **D Mit dem Partnerkonto** | S-02 Friend's Pass bei Valve, S-13 Steam-Seite, S-16 Erfolgsziel | C-25 Upload-Skript und Absturzberichte, eigene App-ID in die Konfiguration (C-14 hat das vorbereitet) | Steam-Seite „Demnächst“, **M3** |
| **E Vor Demo und EA** | S-15 Steam-Deck-Messung | C-24 Godot 4.8 (sobald vollständig erschienen), C-30 Rest (Benchmark-Schwelle, Mobile-Renderer, nach S-15) | M4, EA-Reife |
| **Ohne feste Stufe** | Frage 12 (Sicherung) | C-26 Sicherung der Spiele-Basis, C-31 alte Ordner (beide nach Frage 12) | Sicherung vor weiteren Modellen |

**Erledigt bis 05.12.2026:** C-01 bis C-08, C-09 bis C-15, C-22, C-17, C-18, C-20, C-23, C-32 bis C-37, Teile von C-19 (Eiswagen-Blockout im Spiel, gefällt Sebastian als Grafik) und C-30 (Testabdeckung in der CI). C-06 ist seit 05.12. vollständig: Hauptmenü, Neustart über `Game.tscn` ohne Szenen-Neuladen und ausgelagerte Testskripte (`game/src/Testing/`, `tools/spieltests.sh`). Bei Sebastian: S-08 (Palette mit 32 Farben bestätigt), S-11 (Musikrichtung mit ACE-Step gut), S-17 (Freigaben), Solo-Entscheidung ([SOLO-PRUEFUNG.md](SOLO-PRUEFUNG.md)). Herkunft: [Bot-Test-Bericht](review/BOT-TEST.md) und [Codex-Prüfung](review/CODEX-REVIEW-PRUEFUNG.md).

**Gestrichen am 05.12.2026** (kein Next Fest): C-29 Entscheidungsvorlage Juni oder Oktober, S-18 Entscheidungstag 25.04.2027.

**Stand 10.12.2026:** Seit dem 05.12. ist viel Inhalt aus Phase 5 bis 7 vorgezogen worden (Biome 2 bis 5, sechs Wagen mit Fuhrpark, Abschlussboss je Biom, Rennen mit sechs Strecken, Zombiemeister und Duell lokal, Bestenliste lokal, Replay-Taste, sieben Sprachen als Entwurf, Grafik mit Pixeltexturen und Flow-Field). C-38 ist erledigt, C-19 bis auf die Stoppuhr-Messung aus S-09. **C-21** (EA auf 2 Biome und 2 Fahrzeuge kürzen) ist durch diesen Stand faktisch überholt; ob der EA-Umfang so bleibt, entscheidet Sebastian (Fragen 5 und 8). Weiter offen bei Claude ohne Wartezeit: Stabilitätsrunde (5.15), Texte-Check für Rennen und Duell (Rest 5.9), Schwierigkeitsstufen (7.3), Finalboss „Der Kunde“ (7.2), Steam-Vorarbeit ohne Konto (3.21, 3.22, 3.23, 3.28, 4.1, 4.10), Musik-Rest (3.14). C-24 wartet weiter: Godot 4.8 stand am 10.12.2026 beim Release Candidate 2.

---

## 5. Phase 2: Clip-Test (1 Woche)

**Ziel:** Prüfen, ob der Hook ohne Erklärung wirkt.

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 2.1 | Replay-Puffer und Export als 1080 × 1920 MP4 (Vorstufe des späteren Replay-Features), oder Aufnahme per OBS | **C** (Replay) / **S + E** (OBS) | FFmpeg; alternativ OBS Studio (kostenlos) | **C-Teil erledigt 08.12.2026** mit der Replay-Taste (5.8: 15 s, hoch und quer, MP4) |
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
| 3.1 | PS1-Render-Pipeline: 960 × 540 intern, Nearest-Upscaling, Vertex-Snapping, Affine-Texturen, Dither-Transparenz | **C** | – | erledigt 04.12.2026 |
| 3.2 | **32-Farben-Master-Palette festlegen** | **S** | Aseprite | erledigt 04.12.2026 (`docs/art/two-palette-32.*`) |
| 3.3 | Fahrzeug-Blockouts Eiswagen und Rasenmäher-Traktor in Blockbench, gruppiert (`chassis`, `wheel_fl`, `turret_mount`), Export `.glb` | **C + E** | Blockbench mit MCP-Plugin auf Sebastians Rechner, Remote-Control-Sitzung | Eiswagen erledigt 05.12.2026 (Gruppen `karosserie`, `raeder`, `tuete`; im Spiel, Ablauf in [WERKZEUGE.md](WERKZEUGE.md)); Rasenmäher-Traktor erledigt 07.12.2026 (mit Müllwagen und Limousine, danach Pizza-Roller, Feuerwehr, Fahrschulwagen) |
| 3.4 | **Feinschliff jedes Modells von Hand** (Pflicht aus Stilgründen; der KI-Hinweis kommt wegen der Musik ohnehin, [KI-OFFENLEGUNG.md](KI-OFFENLEGUNG.md)) | **S** | Blockbench, ca. 0,5–1 Tag pro Fahrzeug, 0,5 Tag pro Gegner | Woche 2–5 |
| 3.5 | Gegner-Blockouts: Möwe, Strandkrabbe, Gartenzwerg, Quallen-Pfütze, Sonnencreme-Spucker, Klammer-Kraken | **C + E** | wie 3.3 | 05.12.2026 erledigt für Zwerg, Böller-Zwerg, Möwe, Strandkrabbe, Spucker, Rettungsschwimmer, Maulwurf und Erdhügel (`tools/blockbench/gegner_blockouts.py`, Quellen in `art/blockbench/`, im Spiel per MultiMesh); Quallen-Pfütze und Klammer-Krake am 07.12.2026 erledigt (Modelle `gegner_qualle`, `gegner_krake`) |
| 3.6 | **Texturen 64 × 64 / 128 × 128, Effekt-Loops, UI-Pixel-Art** | **S** (Pixel-Art) + **C** (Batch-Export, Atlas, Import) | Aseprite + CLI | Woche 2–5. **C-Teil erledigt 09.12.2026:** Pixeltexturen (Atlas je Modell, 16 px/m, nur Palettenfarben) für alle Wagen, Gegner und Bosse per `tools/blockbench/pixeltexturen.py`, Boden- und Himmelsmuster je Biom (PR 52). Offen: Nachmalen von Hand (**S**), UI-Pixel-Art |
| 3.7 | Prozedurale Animation: Federphysik für Body Roll, Hoppel-Shader, Squash & Stretch | **C** | – | erledigt 03./04.12.2026 |
| 3.8 | Strandpromenade: Arena 350 × 350 m, Sonnenschirme, Sonnencreme-Fässer, Sandburgen | **C** (Layout, Logik) + **S** (Abnahme Lesbarkeit) | – | Layout und Logik erledigt 04.12.2026; Abnahme der Lesbarkeit offen |
| 3.9 | Alle Kartentypen: Standard, Kompromiss, Duo-Synergie, Chaotische Sonderkarten; Evolutionen Flammenwaffel und Hirnfrost-Kanone | **C** | – | erledigt 03./04.12.2026 |
| 3.10 | Boss Riesen-Strandkorb-Krabbe inkl. Evolutions-Kiste | **C** | – | erledigt 03./04.12.2026 |
| 3.11 | Lieferstopp final, Ordnungsamt-Inspektor, Zusatzaufträge der Chefin, Blame-Tracker | **C** | – | erledigt 03./04.12.2026; Final-Sprint mit Schlussbestellung beim Kunden, Nachspielzeit und Schlusswertung am 07.12.2026 ([PROTOTYP.md](PROTOTYP.md), GDD 11.2) |
| 3.12 | Diegetisches Onboarding im Hof | **C** | – | erledigt 03./04.12.2026 |
| 3.13 | Retro-SFX per Python-Skript, Funkfilter-Kette per FFmpeg | **C** | – | erledigt 03./04.12.2026 |
| 3.14 | **Musik** (Surf-Rock, Schlager-Parodie) | **S** (Erzeugen, Auswahl, Schnitt) + **C** (Godot-Einbindung, Beat-Takt) | Plan mit Trackliste und Prompts: [MUSIKLISTE.md](MUSIKLISTE.md). Lokal mit ACE-Step 1.5 (MIT-Lizenz), final verwendet und im Steam-Formular offengelegt (entschieden 04.12.2026) | Demo-Paket (13 Tracks) bis zum Demo-Start. ACE-Step läuft seit 05.12.2026, drei Proben in [musik_log.csv](musik_log.csv). **C-Teil erledigt 05.12.2026:** Musik-Spieler in `Game`, Übergänge im Takt (Stufen, Lieferstopp, Boss, Ende), Takt-Sync für Töne und Effekte, Lautstärke im Menü, Proben als Platzhalter ([PROTOTYP.md](PROTOTYP.md)). **C-Rest erledigt 10.12.2026:** Gefahr-Lautstärke, Funk-Ducking, Lautsprecher-Schockwelle im Takt; Demo-Paket per ACE-Step lokal erzeugt, Auswahl durch Sebastian offen |
| 3.15 | Chefin-Funksprüche: Texte entwerfen (**C**), finale Texte (**S**), Aufnahme (**S** oder Sprecherin, offener Punkt 17.2/4) | **C + S + E** | Für Vertical Slice reichen ca. 20 Sätze DE; Mikrofon oder Sprecherin über Casting-Plattform | Entscheidung Woche 1, Aufnahme Woche 4. **10.12.2026:** 113 deutsche Aufnahmen per Fish Audio drama-3 (Stimme aus Voice Design, ersetzt die Sprecherin vorerst), Funkfilter, im Spiel eingebunden |
| 3.16 | Headless-Balancing-Simulation (`--simulate=5000`), Ramm- und Artillerie-Bot, Telemetrie-CSV, Bericht | **C** | – | erledigt 03./04.12.2026 |
| 3.17 | **Balancing-Entscheidungen** anhand des Berichts | **S** | – | Woche 5 |
| 3.18 | Zweites Prototyp-Playtest mit neuen Duos | **S + E** | 3–5 neue Duos | Woche 6 |

### Steam-Seite

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 3.19 | **App-ID anlegen** (Hauptspiel) | **S + E** | freigeschaltetes Partnerkonto (1.20), 100 $ App-Credit | sobald das Partnerkonto freigeschaltet ist (1.20, S-01) |
| 3.20 | **Steam-KI-Regeln prüfen** und Offenlegungs-Fragebogen ausfüllen (offener Punkt 17.2/3) | **S** (Ton bestätigen, Fragebogen absenden) + **C** (Regeln und Texte) | Zugriff auf Steamworks-Dokumentation | Texte und Regel-Zusammenfassung erledigt 05.12.2026 ([KI-OFFENLEGUNG.md](KI-OFFENLEGUNG.md), C-22); Absenden mit S-13 |
| 3.21 | Store-Texte DE/EN (Kurz- und Langbeschreibung, Tags inkl. „Bullet Heaven“, Koop-Kennzeichnung) | **C** (Entwurf) + **S** (final) | – | Entwurf erledigt 10.12.2026 ([steam/STORE-TEXTE.md](steam/STORE-TEXTE.md), mit EA-Fragen, Tags, Sprachen, Systemanforderungen und Inhaltsfragebogen als Vorlage für 3.24); Endfassung S |
| 3.22 | Capsule-Grafiken (Header, Small, Main, Vertical, Library Hero, Logo) in den von Steam verlangten Formaten | **S** oder **E** | Grafik-Programm oder Capsule-Künstler (bezahlt); Claude liefert Maßtabelle und Prüfskript für Formate (**C**) | C-Teil erledigt 10.12.2026: [steam/CAPSULES.md](steam/CAPSULES.md), `tools/steam-bilder.sh/.ps1` |
| 3.23 | Screenshots (mind. 5) und Trailer (30–60 s, Hook in den ersten Sekunden) | **S** (Aufnahme, Schnitt) + **C** (Kamerafahrten/Debug-Modus für schöne Aufnahmen, Drehbuch) | OBS, Schnittprogramm | C-Teil erledigt 10.12.2026: Fotomodus (P) mit sechs Kamerafahrten, Zeitlupe und Fotos in 1920 × 1080, Screenshot-Serie `--foto-bilder`, Drehbuch in [steam/TRAILER.md](steam/TRAILER.md) |
| 3.24 | Inhaltsfragebogen (Altersfreigabe-Angaben), Systemanforderungen, Sprachen | **S** (Ausfüllen) + **C** (Vorlage) | Steamworks | Woche 5 |
| 3.25 | **Store-Seite zur Prüfung einreichen und als „Demnächst“ veröffentlichen** | **S + E** | Valve-Prüfung (7 Werktage einplanen) | sobald App-ID, Capsules und Screenshots stehen; je früher, desto länger sammeln sich Wunschlisten |
| 3.26 | ~~Next-Fest-Termin prüfen und anmelden~~ **gestrichen 05.12.2026** (kein Next Fest). Andere Steam-Aktionen (z. B. Themen-Festivals) bei Bedarf einzeln prüfen | – | – | – |
| 3.27 | Discord-Server einrichten (Regeln, Kanäle, Bug-Report-Vorlage) | **S + E** (Server anlegen) + **C** (Struktur, Texte, Vorlagen) | Discord-Account | Woche 6 |
| 3.28 | Presskit-Seite (Fakten, Screenshots, Logo, Kontakt) | **C** (statische Seite im Repo) + **S** (Hosting, Impressum) | z. B. GitHub Pages oder eigene Domain; deutsches Impressum nötig | C-Teil erledigt 10.12.2026: `presskit/` (DE/EN, Platzhalter markiert) |

**Abnahme M3 (Go/No-Go)**

- Ein Biom, zwei Fahrzeuge, alle vier Kartentypen, ein Boss, finaler Look, keine Platzhalter-Grafik mehr im Slice.
- Steam-Seite ist live („Demnächst“), Wunschlisten wachsen ohne bezahlte Werbung.
- Bot-Simulation läuft automatisch in CI und meldet Ausreißer.

**Ebenfalls ab M1 möglich (vorgezogen aus Phase 5, siehe Abschnitt 2):** Fahrzeug 2 und Biom 2 als Greybox.

**Entscheidung zu Ende Phase 3 (S):** Eigenveröffentlichung oder Publisher (offener Punkt 17.2/5). Ein Publisher-Pitch ist mit Vertical Slice, Trailer und Wunschlistenzahl am stärksten. Claude kann Pitch-Deck und Kennzahlen-Übersicht vorbereiten (**C**), Gespräche und Vertrag sind **S** (bei Vertrag: Anwalt, **E**).

---

## 7. Phase 4: Demo und Friend's Pass (4 Wochen)

**Ziel:** Kostenlose Demo (ein Biom, ein Fahrzeug) und Friend's Pass. **Startet nach M3**, sobald die Store-Seite öffentlich ist; der Friend's Pass hängt an der Antwort von Valve (S-02). Ein Next Fest gibt es nicht (abgesagt 05.12.2026): Den Demo-Start legt Sebastian selbst fest, wenn die Demo hält, was der Early Access verspricht (Demo-Regel, GDD 14). Die Demo bringt Wunschlisten und Rückmeldungen und testet den Friend's Pass vor dem EA-Start. Phase 5 läuft parallel.

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 4.1 | Build-Varianten: Vollversion, Demo, Friend's Pass aus einem Code-Stand (Feature-Flags, getrennte Export-Presets) | **C** | – | erledigt 10.12.2026: Feature-Tags `demo`/`friendspass` in eigenen Export-Presets, Regeln in `core/Release/BuildVariant.cs`, Test `--varianten-test`. Besitzprüfung des Friend's Pass folgt mit 4.3 |
| 4.2 | **Friend's-Pass-Konzept bei Valve klären:** ob als Demo-App mit Lobby-Beitritt zulässig ist und wie die Besitzprüfung des Hosts laufen soll | **S + E** | Anfrage über den Steamworks-Support; frühzeitig, da Freigabe nicht sicher ist | sobald das Partnerkonto steht (S-02), also deutlich vor Phase 4 |
| 4.3 | Friend's-Pass-Logik: nur Lobby-Beitritt bei Host mit Vollversion, kein Hosten, kein eigener Meta-Fortschritt | **C** | Ergebnis aus 4.2 | Woche 1–2 |
| 4.4 | **Demo-App-ID und ggf. Friend's-Pass-App-ID anlegen** | **S + E** | Steamworks (Demos haben keine eigene App-Credit-Gebühr) | Woche 1 |
| 4.5 | Remote Play Together testen | **S + C** | Steam-Client, zwei Accounts; Claude prüft Eingabe-Zuordnung im Code | Woche 2 |
| 4.6 | SteamPipe-Upload automatisieren (`steamcmd`, `app_build`-Skripte, Depots für Windows/Linux) | **C + S** | Claude schreibt Skripte und CI-Job; **Sebastian legt einen eigenen Build-Account mit eingeschränkten Rechten an und hinterlegt die Zugangsdaten als GitHub-Secret** (Steam Guard beachten) | Woche 2 |
| 4.7 | Steam Deck: Steuerung, Lesbarkeit, 60 FPS, Linux-Build | **C** (Optimierung) + **S + E** (Test auf echtem Gerät) | Steam Deck (eigenes oder geliehenes); die Verifizierung selbst macht Valve nach Einreichung | Woche 2–3 |
| 4.8 | Absturzberichte und Telemetrie (nur anonym, Opt-in) | **C** | Entscheidung **S**, ob ein externer Dienst (z. B. Sentry) genutzt wird; Datenschutzerklärung | Woche 2 |
| 4.9 | Datenschutzerklärung und Impressum (DSGVO), falls Telemetrie oder Website | **S + E** | Generator oder Anwalt | Woche 2 |
| 4.10 | Demo-Feinschliff: Ende-Bildschirm mit Wunschlisten-Hinweis, Duo-Karte zum Teilen | **C** | – | erledigt 10.12.2026 (Enter/X öffnet die Store-Seite im Overlay oder Browser, B/LB speichert die Duo-Karte); App-ID der Vollversion fehlt noch in `core/Release/StoreLinks.cs` (S-01) |
| 4.11 | **Demo-Builds zur Prüfung einreichen** | **S + E** | Valve-Prüfung (mehrere Werktage) | wenn Sebastian die Demo freigibt |
| 4.12 | Streamer- und Presse-Liste (Koop- und Survivors-Kanäle), Anschreiben-Vorlagen DE/EN | **C** (Liste aus öffentlichen Quellen, Vorlagen) + **S** (Versand, Kontakt) | ggf. Keymailer oder Lurkit für Keys | ab Woche 3, Versand 2–3 Wochen vor Demo-Start bzw. EA-Start |
| 4.13 | **Demo-Start begleiten** (ersetzt „Next Fest durchführen“, gestrichen 05.12.2026): Discord betreuen, Feedback sammeln, optional Livestream auf der Store-Seite | **S** + **C** (Auswertung) | Zeit in der ersten Woche nach dem Demo-Start | Demo-Start |

**Abnahme M4**

- Demo und Friend's Pass sind von Valve freigegeben und funktionieren zusammen mit der Vollversion.
- Mittlere Spielzeit der Demo über 30 Minuten, deutlicher Wunschlisten-Sprung zum Demo-Start.

---

## 8. Phase 5: Early-Access-Inhalt (6 Wochen)

**Ziel:** Biome 1–3, vier Fahrzeuge, Meta-Fortschritt, Solo-Doppelsteuerung, sieben Sprachen (Umfang laut GDD 14; die Review-Empfehlung für einen kleineren EA-Umfang ist Frage 5 bei Sebastian).

**Reihenfolge (neu 05.12.2026):** Phase 5 wartet nicht mehr auf die Demo. Sie beginnt nach M3 und läuft parallel zu Phase 4. Greybox-Arbeit ohne Handarbeit (Layout von Biom 2 in 5.2, Fahrzeuge als Greybox in 5.4) darf schon nach M1 beginnen. Modelle und Texturen folgen erst, wenn die Zeitmessung aus S-09 zeigt, wie viel Handarbeit pro Modell nötig ist. „Woche“ zählt ab Beginn der jeweiligen Aufgabe.

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 5.1 | **Entscheidung Abschlussboss im EA** (eigener Boss pro Biom oder stärkere Varianten, offener Punkt 17.2/7). **Erledigt 07.12.2026:** Sebastian will je Biom einen eigenen Boss mit Spezialangriffen | **S** | Claude liefert Aufwandsschätzung beider Varianten (**C**) | Woche 1 |
| 5.2 | Biom 2 Campingplatz und Biom 3 Kleingartenkolonie: Layout, Props, Gegnermix | **C** + **S** (Feinschliff Modelle, Texturen) | Blockbench, Aseprite | Woche 1–4. **Campingplatz als Greybox vorgezogen (05.12.2026, C-38):** Gassen-Layout, Gasflaschen-Kette, Dixi-Klo-Stinkwolke, ausgebrannte Wohnwagen, eigener Gegnermix, im Menü wählbar ([PROTOTYP.md](PROTOTYP.md)). Campingplatz überarbeitet mit Modellen (07.12.2026). **Biom 3 Kleingartenkolonie gebaut (07.12.2026):** Ringweg, Heckenlabyrinth mit eigenen Abkürzungen, Beete, Teich, Gartenzwerg-Statuen, Düngersäcke, Rasensprenger/Hydranten, eigener Gegnermix, 15 Modelle, öffnet nach 8 Lieferstopps. Eigene Abschlussbosse seit 08.12.2026 (5.3), Pixeltexturen seit 09.12.2026. Offen: Handfeinschliff (**S**) |
| 5.3 | Boss König der Möwen + EA-Abschlussbosse nach 5.1. **Gebaut 08.12.2026:** König der Möwen, Grillkönig, Zwergenkönig, Hafenkrake, Vulki (GDD 10.3), Spieltest `--boss-test` | **C** | – | Woche 2–4 |
| 5.4 | Fahrzeuge Müllwagen und Hochzeitslimousine (Blockout **C**, Feinschliff **S**), Sonderfähigkeiten | **C + S** | Blockbench | Woche 1–3. **Gebaut (07.12.2026):** Müllwagen, Rasenmäher-Traktor und Hochzeitslimousine spielbar, je mit Schützen-Aufgabe, Sonderwaffe und Blockbench-Blockout ([PROTOTYP.md](PROTOTYP.md)). Freischaltung per Trinkgeld erledigt 08.12.2026 (Fuhrpark, 6.9). Offen: Feinschliff der Modelle (**S**), Trophäen-Positionen je Wagen |
| 5.5 | Meta-Fortschritt: Firmenzentrale, Werkstatt, Kartenpool, Biom-Freischaltung, Duo-Statistik als Bild | **C** | – | Woche 2–4. **Erste Stufe gebaut (07.12.2026):** Trinkgeld-Konto, Werkstatt (4 Verbesserungen × 3 Stufen), Rundenzähler und Trophäen-Vitrine im Hauptmenü (GDD 11.4). **Zweite Stufe gebaut (07.12.2026):** Kartenpool (Freischalten, Sperrliste), Campingplatz ab 3 Lieferstopps, Duo-Statistik je Spieler als PNG. Damit ist 5.5 bis auf weitere Biome und Fahrzeuge (kommen mit 5.2/5.4) erledigt |
| 5.6 | Steam-Cloud-Speicherstände, Steam-Errungenschaften (inkl. Icons **S**) | **C + S** | Steamworks-Konfiguration durch **S** | Woche 3 |
| 5.7 | Solo-Doppelsteuerung mit Auto-Gas und eigener Bestenliste (Steam Leaderboard) | **C** | Leaderboard in Steamworks anlegen (**S**) | Woche 3. **Lokal gebaut (08.12.2026):** zehn Tafeln (Solo/Duo je Biom, zehn Plätze), Seite in der Firmenzentrale, Platz auf dem Endbildschirm; Auto-Gas mit Lupf-Zone am linken Trigger. Offen: Steam-Anschluss, sobald Steamworks eingerichtet ist (Anleitung [BESTENLISTE.md](BESTENLISTE.md)) |
| 5.8 | Replay-Taste (15 s, Hochformat) final, Streamer-Modus (**gebaut 08.12.2026**: Clips hoch und quer, MP4 mit FFmpeg, Streamer-Modus ohne Konten; Twitch-Voting offen) | **C** | Twitch-Chat-Voting: Twitch-Entwickler-App mit Client-ID (**S + E**, kostenlos) | Woche 4 |
| 5.9 | Lokalisierungs-Pipeline: Godot-`.csv`, Überlauf-Check, Schriftarten mit CJK- und Kyrillisch-Abdeckung (z. B. Noto, freie Lizenz) | **C** | – | Woche 1. **Gebaut (08.12.2026):** Noto Sans + CJK-Teilmenge (`tools/schriften.*`), Sprachwahl über sieben Sprachen, Überlauf-Check `--texte-test` für Menü, HUD, Karten, Funk ([PROTOTYP.md](PROTOTYP.md)). Offen: Rennen und Duell im Check |
| 5.10 | KI-Übersetzungsentwürfe für EN, zh-Hans, ja, es, pt-BR, ru | **C** | finale deutsche Texte von **S** als Quelle | Woche 3. **Erster Entwurf (08.12.2026)** aller 783 Texte in `game/locale/entwurf.csv`; jede Zeile kennt ihren deutschen Ausgangstext, `tools/entwurf.py offen` liefert nur Geändertes zum Nachübersetzen. Bleibt Entwurf, bis die deutschen Texte stehen und 5.11 prüft |
| 5.11 | **Muttersprachler-Prüfung** der sechs Fremdsprachen | **S + E** | sechs Prüfer oder eine Agentur; Textmenge wird aus der `.csv` gezählt (**C**, Schätzung 6.000–10.000 Wörter); Budget je nach Anbieter | Beauftragung Woche 2, Lieferung bis Woche 5 |
| 5.12 | Chefin-Sprachaufnahmen komplett (DE, ggf. EN) | **S + E** | wie 3.15 | Woche 3–5. DE erledigt 10.12.2026 (Fish Audio), EN offen |
| 5.13 | Store-Seite in allen sieben Sprachen | **C** (Entwurf) + **E** (Prüfung, mit 5.11) | – | Woche 5 |
| 5.14 | Geschlossener EA-Test (Steam Playtest oder Beta-Branch) mit Discord-Community | **S + E** | Steam-Playtest-Funktion oder Beta-Branch mit Passwort; 20–50 Tester | Woche 5–6 |
| 5.15 | Bugfix-Runde und Stabilität (Reconnect, Speicherstände, Latenz) | **C** | Bug-Berichte aus 5.14 | Woche 5–6 |
| 5.16 | **Rennstrecken mit Höhe, Tunneln und Brücken (gebaut 10.12.2026, zusammen mit „lustigeren“ Strecken).** Sebastian 10.12.: gleich mitbauen. `core/Race` bleibt 2D: Höhe ist eine Zusatzspur je Mittellinien-Probe (`RaceTrack.Height.cs`, Hermite-glatt), Steigung wirkt aufs Tempo, Kuppen und Rampen lassen abheben (`RaceSimulation.Air.cs`: Flugbahn, Lenken in der Luft, Drift in der Luft = Trick, Landung gibt Trick-Turbo). Brücken und Tunnel als Abschnitte; Kreuzungen sind erlaubt, wenn die Ebenen mindestens 6 m auseinander liegen (Kontakte, Karten, Fallen prüfen die Höhe). Neue Streckendinge: Flummi (stößt seitlich weg), Geysir (warnt, wirft hoch), Schwenkarm (Pendel, dreht Wagen), Zugbrücke im Hafen (öffnet im Takt, zu langsam = Platsch). Jede der 6 Strecken hat Höhe/Bauwerke und mindestens drei Arten davon; Freizeitpark ist jetzt eine Acht mit Brücke über die eigene Strecke und Lavahöhle. Darstellung per Code (`RaceTrackView.Height.cs`, Böschungen, Pfeiler, Portale, Biom-Varianten), kein Blockbench-Modell nötig. Bot-Rennen: alle fertig, Heimwagen weiter vorn. | **C** | Abnahme beim Anspielen (**S**) | gebaut, Anspielen offen |
| 5.17 | **Rennen und Zombiemeister fertig ausgebaut (30.12.2026, Sebastian: „mache beide Modi fertig“).** Rennen: alle sechs Wagenmodelle, neue Wagenwahl, Anzeige und Ergebnis, Schüsse zu zweit, Großer Preis, Bestzeiten, Trinkgeld, zwei Wagen am geteilten Bildschirm und online (Protokoll 36), Strecken mit Mustern, Linien, Horizont und Tunnellicht. Zombiemeister: online im Menü, Blick von oben, Katalogleiste, Anpeitschen, Budget für Schaden. GDD 12.1 und 12.2. | **C** | Anspielen mit Menschen (**S**) | gebaut, Anspielen offen |

**Abnahme M5: EA-Reife.** Weil es kein festes Datum gibt, ist M5 die Messlatte für den Start. Erst wenn alle Punkte erfüllt sind, entscheidet Sebastian über den Termin:

- EA-Umfang laut GDD 14 vollständig (oder der gekürzte Umfang, falls Sebastian Frage 5 so entscheidet).
- Keine bekannten Absturzfehler, Wiederverbinden und Speicherstände getestet.
- Sprachen geprüft, Steam Deck spielbar.
- Geschlossener EA-Test (5.14) ohne grundsätzliche Kritik am Spielgefühl; Duos wollen weiterspielen.
- Die Demo (falls draußen) hält, was der EA-Start bietet.
- Sebastian hält das Spiel für fertig, ausgereift und gut.

**Wagen zum EA-Start (Prüfpaket 11.12.2026, Punkt 18, freigegeben):** Rasenmäher-Traktor und Feuerwehr-Oldtimer kommen nicht zum Start, sondern als Updates im Early Access. Beide Gutachter fanden die Schützen-Aufgabe dort zu schwach (Traktor: kaum Entscheidung; Feuerwehr: Pumpen als Taktpflicht). Bis dahin bekommen sie eine eigene Schützen-Entscheidung; der Code bleibt drin, gesperrt wird erst im Release-Build. Ob der Fahrschulwagen zum Start dabei ist, entscheidet seine Überarbeitung (Punkt 17). Der Müllwagen wird nach dem ersten Schlusskunden geschenkt (Punkt 25, gebaut).

---

## 9. Phase 6: Early-Access-Start und Betrieb

**Startet nach M5 auf Sebastians Entscheidung.** Sobald er einen Termin wählt, zählen die Vorläufe unten rückwärts von diesem Tag; die Store-Seite muss dann mindestens zwei Wochen „Demnächst“ sein (Abschnitt 2).

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 6.1 | Early-Access-Fragen auf der Store-Seite (Warum EA, Dauer, geplante Inhalte, Preis) | **C** (Entwurf) + **S** | – | 4 Wochen vor Start |
| 6.2 | **Preis setzen** (7,99 $, Start mit 20 % Rabatt), Regionalpreise, Duo-Paket als Bundle | **S + E** | Steamworks Preisverwaltung | 4 Wochen vor Start |
| 6.3 | **Release-Build zur Prüfung einreichen**, Starttermin setzen | **S + E** | Valve-Prüfung; Steam verlangt eine Mindestzeit als „Demnächst“ vor dem Start | 2–3 Wochen vor Start |
| 6.4 | Launch-Trailer, Patchnotes-Vorlage, Ankündigung DE/EN | **S** (Trailer) + **C** (Texte) | – | 2 Wochen vor Start |
| 6.5 | **Start-Knopf drücken** | **S** | – | EA-Start |
| 6.6 | Wöchentliche Fehlerbehebung: Bug-Triage aus Discord und Steam-Foren, Fixes, Patchnotes | **C** (Triage, Fix, Notes) + **S** (Freigabe, Upload) | Sebastian leitet Berichte weiter oder gibt Lesezugriff; Upload über CI (4.6) | ab Start, wöchentlich |
| 6.7 | Inhalts-Update „Seebrücke und Hafen“ | **C + S** | wie Phase 5 | 2–3 Wochen nach Start. **Vorgezogen gebaut (07.12.2026):** Stege mit Sturz ins Wasser und Rettungsring, Containerterminal, Fischereihafen, Fischköder für Möwen, Container vom Ladekran, eigener Gegnermix, 14 Modelle, öffnet nach 15 Lieferstopps. Eigener Boss (Hafenkrake) seit 08.12.2026, Pixeltexturen seit 09.12.2026. Offen: ob zum EA-Start oder als Update (**S**) |
| 6.8 | Inhalts-Updates Pizza-Roller (eigenes Balancing für Seiten-Schussfeld) und Feuerwehr-Oldtimer. **Spielbar seit 08.12.2026** (Greybox-Werte nach Bot-Abgleich, Blockout-Modelle, PROTOTYP.md); offen: Menschen-Test, Feinschliff Modelle (S); Freischaltung über den Fuhrpark (je 250 Trinkgeld, 6.9) | **C + S** | wie Phase 5 | alle 2–3 Wochen |
| 6.9 | Fahrschulwagen freischaltbar (Zeitpunkt offen; Vorschlag: mit dem Hafen-Update) | **C + S** | Entscheidung zum Zeitpunkt (**S**) | EA. **Vorgezogen gebaut (08.12.2026):** Doppelpedal, Fahrlehrer-Ansagen, Pylonen-Parcours, Blockbench-Modell, Fuhrpark in der Firmenzentrale (alle Wagen außer dem Eiswagen per Trinkgeld, Fahrschulwagen 350). Offen: Zeitpunkt der Veröffentlichung (**S**), Menschen-Test, Rennen und Duell |
| 6.10 | Kennzahlen-Bericht nach Woche 1 und monatlich (Reviews, Verkäufe, Spielzeit, Koop-Anteil) | **C** (Auswertung) | Sebastian exportiert Steamworks-Zahlen (**S**) | ab Start |

**Abnahme M6:** über 85 % positive Reviews in der ersten Woche.

---

## 10. Phase 7: Version 1.0

| # | Aufgabe | Wer | Was genau wird benötigt | Ab wann |
| :--- | :--- | :--- | :--- | :--- |
| 7.1 | Biom 5 Vulkan-Freizeitpark: Lava, Achterbahn-Abkürzungen, Magma-Fässer, Piñatas | **C + S** | Blockbench, Aseprite | EA-Monat 2–4. **Vorgezogen gebaut (07.12.2026):** Lava-Bäche mit Steinbrücken und Achterbahn-Dämmen samt Booster-Pads, Feuer-Rammbock, Piñatas mit Sonderkarte, eigener Gegnermix, 11 Modelle, öffnet nach 25 Lieferstopps. Abschlussboss Vulki seit 08.12.2026, Pixeltexturen seit 09.12.2026. Offen: Finalboss „Der Kunde“ (7.2) |
| 7.2 | Finalboss „Der Kunde“ mit Phasen Verfolgung/Abwehr | **C** + **S** (Modell-Feinschliff, Spielgefühl) | – | EA-Monat 3–4. **Vorgezogen gebaut (10.12.2026):** Schlussbestellung im Vulkan, Verfolgung mit Wunschsorte und Grapschen, Reklamation mit Retouren und Beschwerde-Trupp, Bimmel/Hupe/Sonderwaffe lassen ihn schlingen, Haken lässt ihn stolpern, Phase 2 als König ([PROTOTYP.md](PROTOTYP.md)). Offen: Menschen-Test, Modell-Feinschliff, eigene Musik |
| 7.3 | Schwierigkeitsstufen („Schichten“) | **C** | – | EA-Monat 3. **Vorgezogen gebaut (10.12.2026):** sechs Stufen von Früh- bis Feiertagsschicht, je eine neue Regel, Freischalten per Schlussbestellung, Schichtzulage, `--schicht-test`, Bots mit `--schicht=N`. Offen: Werte nach Menschen-Test |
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
| **Steamworks-Partnerkonto** | App-IDs, Store-Seite, Builds | S | 100 $ pro App (rückerstattbar ab 1.000 $ Umsatz); Identitäts-, Bank- und Steuerprüfung | **jetzt beantragen** (Dezember 2026) |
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

- Feinschliff jedes 3D-Modells (aus Stilgründen; der KI-Hinweis kommt wegen der Musik ohnehin).
- 32-Farben-Palette, Pixel-Art, finale Texte, Musik-Auswahl.
- Clips, Trailer, Screenshots aufnehmen und schneiden.
- Alles in Steamworks: App-IDs, Store-Seite, Preise, Fragebögen, Einreichungen, Start.
- Verträge, Zahlungen, Kontakt zu Streamern, Presse, Übersetzern, Sprecherin, Publisher.

---

## 13. Offene Entscheidungen und ihr spätester Zeitpunkt

Aus GDD Kapitel 17.2, jeweils mit dem spätesten sinnvollen Zeitpunkt. Seit 05.12.2026 hängen die Zeitpunkte an Phasen, nicht an Kalenderdaten.

| # | Offener Punkt | Spätestens bis | Warum dann | Vorbereitung durch Claude |
| :--- | :--- | :--- | :--- | :--- |
| 1 | Konkurrenz anspielen (RIGMAROLE, Co-Drive Chaos) | vor M1 (Go/No-Go) | Ergebnis fließt in den Clip-Test und die Store-Texte | Vergleichsraster als Notizvorlage |
| 2 | Setting-Test mit Standbildern ja/nein | Anfang Phase 2 | Test läuft nur im Clip-Test | Greybox-Standbilder |
| 3 | KI-Linie: Linie „offen“ und Store-Absatz Ton A (05.12.2026), Wortlaut wird noch feingeschliffen | vor Einreichung der Store-Seite | Text geht mit der Store-Seite raus | erledigt: [KI-OFFENLEGUNG.md](KI-OFFENLEGUNG.md) |
| 4 | Chefin: selbst einsprechen oder Sprecherin | Phase 3 Woche 1 | Aufnahmen für Vertical Slice in Woche 4 | Skript mit allen Funksprüchen, Länge in Minuten |
| 5 | Eigenveröffentlichung oder Publisher | Ende Phase 3 | Pitch mit Vertical Slice am stärksten; ein Publisher müsste vor Demo und EA-Start an Bord sein | Pitch-Deck, Kennzahlen |
| 6 | Abschlussboss im EA (eigener Boss pro Biom oder Varianten) | Phase 5 Woche 1 | bestimmt den Aufwand der EA-Inhaltsphase | **entschieden 07.12.2026:** eigener Boss je Biom, gebaut 08.12.2026 |
| 7 | Zeitpunkt Fahrschulwagen | Phase 5 | Freischalt-Bedingung und Balancing | Vorschlag mit Werten |
| 8 | Preis der Erweiterungen | vor 1.0 | erst relevant nach 1.0 | Vergleich ähnlicher Indie-DLCs |
| 9 | Schützen-Aufgaben der übrigen Fahrzeuge (GDD 17.2 Punkt 8) | beim Bau von Fahrzeug 2 (Greybox ab M1 möglich) | nur für Fahrzeug 2 entscheiden, Rest beim jeweiligen Bau | **erledigt 07./08.12.2026:** alle sechs Wagen haben eine eigene Schützen-Aufgabe (PROTOTYP.md) |
| 10 | Zeitpunkt der Zusatzmodi Zombiemeister und Duell (GDD 17.2 Punkt 9) | vor Phase 5 | Review-Empfehlung: nach 1.0 | Aufwandsschätzung |
| 11 | **Termin des EA-Starts** | nach M5 | Sebastian startet, wenn er das Spiel für fertig, ausgereift und gut hält (entschieden 05.12.2026); danach mindestens 2 Wochen „Demnächst“ | Stand der Reife-Liste (M5), Steam-Vorläufe rückwärts gerechnet |
| ~~12~~ | ~~Juni- oder Oktober-Fest~~ | gestrichen 05.12.2026 | kein Next Fest | – |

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
| Ohne festen Termin wächst der Umfang immer weiter | Early Access rückt nach hinten, Kraft geht in Neues statt in Feinschliff | EA-Reife (M5) als feste Messlatte; neue Ideen erst in GDD 17.2 sammeln; einmal im Monat offene Pakete gegen die Reife-Liste prüfen |
| Ohne Fest fehlt der Sichtbarkeits-Schub | weniger Wunschlisten vor dem Start | Steam-Seite früh live schalten, Demo-Start und Clips selbst bewerben (4.12, Phase 2), Steam-Themen-Festivals bei Bedarf einzeln prüfen |
| Handarbeit an Modellen ist der Engpass (eine Person) | Vertical Slice und EA verzögern sich | Modellliste früh festlegen, Gegner-Varianten über Farbe und Skalierung, Feinschliff in festen Blöcken pro Woche |
| Godot .NET im Container nicht lauffähig | Claude kann nicht selbst testen | Phase 0 klärt das zuerst; Rückfall: CI-Builds in GitHub Actions |
| Steam-KI-Regeln ändern sich | Offenlegungstext passt nicht mehr | Regeln vor jeder Store-Änderung neu prüfen ([KI-OFFENLEGUNG.md](KI-OFFENLEGUNG.md) Abschnitt 2); Herkunft der Assets in [ASSETS.md](ASSETS.md) |
| Übersetzungen kommen zu spät | EA-Start ohne alle Sprachen | Beauftragung in Phase 5 Woche 2; notfalls Start mit DE/EN und Nachlieferung |
| Go/No-Go fällt negativ aus | Plan ab dieser Phase hinfällig | bewusst eingeplant: Nachbessern max. 2 Wochen, dann neu entscheiden |
