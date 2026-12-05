# Arbeitspakete für Sebastian (aus dem Review vom 04.12.2026)

**Quelle:** `docs/review/REVIEW-2026-12.md` · **Gegenstück:** `docs/review/ARBEITSPAKETE-CLAUDE.md` (Pakete `C-xx`)
**Stand:** 4. Dezember 2026 · **Status:** im Repo seit 04.12.2026

**Stand 04.12.2026 abends:** S-08 Palette bestätigt (Art-Bible sonst Entwurf). S-17 beantwortet: C-12 und C-18 ja, C-24 erst nach vollständigem Release von Godot 4.8. Solo-Frage entschieden: Eissorte wechselt solo automatisch, zusätzlich Mausrad (docs/SOLO-PRUEFUNG.md). S-09 baut Claude per Blockbench-MCP, Blockbench muss dafür offen sein. Die offenen Pakete stehen im Umsetzungsplan, Abschnitt „Offene Pakete aus dem Review“.

**Stand 05.12.2026 abends:** S-09: Der Eiswagen-Blockout steht im Spiel (Claude, PR 15). Für dich bleiben die Pixel-Textur 128 × 128 in Aseprite, der Feinschliff und die Stundenzählung ab jetzt. S-11: ACE-Step ist eingerichtet, drei Probe-Tracks liegen in `Spiele-Basis\assets\two\generiert\ace-step\`; Sebastians Urteil am 05.12.: „hört sich erstmal gut an“, S-11 damit erledigt.

Hier steht alles, was nur du machen kannst: spielen und testen lassen, Modelle und Pixel-Art, Musik auswählen, einsprechen, Konten und Formalien, Entscheidungen. Wo Claude dir zuarbeitet, steht das `C-xx`-Paket dabei.

**Priorität** wie im Review: **hoch** = vor dem nächsten Meilenstein, **mittel** = vor der Demo, **niedrig** = bei Gelegenheit.

**Die wichtigste Beobachtung des Reviews:** Im Code bist du fünf bis sechs Wochen vor dem Plan, in allem, was Menschen braucht, im Plan oder dahinter. Der Engpass bis Juni 2027 ist deine Handarbeit, nicht das Programmieren. Deshalb stehen hier die Tests und die Formalien ganz oben.

---

## 1. Zeitachse und Meilensteine

| Datum | Meilenstein | Was von dir bis dahin erledigt sein sollte |
| :--- | :--- | :--- |
| **diese Woche** | Anstoßen, was lange Vorlauf hat | S-01 Formalien beginnen, S-04 Leute suchen, Fragen 1, 3, 12, 13 beantworten |
| **bis 20.12.2026** | Erste echte Tests | S-03 Steam-Test (sobald C-04 fertig ist), S-07 Konkurrenz anspielen |
| **bis 15.01.2027** | **Go/No-Go Prototyp** | S-05 fünf fremde Duos, Go oder No-Go entscheiden, S-08 Palette |
| **18. bis 22.01.2027** | Clip-Test | S-09 Eiswagen fertig und gemessen, S-14 Clips |
| **so früh wie möglich, spätestens 05.03.2027** | **Steam-Seite live** | S-01 abgeschlossen, S-13 Store-Material |
| **bis 31.03.2027** | Demo-Inhalt komplett | S-10 Modelle, S-11 Demo-Musik, S-12 Funksprüche |
| **25.04.2027, 23:59 Uhr Pazifik-Zeit** (26.04. morgens bei uns) | **Anmeldeschluss Next Fest Juni.** Entscheidungstag: Juni oder Oktober | S-18 |
| ca. 10.05.2027 | Demo und Store-Seite zur Prüfung für die Presse-Vorschau | Demo hochgeladen |
| 03.06.2027 | Presse-Vorschau | |
| 14. bis 21.06.2027 | Steam Next Fest | |

**Rückwärts gerechnet:** Ohne Partnerkonto keine App-ID, ohne App-ID keine Store-Seite, ohne öffentliche Store-Seite keine Fest-Anmeldung. Nach Zahlung der App-Gebühr gelten laut Review vermutlich 30 Tage Wartezeit und mindestens zwei Wochen „Demnächst“ (Claude prüft das in C-23). Das Partnerkonto sollte deshalb **noch im Dezember** beantragt sein. Jede Nachricht an Valve (Friend's Pass) braucht ebenfalls das Konto.

**Wichtig:** Jedes Spiel darf nur an **einem einzigen** Next Fest teilnehmen. Das Februar-Fest 2027 hat Valve gestrichen; das Oktober-Fest 2027 ist geplant, der Termin noch offen.

---

## 2. Übersicht nach Reihenfolge

| Reihenfolge | Paket | Priorität | Wartet auf | Claude hilft mit |
| :--- | :--- | :--- | :--- | :--- |
| 1 | S-00 Die 13 Fragen beantworten (Abschnitt 4) | hoch | – | – |
| 2 | S-01 Partnerkonto, Gewerbe, Steuer, Namensprüfung | hoch | – | C-23 |
| 3 | S-04 Testpartner und zehn Testpersonen finden | hoch | – | – |
| 4 | S-03 Echter Steam-Test zu zweit | hoch | C-04, S-04 | C-04, C-27 |
| 5 | S-07 Konkurrenz anspielen | hoch | – | C-23 (Liste) |
| 6 | S-05 Fünf fremde Duos spielen lassen | hoch | C-03, S-04 | C-03, C-27 |
| 7 | S-06 Wöchentliche Anspiel-Sitzung | hoch | – | – |
| 8 | S-17 Freigaben für Claude | mittel | – | – |
| 9 | S-08 Palette festlegen, Art-Bible bestätigen | hoch | C-05 | C-05 |
| 10 | S-09 Eiswagen komplett, mit Stoppuhr (Blockout fertig 05.12., Textur offen) | hoch | S-08 | C-19 |
| 11 | S-11 ACE-Step: Probe-Tracks anhören (erledigt 05.12., klingt gut) | hoch | – | C-20 |
| 12 | S-02 Friend's Pass bei Valve anfragen | hoch | S-01 | C-23 |
| 13 | S-14 Clip-Test (mit Setting-Test) | mittel | S-09 | – |
| 14 | S-13 Steam-Seite: Grafiken, Trailer, Texte | hoch | S-01, S-09 | Texte, C-22 |
| 15 | S-10 Weitere Modelle und Texturen | mittel | S-09 (Zeitmessung) | C-19 |
| 16 | S-12 Funksprüche der Chefin einsprechen | mittel | – | Texte |
| 17 | S-15 Steam-Deck-Messung | mittel | – | C-11, C-30 |
| 18 | S-16 Erfolgsziel festlegen | mittel | – | – |
| 19 | S-18 Entscheidungstag 25.04. | hoch | C-29 | C-29 |

---

## 3. Die Pakete

### Block A: Jetzt anstoßen

#### S-01 Partnerkonto, Gewerbe, Steuer, Namensprüfung · hoch
Review 7.5, Top 10 Nr. 3; Plan-Aufgaben 1.20 bis 1.22.
- Steamworks-Partnerkonto beantragen, App-Gebühr zahlen, Steuer- und Bankangaben.
- Gewerbe anmelden und steuerliche Fragen klären (Kleinunternehmer ja oder nein, Umsatzsteuer).
- Namensprüfung „Two Behind The Wheel“ / „Zwei am Steuer“ (Marke, Steam, Domains).
- **Schaltet frei:** eigene App-ID für Claude (C-14, C-25), Store-Seite (S-13), Valve-Anfrage (S-02).

#### S-04 Testpartner und zehn Testpersonen finden · hoch
Review 10 Frage 11; Plan-Aufgabe 0.12.
- Ein fester Partner mit eigenem Steam-Account für S-03 und die wöchentlichen Runden.
- Zehn Personen, die du nicht täglich siehst, für fünf Duos (S-05). Termine vor dem 15.01. festmachen.

#### S-03 Echter Steam-Test zu zweit · hoch
Review 6.2, 6.4, Top 10 Nr. 1; Plan-Aufgabe 1.18. Wartet auf **C-04** (Netz-Messung).
- Zwei Rechner, zwei Steam-Accounts, über das Internet (nicht im selben Netz). Einladung, Lobby, eine Runde mit voller Gegnerzahl (300).
- Messdatei aus dem Spiel an Claude geben (C-27 wertet aus).
- Notieren: Hat die Einladung geklappt, gab es Ruckler, Abbrüche, Verzögerung beim Gast?
- Ein Abend. Schließt die größte technische Unbekannte.

#### S-07 Konkurrenz anspielen · hoch
Review 4.5, 7.4 Punkt 6, Top 10 Nr. 7; Plan-Aufgabe 0.11.
- Zwei Abende mit Mitspieler: RIGMAROLE, Co-Drive Chaos, Drive Together, TerraTech Legion.
- Pro Spiel drei Notizen: was ist besser als bei uns, was schlechter, was klauen wir nicht. Claude trägt es in GDD Kapitel 2 ein.

### Block B: Bis zum Go/No-Go am 15.01.2027

#### S-05 Fünf fremde Duos spielen lassen · hoch
Review 4.3, 4.5, Top 10 Nr. 2; Plan-Aufgabe 1.19. Wartet auf **C-03** (Fragebogen).
- Fünf Paare, die das Spiel nicht kennen, ohne Erklärung spielen lassen, beobachten, Fragebogen ausfüllen lassen.
- Besonders achten auf: Hat der Schütze zu viel oder zu wenig zu tun? Welche der drei Schützen-Aufgaben (Sorten, Kunden, Überhitzung) macht Spaß, welche nervt? Fahren sie nur noch durch die Horde (Rammen)?
- Danach mit Claude (C-27) **Go oder No-Go** entscheiden. Bereit sein, eine Schützen-Aufgabe zu streichen.
- Empfehlung: größere neue Mechaniken eher danach (Review 4.5). Keine Sperre, du entscheidest.

#### S-06 Wöchentliche Anspiel-Sitzung · hoch
Review 8.3.
- Ein fester Termin pro Woche, an dem du den aktuellen Stand spielst und abnimmst. Neue Mechaniken siehst du dort zuerst. Damit laufen die Prüfungen nicht hinter dem Code her.

#### S-17 Freigaben für Claude · mittel
Review 6.4, 8.1, 3.5. Einmal Ja oder Nein sagen, dann kann Claude loslegen:
- **C-12:** GroveGames.BehaviourTree, Chickensoft LogicBlocks und Phantom Camera entfernen, godot-ai aus dem Export nehmen? (Empfehlung: ja)
- **C-18:** Git LFS nur noch für Musik und Videos? (Empfehlung: ja)
- **C-24:** Umstieg auf Godot 4.8 und .NET 10 nach der ersten 4.8-Fehlerkorrektur, spätestens vor dem 05.03.? (Empfehlung: ja)

#### S-08 Palette festlegen, Art-Bible bestätigen · hoch
Review 8.1, 8.2; Plan-Aufgabe 3.2. Claude liefert den Entwurf in **C-05**.
- Palette in Aseprite festlegen und in `assets\two\quelle\` ablegen.
- Art-Bible lesen und bestätigen oder ändern.

#### S-09 Eiswagen komplett, mit Stoppuhr · hoch
Review 5.5, 8.1, 8.3, Top 10 Nr. 4; Plan-Aufgabe 3.3. Wartet auf **S-08**. Claude macht Blockout und Import in **C-19**.
- Eiswagen von Blockbench bis ins laufende Spiel fertigstellen, mit Textur.
- **Stunden mitschreiben.** Diese eine Zahl kalibriert den ganzen Plan (bisher geschätzt 0,5 bis 1 Tag pro Fahrzeug, 0,5 Tag pro Gegner, ungeprüft).
- Vorher muss die Sicherung der Spiele-Basis stehen (C-26, Frage 12).

#### S-11 ACE-Step: Einrichtung und Probe-Tracks · hoch
Review 3.2, 7.3, 8.1, Top 10 Nr. 5. Claude richtet in **C-20** ein.
- Installationsschritte mit Adminrechten (ROCm oder WSL) selbst bestätigen.
- Drei Probe-Tracks anhören: taugt das für das Spiel?
- Danach Frage 3 (KI-Linie) endgültig beantworten.

### Block C: Bis Steam-Seite und Demo

#### S-02 Friend's Pass bei Valve anfragen · hoch
Review 7.1, 7.5; Plan-Aufgabe 4.2 (vorgezogen). Wartet auf **S-01**. Claude schreibt den Anfragetext in **C-23**.
- Anfrage abschicken, sobald das Konto steht, nicht erst in Phase 4. Ein Nein im April wäre zu spät für die Demo.
- Rückfallplan vorher festlegen (Frage 6).

#### S-14 Clip-Test mit Setting-Test · mittel
Review 5.2, 7.4 Punkt 2; Plan Phase 2. Wartet auf **S-09** (vorzeigbare Bilder).
- Kurze Clips posten und Reaktionen messen; Eiswagen-Setting gleich mittesten (kostet fast nichts).

#### S-13 Steam-Seite: Grafiken, Trailer, Texte · hoch
Review 5.5; Plan-Aufgaben 3.19 bis 3.28. Wartet auf **S-01**, Bildmaterial aus **S-09**.
- Capsule-Grafiken, Screenshots, kurzer Trailer, Beschreibung (Claude entwirft Texte), KI-Offenlegung (Claude entwirft in C-22).
- **So früh wie möglich live schalten**, spätestens 05.03.: Wunschlisten sammeln sich über Zeit, und die öffentliche Seite ist Bedingung für die Fest-Anmeldung.
- Wichtig: Kein Store-Material mit gemini-bild oder Meshy ohne Offenlegung.

#### S-10 Weitere Modelle und Texturen · mittel
Review 5.3; Plan-Aufgaben 3.4 bis 3.6. Wartet auf die Zeitmessung aus **S-09**.
- Für die Demo nur: ein Fahrzeug, Gegnertypen (auch die neuen aus C-08), Arena-Props der Strandpromenade, Oberfläche. Mehr nicht.

#### S-12 Funksprüche der Chefin einsprechen · mittel
Review 7.4 Punkt 4; Plan-Aufgabe 3.15. Claude liefert die Texte.
- Für die Demo selbst einsprechen, der Funkfilter verzeiht viel. Nur Deutsch und Englisch.

#### S-15 Steam-Deck-Messung · mittel
Review 6.2, 6.3; Plan-Aufgabe 1.11. Nur wenn du ein Steam Deck hast oder leihen kannst (Frage 11).
- Bildrate, Ruckeln im 40/45-Hz-Modus, Lesbarkeit. Ergebnis an Claude (C-11, C-30).

#### S-16 Erfolgsziel festlegen · mittel
Review 7.5, Frage 9.
- Eine Zahl für Wunschlisten zum Fest und eine für Verkäufe im ersten Monat. Daran hängen Preis und das Go/No-Go am 25.04.

#### S-18 Entscheidungstag 25.04.2027 · hoch
Review 5.1, 5.5. Claude liefert die Vorlage bis ca. 15.04. (**C-29**).
- Juni-Fest oder Oktober-Fest entscheiden. Bei Juni: Anmeldung vor 23:59 Uhr Pazifik-Zeit absenden. Oktober würde den Early Access auf etwa November schieben.
- Danach Demo bis ca. 10.05. zur Prüfung einreichen.

---

## 4. Die 13 Fragen aus dem Review (Abschnitt 10)

Paket **S-00**. Jede Antwort schaltet Arbeit frei; die Spalte „schaltet frei“ zeigt, welche.

| # | Frage | Empfehlung aus dem Review | Schaltet frei | Bis wann |
| :--- | :--- | :--- | :--- | :--- |
| 1 | **Zeit:** Wie viele Stunden pro Woche hast du bis Juni 2027 wirklich, und wie viele davon für Modelle und Pixel-Art? | – | Kalender im Plan (C-21), ob Juni zu halten ist | diese Woche |
| 2 | **Geld:** Gibt es ein Budget für Capsule-Grafik, Sprecherin, Sprachprüfung oder Komponist? Wie hoch? | – | S-12, S-13, Frage 3 | Dezember |
| 3 | **KI-Linie:** Offen als „mit KI-Werkzeugen gebautes Solo-Spiel“ auftreten, oder „handgemacht“ behalten und die Musik anders beschaffen? | Eine Linie wählen und überall durchziehen. Der Mittelweg (Hinweis da, Text beschönigt) ist der schlechteste | C-22, S-13, Teil von S-11 | nach den Probe-Tracks (S-11) |
| 4 | **Next Fest:** Ist Juni 2027 gesetzt, oder ist Oktober 2027 eine echte Option? | 25.04. als festen Entscheidungstag nehmen | C-01, C-21, S-18 | Dezember |
| 5 | **Umfang Early Access:** Trägst du den Schnitt auf 2 Biome, 2 Fahrzeuge, Deutsch und Englisch mit? Dazu: Replay-Export streichen, Streamer-Modus nach 1.0, Demo-Musik 5 bis 6 Tracks? | Ja | C-21 | vor dem Go/No-Go |
| 6 | **Friend's Pass:** Was gilt, wenn Valve ablehnt oder Auflagen macht? | Remote Play Together plus Duo-Paket | S-02, C-14 | vor S-02 |
| 7 | **Solo-Spieler:** Wie wichtig sind sie dir? Fühlt sich die Solo-Doppelsteuerung nicht gut an, fallen Solo-Modus, Zombiemeister und Duell 1:1 | – | Priorität der Solo-Steuerung | nach S-05 |
| 8 | **Zusatzmodi:** Einverstanden mit „nach 1.0“? Gefällt dir Zombiemeister als dritter Spieler gegen das Duo besser als 1 gegen 1? | Nach 1.0; Meister als dritter Spieler | C-21, GDD 12.1 und 17.2 | vor dem Go/No-Go |
| 9 | **Erfolgsziel:** Welche Zahl wäre ein Erfolg? | – | S-16, Preis, S-18 | vor Steam-Seite |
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
| S-03 Steam-Test | C-04 Netz-Messung |
| S-05 Duo-Tests | C-03 Fragebogen |
| S-08 Palette | C-05 Art-Bible-Entwurf |
| S-09 Eiswagen | C-19 Blockout und Import, C-26 Sicherung |
| S-11 Musik | C-20 ACE-Step-Einrichtung |
| S-02 Valve-Anfrage | C-23 Anfragetext |
| S-18 Entscheidungstag | C-29 Vorlage |

| Claude wartet auf dich | dein Paket |
| :--- | :--- |
| C-27 Auswertung, C-08 neue Gegner, C-28 Rammen | S-03, S-05 |
| C-14 Steam-Härtung, C-25 Upload-Skript | S-01 (App-ID) |
| C-12, C-18, C-24 | S-17 Freigaben |
| C-21 Umfang eintragen | Fragen 4, 5, 8 |
| C-22 KI-Linie | Frage 3 |
| C-26, C-31 | Frage 12 |
