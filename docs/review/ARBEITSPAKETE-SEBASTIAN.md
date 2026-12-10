# Arbeitspakete für Sebastian (aus dem Review vom 04.12.2026)

**Quelle:** `docs/review/REVIEW-2026-12.md` · **Gegenstück:** `docs/review/ARBEITSPAKETE-CLAUDE.md` (Pakete `C-xx`)
**Stand:** 10. Dezember 2026 · **Status:** im Repo seit 04.12.2026, am 05.12.2026 ohne Festtermine nach Abhängigkeiten neu geordnet, Haken am 10.12.2026 nachgezogen

**Was sich am 05.12.2026 geändert hat:** Du hast das Steam Next Fest abgesagt; Anmeldeschluss, Presse-Vorschau und Demo-Fristen sind gestrichen, S-18 entfällt. Der Early Access startet, wenn du das Spiel für fertig, ausgereift und gut hältst. Als Messlatte dient die EA-Reife-Liste im Umsetzungsplan (Abnahme M5). Deshalb stehen die Pakete jetzt in Stufen: Was eine Stufe braucht, kommt aus der Stufe davor. Erledigt sind S-08 (Palette), S-11 (Musikrichtung) und S-17 (Freigaben); beim Eiswagen (S-09) steht der Blockout im Spiel und gefällt dir als Grafik.

Hier steht alles, was nur du machen kannst: spielen und testen lassen, Modelle und Pixel-Art, Musik auswählen, einsprechen, Konten und Formalien, Entscheidungen. Wo Claude dir zuarbeitet, steht das `C-xx`-Paket dabei.

**Priorität:** **hoch** = vor dem nächsten Meilenstein, **mittel** = vor Demo bzw. Early Access, **niedrig** = bei Gelegenheit.

**Die wichtigste Beobachtung des Reviews:** Im Code bist du weit vor dem Plan, in allem, was Menschen braucht, im Plan oder dahinter. Der Engpass ist deine Handarbeit und die Tests mit anderen, nicht das Programmieren. Ohne festen Termin fällt der Zeitdruck weg, die Reihenfolge bleibt: Tests und Formalien zuerst.

---

## 1. Reihenfolge nach Abhängigkeiten

| Stufe | Startet, wenn | Deine Pakete | Führt zu |
| :--- | :--- | :--- | :--- |
| **A Jetzt anstoßen** | – | S-00 restliche Fragen, S-01 Partnerkonto und Formalien, S-04 Testpersonen, S-07 Konkurrenz, S-09 Eiswagen-Textur mit Stoppuhr, S-06 wöchentlich anspielen | Formalien laufen, Tests vorbereitet |
| **B Tests** | S-04 | S-03 Steam-Test, S-05 fünf Duos | **M1 Go/No-Go** (mit Claude, C-27) |
| **C Nach dem Go** | M1, für S-14 und S-10 zusätzlich S-09 | S-14 Clip-Test, S-10 weitere Modelle, S-12 Funksprüche | Clip-Test M2, Vertical Slice |
| **D Mit dem Partnerkonto** | S-01 | S-02 Friend's Pass bei Valve, S-13 Steam-Seite, S-16 Erfolgsziel | Steam-Seite „Demnächst“, **M3** |
| **E Vor Demo und EA** | Steam Deck verfügbar | S-15 Steam-Deck-Messung | Demo M4, EA-Reife M5 |
| **Dein Startknopf** | M5 erfüllt | Termin für den Early Access wählen (Plan Phase 6) | M6 |

**Rückwärts gerechnet, weiter gültig:** Ohne Partnerkonto keine App-ID, ohne App-ID keine Store-Seite, ohne öffentliche Store-Seite keine Demo und kein Start. Nach Zahlung der App-Gebühr gelten 21 Tage Wartezeit, die Steuerprüfung kann bis zu 30 Tage dauern, und die Seite muss mindestens zwei Wochen „Demnächst“ sein (C-23, `docs/RECHERCHE-STEAM.md`). Das Partnerkonto bleibt deshalb das Erste, was du anstößt, auch ohne Fest. Jede Nachricht an Valve (Friend's Pass) braucht ebenfalls das Konto.

---

## 2. Übersicht

| Reihenfolge | Paket | Priorität | Wartet auf | Claude hilft mit | Stand (05.12.2026) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | S-00 Die offenen Fragen beantworten (Abschnitt 4) | hoch | – | – | Frage 4 beantwortet, Frage 3 zum Teil |
| 2 | S-01 Partnerkonto, Gewerbe, Steuer, Namensprüfung | hoch | – | C-23 | offen |
| 3 | S-04 Testpartner und zehn Testpersonen finden | hoch | – | – | offen |
| 4 | S-07 Konkurrenz anspielen | hoch | – | C-23 (Liste) | offen |
| 5 | S-09 Eiswagen komplett, mit Stoppuhr | hoch | – | C-19 | teilweise (Blockout und Pixeltexturen per Skript im Spiel, Handarbeit und Stoppuhr offen) |
| 6 | S-06 Wöchentliche Anspiel-Sitzung | hoch | – | – | laufend |
| 7 | S-03 Echter Steam-Test zu zweit | hoch | S-04 | C-04 (fertig), C-27 | offen |
| 8 | S-05 Fünf fremde Duos spielen lassen | hoch | S-04 | C-03 (fertig), C-27 | offen |
| 9 | S-14 Clip-Test (mit Setting-Test) | mittel | M1, S-09 | – | offen |
| 10 | S-10 Weitere Modelle und Texturen | mittel | Zeitmessung aus S-09 | C-19, C-38 (Greybox) | offen |
| 11 | S-12 Funksprüche der Chefin einsprechen | mittel | – | Texte | offen |
| 12 | S-02 Friend's Pass bei Valve anfragen | hoch | S-01 | C-23 | offen |
| 13 | S-13 Steam-Seite: Grafiken, Trailer, Texte | hoch | S-01, Bilder aus S-09 | Texte, C-22 | offen |
| 14 | S-16 Erfolgsziel festlegen | mittel | – | – | offen |
| 15 | S-15 Steam-Deck-Messung | mittel | Steam Deck | C-11, C-30 | offen |
| – | S-08 Palette festlegen, Art-Bible bestätigen | – | – | C-05 | erledigt 04.12.2026 |
| – | S-17 Freigaben für Claude | – | – | – | erledigt 04.12.2026 |
| – | S-11 ACE-Step: Probe-Tracks anhören | – | – | C-20 | erledigt 05.12.2026 |
| – | ~~S-18 Entscheidungstag 25.04.~~ | – | – | – | gestrichen 05.12.2026 |

---

## 3. Offene Pakete in Reihenfolge

S-00 (die Fragen) steht in Abschnitt 4.

### Stufe A: Jetzt anstoßen

#### S-01 Partnerkonto, Gewerbe, Steuer, Namensprüfung · hoch
Review 7.5, Top 10 Nr. 3; Plan-Aufgaben 1.20 bis 1.22.
- Steamworks-Partnerkonto beantragen, App-Gebühr zahlen, Steuer- und Bankangaben.
- Gewerbe anmelden und steuerliche Fragen klären (Kleinunternehmer ja oder nein, Umsatzsteuer).
- Namensprüfung „Two Behind The Wheel“ / „Zwei am Steuer“ (Marke, Steam, Domains).
- **Schaltet frei:** eigene App-ID für Claude (C-14, C-25), Store-Seite (S-13), Valve-Anfrage (S-02).

#### S-04 Testpartner und zehn Testpersonen finden · hoch
Review 10 Frage 11; Plan-Aufgabe 0.12.
- Ein fester Partner mit eigenem Steam-Account für S-03 und die wöchentlichen Runden.
- Zehn Personen, die du nicht täglich siehst, für fünf Duos (S-05). Termine festmachen; die Duo-Tests sind das Tor zum Go/No-Go (M1).

#### S-07 Konkurrenz anspielen · hoch
Review 4.5, 7.4 Punkt 6, Top 10 Nr. 7; Plan-Aufgabe 0.11.
- Zwei Abende mit Mitspieler: RIGMAROLE, Co-Drive Chaos, Drive Together, TerraTech Legion.
- Pro Spiel drei Notizen: was ist besser als bei uns, was schlechter, was klauen wir nicht. Claude trägt es in GDD Kapitel 2 ein.

#### S-09 Eiswagen komplett, mit Stoppuhr · hoch · teilweise
Review 5.5, 8.1, 8.3, Top 10 Nr. 4; Plan-Aufgabe 3.3. S-08 ist erledigt. Claude hat Blockout und Import in **C-19** gemacht.
- Eiswagen von Blockbench bis ins laufende Spiel fertigstellen, mit Textur.
- **Stunden mitschreiben.** Diese eine Zahl kalibriert den ganzen Plan (bisher geschätzt 0,5 bis 1 Tag pro Fahrzeug, 0,5 Tag pro Gegner, ungeprüft).
- Vorher muss die Sicherung der Spiele-Basis stehen (C-26, Frage 12).
- **Stand 05.12.2026:** Der Blockout steht im Spiel und gefällt dir als Grafik. Offen: Pixel-Textur 128 × 128 in Aseprite, Feinschliff, Stunden ab jetzt mitschreiben.
- **Stand 09.12.2026:** Pixeltexturen per Skript für alle Modelle (PR 52, Voxel-Paletten-Look offiziell). Offen für dich: Texturen von Hand nachmalen, wo gewünscht, und dabei die Stunden messen.

#### S-06 Wöchentliche Anspiel-Sitzung · hoch
Review 8.3.
- Ein fester Termin pro Woche, an dem du den aktuellen Stand spielst und abnimmst. Neue Mechaniken siehst du dort zuerst. Damit laufen die Prüfungen nicht hinter dem Code her.

### Stufe B: Tests bis zum Go/No-Go (M1)

#### S-03 Echter Steam-Test zu zweit · hoch
Review 6.2, 6.4, Top 10 Nr. 1; Plan-Aufgabe 1.18. Wartet auf **C-04** (Netz-Messung).
- Zwei Rechner, zwei Steam-Accounts, über das Internet (nicht im selben Netz). Einladung, Lobby, eine Runde mit voller Gegnerzahl (300).
- Messdatei aus dem Spiel an Claude geben (C-27 wertet aus).
- Notieren: Hat die Einladung geklappt, gab es Ruckler, Abbrüche, Verzögerung beim Gast?
- Ein Abend. Schließt die größte technische Unbekannte.

#### S-05 Fünf fremde Duos spielen lassen · hoch
Review 4.3, 4.5, Top 10 Nr. 2; Plan-Aufgabe 1.19. Wartet auf **C-03** (Fragebogen).
- Fünf Paare, die das Spiel nicht kennen, ohne Erklärung spielen lassen, beobachten, Fragebogen ausfüllen lassen.
- Besonders achten auf: Hat der Schütze zu viel oder zu wenig zu tun? Welche der drei Schützen-Aufgaben (Sorten, Kunden, Überhitzung) macht Spaß, welche nervt? Fahren sie nur noch durch die Horde (Rammen)?
- Danach mit Claude (C-27) **Go oder No-Go** entscheiden. Bereit sein, eine Schützen-Aufgabe zu streichen.
- Empfehlung: größere neue Mechaniken eher danach (Review 4.5). Keine Sperre, du entscheidest.

### Stufe C: Nach dem Go

#### S-14 Clip-Test mit Setting-Test · mittel
Review 5.2, 7.4 Punkt 2; Plan Phase 2. Wartet auf **S-09** (vorzeigbare Bilder).
- Kurze Clips posten und Reaktionen messen; Eiswagen-Setting gleich mittesten (kostet fast nichts).

#### S-10 Weitere Modelle und Texturen · mittel
Review 5.3; Plan-Aufgaben 3.4 bis 3.6. Wartet auf die Zeitmessung aus **S-09**.
- Für die Demo nur: ein Fahrzeug, Gegnertypen (auch die neuen aus C-08), Arena-Props der Strandpromenade, Oberfläche. Mehr nicht.

#### S-12 Funksprüche der Chefin einsprechen · mittel
Review 7.4 Punkt 4; Plan-Aufgabe 3.15. Claude liefert die Texte.
- Für die Demo selbst einsprechen, der Funkfilter verzeiht viel. Nur Deutsch und Englisch.

### Stufe D: Mit dem Partnerkonto

#### S-02 Friend's Pass bei Valve anfragen · hoch
Review 7.1, 7.5; Plan-Aufgabe 4.2 (vorgezogen). Wartet auf **S-01**. Claude schreibt den Anfragetext in **C-23**.
- Anfrage abschicken, sobald das Konto steht, nicht erst in Phase 4. Ein spätes Nein hält Demo und EA-Start auf.
- Rückfallplan vorher festlegen (Frage 6).

#### S-13 Steam-Seite: Grafiken, Trailer, Texte · hoch
Review 5.5; Plan-Aufgaben 3.19 bis 3.28. Wartet auf **S-01**, Bildmaterial aus **S-09**.
- Capsule-Grafiken, Screenshots, kurzer Trailer, Beschreibung (Claude entwirft Texte), KI-Offenlegung (Claude entwirft in C-22).
- **So früh wie möglich live schalten:** Wunschlisten sammeln sich über Zeit. Vor dem EA-Start muss die Seite mindestens zwei Wochen „Demnächst“ sein, vor der Demo öffentlich.
- Wichtig: Kein Store-Material mit gemini-bild oder Meshy ohne Offenlegung.

#### S-16 Erfolgsziel festlegen · mittel
Review 7.5, Frage 9.
- Eine Zahl für Wunschlisten zum EA-Start und eine für Verkäufe im ersten Monat. Daran hängen Preis und die EA-Reife (Plan, M5).

### Stufe E: Vor Demo und Early Access

#### S-15 Steam-Deck-Messung · mittel
Review 6.2, 6.3; Plan-Aufgabe 1.11. Nur wenn du ein Steam Deck hast oder leihen kannst (Frage 11).
- Bildrate, Ruckeln im 40/45-Hz-Modus, Lesbarkeit. Ergebnis an Claude (C-11, C-30).

### Erledigt und gestrichen

#### S-08 Palette festlegen, Art-Bible bestätigen · hoch · erledigt 04.12.2026
Review 8.1, 8.2; Plan-Aufgabe 3.2. Claude liefert den Entwurf in **C-05**.
- Palette in Aseprite festlegen und in `assets\two\quelle\` ablegen.
- Art-Bible lesen und bestätigen oder ändern.
- **Erledigt 04.12.2026:** Palette mit 32 Farben bestätigt (`docs/art/two-palette-32.*`), Art-Bible sonst Entwurf.

#### S-11 ACE-Step: Einrichtung und Probe-Tracks · hoch · erledigt 05.12.2026
Review 3.2, 7.3, 8.1, Top 10 Nr. 5. Claude richtet in **C-20** ein.
- Installationsschritte mit Adminrechten (ROCm oder WSL) selbst bestätigen.
- Drei Probe-Tracks anhören: taugt das für das Spiel?
- Danach Frage 3 (KI-Linie) endgültig beantworten.
- **Erledigt 05.12.2026:** ACE-Step läuft, drei Probe-Tracks in `Spiele-Basis\assets\two\generiert\ace-step\`; dein Urteil: „hört sich erstmal gut an“. Musik mit ACE-Step ist seit 04.12. entschieden und wird offengelegt.

#### S-17 Freigaben für Claude · mittel · erledigt 04.12.2026
Review 6.4, 8.1, 3.5. Einmal Ja oder Nein sagen, dann kann Claude loslegen:
- **C-12:** GroveGames.BehaviourTree, Chickensoft LogicBlocks und Phantom Camera entfernen, godot-ai aus dem Export nehmen? (Empfehlung: ja)
- **C-18:** Git LFS nur noch für Musik und Videos? (Empfehlung: ja)
- **C-24:** Umstieg auf Godot 4.8 und .NET 10? Antwort: ja, aber erst wenn 4.8 vollständig erschienen ist.
- **Beantwortet 04.12.2026:** C-12 ja, C-18 ja (beide umgesetzt), C-24 später.

#### ~~S-18 Entscheidungstag 25.04.2027~~ · hoch · gestrichen 05.12.2026
Review 5.1, 5.5. Claude liefert die Vorlage bis ca. 15.04. (**C-29**).
- Juni-Fest oder Oktober-Fest entscheiden. Bei Juni: Anmeldung vor 23:59 Uhr Pazifik-Zeit absenden. Oktober würde den Early Access auf etwa November schieben.
- Danach Demo bis ca. 10.05. zur Prüfung einreichen.
- **Gestrichen 05.12.2026:** Kein Next Fest. Den EA-Start entscheidest du, wenn die Reife-Liste im Plan (M5) erfüllt ist und du das Spiel für fertig hältst.

## 4. Die 13 Fragen aus dem Review (Abschnitt 10)

Paket **S-00**. Jede Antwort schaltet Arbeit frei; die Spalte „schaltet frei“ zeigt, welche. Stand 05.12.2026: Frage 4 ist beantwortet, Frage 3 zum Teil.

| # | Frage | Empfehlung aus dem Review | Schaltet frei | Bis wann |
| :--- | :--- | :--- | :--- | :--- |
| 1 | **Zeit:** Wie viele Stunden pro Woche hast du wirklich, und wie viele davon für Modelle und Pixel-Art? | – | Schätzungen im Plan (C-21), Größe des EA-Umfangs | bald |
| 2 | **Geld:** Gibt es ein Budget für Capsule-Grafik, Sprecherin, Sprachprüfung oder Komponist? Wie hoch? | – | S-12, S-13, Frage 3 | Dezember |
| 3 | **KI-Linie:** Offen als „mit KI-Werkzeugen gebautes Solo-Spiel“ auftreten, oder „handgemacht“ behalten und die Musik anders beschaffen? | Eine Linie wählen und überall durchziehen. Der Mittelweg (Hinweis da, Text beschönigt) ist der schlechteste | C-22, S-13 | **zum Teil beantwortet:** Musik mit ACE-Step, offengelegt (04.12.); damit braucht es ohnehin einen KI-Hinweis. Claude hat die Linie „offen“ umgesetzt und zwei Tonlagen für den Store-Absatz entworfen (`docs/KI-OFFENLEGUNG.md` Abschnitt 4, 05.12.). **Beantwortet 05.12.: Ton A**, Wortlaut wird später feingeschliffen |
| 4 | ~~**Next Fest:** Ist Juni 2027 gesetzt, oder ist Oktober 2027 eine echte Option?~~ | – | – | **beantwortet 05.12.2026:** kein Next Fest; EA startet, wenn du das Spiel für fertig hältst |
| 5 | **Umfang Early Access:** Trägst du den Schnitt auf 2 Biome, 2 Fahrzeuge, Deutsch und Englisch mit? Dazu: Replay-Export streichen, Streamer-Modus nach 1.0, Demo-Musik 5 bis 6 Tracks? | Ja | C-21 | vor dem Go/No-Go (ohne festen Termin weniger eilig, aber er bestimmt die Länge von Phase 5) · **Stand 10.12.2026:** durch den gebauten Umfang faktisch überholt; offen ist nur, was davon zum EA-Start gehört |
| 6 | **Friend's Pass:** Was gilt, wenn Valve ablehnt oder Auflagen macht? | Remote Play Together plus Duo-Paket | S-02, C-14 | vor S-02 |
| 7 | **Solo-Spieler:** Wie wichtig sind sie dir? Fühlt sich die Solo-Doppelsteuerung nicht gut an, fallen Solo-Modus, Zombiemeister und Duell 1:1 | – | Priorität der Solo-Steuerung | nach S-05 |
| 8 | **Zusatzmodi:** Einverstanden mit „nach 1.0“? Gefällt dir Zombiemeister als dritter Spieler gegen das Duo besser als 1 gegen 1? | Nach 1.0; Meister als dritter Spieler | C-21, GDD 12.1 und 17.2 | vor dem Go/No-Go · **Stand 10.12.2026:** durch den gebauten Umfang faktisch überholt; offen ist nur, was davon zum EA-Start gehört |
| 9 | **Erfolgsziel:** Welche Zahl wäre ein Erfolg? | – | S-16, Preis, EA-Reife | vor Steam-Seite |
| 10 | **Chefin und Publisher:** selbst einsprechen oder buchen, allein veröffentlichen oder Gespräche führen? | Demo selbst einsprechen; Eigenveröffentlichung, Gespräch erst nach dem Clip-Test | S-12 | Publisher nach Vertical Slice |
| 11 | **Geräte und Menschen:** Steam Deck? Fester Testpartner mit eigenem Steam-Account? Zehn Personen für fünf Duos? | – | S-03, S-04, S-05, S-15 | diese Woche |
| 12 | **Sicherung:** Gibt es ein Backup von `E:\Claude\Spiele-Basis`? Darf `E:\Claude\Werkzeuge` weg? | Backup vor dem ersten echten Modell | C-26, C-31, S-09 | diese Woche |
| 13 | **Formalien:** Sind Partnerkonto, Gewerbe und Namensprüfung schon begonnen? | Sofort anstoßen | S-01, S-02, C-14 | diese Woche |

### Weitere offene Punkte aus GDD 17.2 mit Empfehlung (Review 7.4)

| Punkt | Empfehlung | Priorität |
| :--- | :--- | :--- |
| Preis der Erweiterungen | bis nach 1.0 liegen lassen | niedrig |
| Preis des Spiels | 7,99 $ im Early Access, 9,99 $ ab 1.0, Erhöhung vorher ankündigen | mittel |
| Abschlussboss im Early Access | stärkere Varianten vorhandener Bosse | mittel |
| Schützen-Aufgaben anderer Fahrzeuge | nur für Fahrzeug 2 entscheiden, den Rest erst beim Bau | mittel |
| Rammen begrenzen | erst nach S-05 entscheiden, Claude bereitet Optionen vor (C-28) | hoch |
| Demo-App als Friend's Pass | bewusst entscheiden: die kostenlose App enthält dann alle Inhalte und sperrt nur zur Laufzeit | mittel |

---

## 5. Abhängigkeiten zu Claudes Paketen

| Du wartest auf | Claude-Paket |
| :--- | :--- |
| S-03 Steam-Test | C-04 Netz-Messung (fertig) |
| S-05 Duo-Tests | C-03 Fragebogen (fertig) |
| S-09 Eiswagen | C-19 Blockout und Import (fertig bis auf die Textur), C-26 Sicherung |
| S-02 Valve-Anfrage | C-23 Anfragetext (fertig) |
| S-13 Steam-Seite | C-22 KI-Text |

| Claude wartet auf dich | dein Paket |
| :--- | :--- |
| C-27 Auswertung, C-08 neue Gegner, C-28 Rammen, C-38 Greybox Fahrzeug 2 und Biom 2 | S-03, S-05 (Go/No-Go) |
| C-25 Upload-Skript, eigene App-ID | S-01 |
| C-21 Umfang eintragen | Fragen 5, 8 |
| C-22 KI-Text | Rest von Frage 3 (Ton des Store-Texts) |
| C-26, C-31 | Frage 12 |
| C-38 (Fahrzeug) | GDD 17.2 Punkt 8: Schützen-Aufgabe für Fahrzeug 2 |
