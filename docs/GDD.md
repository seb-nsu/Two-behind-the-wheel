# Zwei am Steuer – Game Design Document (Gesamtstand)

**Stand:** 2. Dezember 2026 (inkl. Entscheidungen vom selben Tag), Ergänzungen bis 5. Dezember 2026 · **Arbeitstitel:** Zwei am Steuer · **Plattform:** PC/Steam (Steam Deck verifiziert als Ziel) · **Preis:** 7,99 $

Dieses Dokument führt zwei Quellen zu einem widerspruchsfreien Stand zusammen:

1. **Ursprüngliches Konzept** vom 29.11.2026 (`docs/quellen/Konzept_Zwei_am_Steuer.pdf`): Pitch, Markt, Setting, Figuren, Fahrzeuge, Gegner, Meta-Fortschritt, Geschäftsmodell, Produktionsplan.
2. **Ausarbeitung** (`docs/quellen/zwei_am_steuer_game_design_tech_spec_export.md`): verfeinerte Mechaniken, Kamera, Technik-Architektur (Godot 4.3+ C#, Steamworks P2P), Produktions-Pipeline, 3-Wochen-Prototyp.

**Regel bei Abweichungen:** Wo die Ausarbeitung eine frühere Idee bewusst ersetzt, gilt die Ausarbeitung. Inhalte, die nur im Konzept stehen, bleiben gültig. Was eine Entscheidung von Sebastian braucht, steht gesammelt in [Kapitel 17 – Entscheidungen und offene Punkte](#17-entscheidungen-und-offene-punkte). Stellen, an denen dieses Dokument eine Lücke vorläufig füllt, sind mit **(Vorschlag)** markiert.

---

## Inhalt

1. [Pitch und Kernversprechen](#1-pitch-und-kernversprechen)
2. [Markt und Konkurrenz](#2-markt-und-konkurrenz)
3. [Setting, Story und Ton](#3-setting-story-und-ton)
4. [Rollen: Fahrer und Schütze](#4-rollen-fahrer-und-schütze)
5. [Bewegung, Drift und Rollentausch](#5-bewegung-drift-und-rollentausch)
6. [Magnet-Greifhaken](#6-magnet-greifhaken)
7. [Waffen, Karten und Synergien](#7-waffen-karten-und-synergien)
8. [Drops, Ressourcen und Status-Kombos](#8-drops-ressourcen-und-status-kombos)
9. [Fahrzeuge](#9-fahrzeuge)
10. [Gegner, Biome und Bosse](#10-gegner-biome-und-bosse)
11. [Run-Struktur und Meta-Fortschritt](#11-run-struktur-und-meta-fortschritt)
12. [Spielmodi](#12-spielmodi)
13. [Viralität und Clip-Momente](#13-viralität-und-clip-momente)
14. [Preis, Geschäftsmodell, Post-Launch](#14-preis-geschäftsmodell-post-launch)
15. [Technik und Produktions-Pipeline](#15-technik-und-produktions-pipeline)
16. [Produktionsplan, Kennzahlen, Risiken](#16-produktionsplan-kennzahlen-risiken)
17. [Entscheidungen und offene Punkte](#17-entscheidungen-und-offene-punkte)
18. [Anhang A: Was die Ausarbeitung ersetzt hat](#anhang-a-was-die-ausarbeitung-ersetzt-hat)
19. [Anhang B: Kamera-Rig (Referenz-Code)](#anhang-b-kamera-rig-referenz-code)
20. [Anhang C: Quellen](#anhang-c-quellen)

---

## 1. Pitch und Kernversprechen

Zwei am Steuer ist ein Survivors-like (Bullet Heaven) für genau zwei Spieler in einem Fahrzeug: Einer fährt, einer schießt, und beide müssen sich jede Sekunde absprechen. Runden dauern 15 Minuten.

**Hook in einem Satz:** Megabonk, aber zu zweit in einem klapprigen Eiswagen. Einer lenkt, der andere ballert, und jedes Kompromiss-Upgrade macht einen von beiden stärker und bringt das Duo in ein taktisches Risiko.

**Kernversprechen**

- **Teamarbeit, die man hört.** Der Fahrer sieht die Gefahr, der Schütze die Ziele. Ohne Reden geht nichts, und genau das liefert Clips und Streams.
- **Builds wie im Bullet Heaven.** Waffen stapeln, Synergien finden, am Ende vom ganzen Bildschirm voller Gegner überrollt werden.
- **Rollentausch als Highlight.** Der Fahrerwechsel ist ein aktiver Dachsprung mit Unverwundbarkeit und Schockwelle, kein Moment der Hilflosigkeit.

**Alleinstellungsmerkmale**

1. **Asymmetrische Rollen** statt vier gleicher Spieler. Andere Fahrzeug-Survivors lassen alle dasselbe tun oder sind Einzelspieler.
2. **Kompromiss- und Duo-Karten:** Machtspitzen mit taktischem Risiko und Karten, die direktes Zusammenspiel belohnen. Jedes Level-up ist eine kurze gemeinsame Entscheidung.
3. **Genau zwei Spieler:** passt zu Paaren, besten Freunden und Couch-Koop. Zwei Käufe pro Gruppe statt vier, dazu Friend's Pass und Remote Play Together.
4. **Humor-Setting mit eigenem Look:** Eiswagen, Rasenmäher-Traktor und Hochzeitslimousine statt Panzer und Endzeit-Karren.

---

## 2. Markt und Konkurrenz

Das Genre ist voll, aber Koop-Survivors mit klar getrennten Rollen sind selten. Der Twist muss im ersten Clip sichtbar sein, sonst geht das Spiel unter den Klonen unter.

**Zielgruppe**

- Paare und Zweier-Freundschaften, die einen Koop-Abend suchen: kurze Runden, niedriger Preis, kein Vorwissen nötig.
- Fans von Megabonk, Brotato und Vampire Survivors, die etwas Neues suchen.
- Streamer-Duos, die ein Spiel brauchen, in dem man viel miteinander redet und streitet.

**Warum das Feld offen ist**

- Seit Mai 2026 gibt es auf Steam den offiziellen Tag „Bullet Heaven“. Das Genre ist etabliert und leichter zu finden.
- Megabonk zeigte 2025, dass ein Solo-Projekt mit klarem Twist (3D) noch über eine Million Kopien in zwei Wochen verkaufen kann.
- Spieler erkennen bloße Brotato- oder Vampire-Survivors-Neuauflagen. Der Twist muss echt sein.
- Couch-Koop und Partyspiele sind eine der wenigen unterversorgten Nischen; Survivors-likes eignen sich gut dafür, aber nur wenige bieten es an.
- Koop-Spiele dominieren weiterhin die meistgespielten Demos und Wunschlisten-Charts.

**Direkte Konkurrenz auf Steam**

| Spiel | Was es ist | Unterschied zu Zwei am Steuer |
| :--- | :--- | :--- |
| RIGMAROLE | Fantasy-Straßenkampf mit Physik, 1–4 Spieler teilen sich einen Kriegswagen | Am nächsten dran. Aber vier Spieler, Aufträge und Erzabbau statt kurzer Bullet-Heaven-Runden. Nutzt KI-Inhalte. |
| Driveloop: Survivors | 3D-Survivors-like mit Kampfauto in der Endzeit, 9,99 $ | Ein Spieler steuert alles, kein Rollen-Split |
| Dungeons & Drivers | Survivors-like mit Fahrzeugen, 1–4 Spieler online, 6,49 $ | Jeder fährt sein eigenes Fahrzeug |
| Co-Drive Chaos | Mehrere Spieler steuern ein Auto durch Horror-Straßen, 2,99 $ | Reines Fahrchaos ohne Builds und Kampf |
| Rogue Tanks | Panzer-Roguelike, 1–4 Spieler | Jeder hat seinen eigenen Panzer |
| Vampire Survivors | Genre-Begründer, seit 2025 mit Koop für vier | Gleichartige Spieler, kein Fahrzeug |
| Can't Drive This | Koop: einer fährt, der andere baut davor die Straße (store.steampowered.com/app/466980) | Asymmetrische Rollen an einem Fahrzeug wie bei uns, aber Party-Rennspiel ohne Builds und Horden |
| Ship of Fools | Koop-Roguelite: zwei verteidigen ein Schiff, Kanonen bemannen, Upgrades pro Run (store.steampowered.com/app/1286580) | Gemeinsames Gefährt plus Run-Fortschritt; Rollen frei statt fest, kein Fahren |
| Earl vs. the Mutants | Steam-App 2292010; beide externen Gutachter (Prüfpaket 11.12.2026) nennen es als nächsten Vergleich | **Noch nicht analysiert:** vor dem EA-Start anspielen und wie TerraTech Legion auswerten |
| Lovers in a Dangerous Spacetime | Couch-Koop: zwei bis vier bemannen Stationen eines gemeinsamen Schiffs | Vorbild für „ein Gefährt, getrennte Aufgaben“; Rollen frei wechselbar, kein Fahren, keine Horden-Builds |
| PlateUp! / Overcooked | Koop-Küchen: Bestellungen unter Zeitdruck, Absprache ist der Spaß | Vorbild für die Kunden- und Lieferaufgaben; dort ohne Fahrzeug und Kampf |
| Mario Kart: Double Dash!! | Zwei pro Kart: einer fährt, einer wirft Items, Tausch per Knopf | Das Rollenpaar mit Platztausch gibt es dort schon; bei uns mit Bullet-Heaven-Builds statt Rennen |
| TerraTech Legion | Fahrzeug-Survivors mit Bausystem (Blöcke an den Wagen bauen), Rammen, gerichtete Waffen; seit 30.04.2026, 9,99 $, Steam ca. 82–86 % positiv, höchstens 4.181 Spieler gleichzeitig | Nur Einzelspieler, kein Koop, kein Rollen-Split, ernstes Sci-Fi-Setting. Beim Fahrgefühl der nächste Verwandte |

**Folgerung:** Ein gemeinsames Fahrzeug ist nicht neu (RIGMAROLE, Co-Drive Chaos). Neu ist die Kombination aus genau zwei festen Rollen, Rollentausch, Kompromiss-Karten und klassischem Bullet-Heaven-Fortschritt. Vor Produktionsstart sollten RIGMAROLE und Co-Drive Chaos angespielt werden, um den Abstand zu prüfen.

**Lehren aus TerraTech Legion** (Analyse vom 04.12.2026: [docs/analysen/terratech-legion.md](analysen/terratech-legion.md))

TerraTech Legion zeigt, dass „Survivors im Fahrzeug mit Rammen“ trägt und bei 9,99 $ Käufer findet. Es hat keinen Koop; die Nische „einer fährt, einer schießt“ bleibt frei. Seine Wertungen liefern eine Checkliste, was gelobt und was verrissen wird:

| Bei TerraTech Legion | Folge für Zwei am Steuer | Kapitel |
| :--- | :--- | :--- |
| Rammen und gerichtete Waffen sind das meistgelobte Fahrgefühl | Rammen bleibt Kernwerkzeug; Schussfelder als Fahrzeugeigenschaft beibehalten | 5, 9 |
| Häufigste Kritik: zu viele Freischaltungen verwässern den Zufallspool, kein Filter | Sperrliste für den Kartenpool im Meta | 7.2, 11.4 |
| Meta-Fortschritt galt nur pro Pilot, musste nachgepatcht werden | Fortschritt gilt von Anfang an für alle Fahrzeuge | 11.4 |
| Meta-Upgrades als kleine Prozent-Boni gelten als Grind | wenige, spürbare Freischaltungen statt „+2 %“ | 11.4 |
| Planeten unterscheiden sich fast nur in der Farbe; versteckte Gefahren | jedes Biom mit eigener Fahrregel, Gefahren klar lesbar | 10.2 |
| Mehrere Verrisse: „Die Demo war besser als die Vollversion“ | Demo zeigt nichts, was der EA-Start nicht hält | 14 |
| Zeitlimit beendet Läufe, gerade wenn der Bau steht | Rundenende ist ein Höhepunkt (Boss, Final-Sprint), kein Abbruch | 11.2 |
| Bausystem wird nicht erklärt | diegetisches Onboarding ist Pflicht, nicht Kür | 11.3 |
| Pilot mit eigenem Fahrzeug als DLC für 4,99 $, neues Biom gratis | Vorbild für Erweiterungen nach 1.0 | 14 |


---

## 3. Setting, Story und Ton

Zwei Aushilfen eines Lieferdienstes müssen ihre Ware durch eine Ferienregion bringen, die über Nacht von Kreaturen überrannt wurde. Der Ton ist komisch und leicht absurd, nie düster.

**Die Geschichte in drei Sätzen:** Die Firma *Speedy Späti* liefert alles, überall, immer. Seit ein Meteorit an der Küste eingeschlagen ist, mutieren Möwen, Strandkrabben und Gartenzwerge zu Horden. Die Chefin schickt euch trotzdem los, denn der Kunde ist König.

**Figuren**

- **Die zwei Aushilfen:** die Spielfiguren. Sie springen beim Rollentausch über das Dach und tauschen die Plätze.
- **Die Chefin:** meldet sich per Funkgerät mit absurden Zusatzaufträgen und Kommentaren zu euren Missgeschicken (gespeist vom Blame-Tracker, siehe 15.3). Eingesprochen von Menschen.
- **Der Kunde:** Finalboss, ein riesiger Mutant, der seine Bestellung will.
- **Der Ordnungsamt-Inspektor:** Elite-Gegner, der erscheint, wenn ihr einen Lieferstopp ignoriert.

**Look:** Voxel-Low-Poly aus Blockbench mit kräftigen Farben der 32er-Palette und gut lesbaren Silhouetten, dazu die PS1-Effekte (Vertex-Wackeln, 15-Bit-Farbe, niedrige Auflösung): günstig zu produzieren und auf schwacher Hardware lauffähig (entschieden 08.12.2026). Gemeinsame 32-Farben-Master-Palette, Texturen in 64×64 bzw. 128×128 px. Der finale Feinschliff aller Modelle ist Handarbeit, damit der Stil eigen bleibt (zur Rolle von KI im Blockout siehe 15.5).

**Sound:** Surf-Rock und Schlager-Parodien, die mit der Gefahr lauter werden. Hupen, Bimmeln und das Funkgerät der Chefin (Walkie-Talkie-Filter). Retro-SFX werden synthetisch erzeugt. Trackliste, Stilrahmen pro Biom und ACE-Step-Prompts: [MUSIKLISTE.md](MUSIKLISTE.md).

---

## 4. Rollen: Fahrer und Schütze

Der Fahrer entscheidet, wo das Fahrzeug ist, der Schütze, was es trifft. Beide Rollen haben eigene Werkzeuge, damit keiner nur Beifahrer ist.

| | Fahrer | Schütze |
| :--- | :--- | :--- |
| **Steuert** | Gas, Bremse, Lenkung, Drift, Hupe | Zielen und Feuern mit Hauptwaffe, Sonderwaffe auslösen, Magnet-Greifhaken |
| **Sieht besonders** | Gefahrenpfeile am Bildschirmrand, Straßenzustand | Gegner-Lebensbalken, Schwachstellen von Bossen |
| **Eigene Aktion** | Rammen, Driften (schleudert Gegner weg), Drift-Turbo | Greifhaken (ziehen, werfen, verankern, XP ansaugen), Nachladen, Waffe wechseln |
| **Ressource** | Treibstoff (geteilt mit dem Fahrzeug, siehe 8) | Ladung der Sonderwaffe (lädt über Zusammenspiel, keine Munition, siehe 4.3) |
| **Gamepad** | linker Stick lenken, Trigger Gas/Bremse | rechter Stick zielen, rechter Trigger feuern, linker Trigger Greifhaken |
| **Maus + Tastatur** | WASD | Maus zielen, linke Taste feuern, rechte Taste Greifhaken |

**Gemeinsame Aktionen:** Rollentausch anfragen/bestätigen, Level-up-Karten wählen, Sonderkarte zünden (beide drücken gleichzeitig Hupe/Ultimate).

**Auto-Feuer:** Wie im Genre üblich schießen die meisten Waffen automatisch. Der Schütze steuert eine zielbare Hauptwaffe, den Greifhaken und die Sonderwaffe. So bleibt er beschäftigt, ohne dass das Spiel zum reinen Twin-Stick-Shooter wird.

**Automatik-Waffen hängen an der Fahrt (Bot-Test 03.12.2026):** In der Bot-Simulation war Stehenbleiben die stärkste Taktik, weil die Automatik-Waffen den Mob am Stand zerlegten. Seit 04.12.2026 drehen die Waffelräder deshalb nur bei Fahrt voll (im Stand 15 %), und die Feuerspur der Flammenwaffel entsteht nur in Bewegung. Danach überlebt ein stehender Wagen im Bot-Test keine Minute mehr. Entschieden 04.12.2026: Auch die übrigen Automatik-Waffen hängen an Fahrmanövern. Die Streuselkanone sprüht nur beim Driften (erste Salve sofort beim Einlenken), der Lautsprecher knallt beim Zünden des Drift-Turbos (9 m, 1,5 s Betäubung), Feuer entsteht nur in Fahrt. Gutes Fahren wird so stärker, ohne neue Tasten.

### 4.1 Aufgaben des Schützen (entschieden 04.12.2026)

Sebastians Test und die Bot-Simulation (Aufgabe 3.16) zeigten: Gutes Zielen zählt, aber „nächsten Gegner anvisieren und Taste halten“ ist zu wenig. Der Schütze bekommt deshalb im Eiswagen drei zusätzliche Aufgaben:

| Aufgabe | Wie | Warum |
| :--- | :--- | :--- |
| **Eissorten wechseln** | Drei Sorten (Erdbeere, Pistazie, Blaubeere), jede mit Farbe und Form (Dreieck, Quadrat, Kreis; seit 11.12.2026, auch für Farbsehschwäche), Wechsel per Taste (E, Mausrad bzw. Steuerkreuz rechts); in der Solo-Doppelsteuerung wechselt die Sorte automatisch passend zum Ziel (entschieden 04.12.2026, docs/SOLO-PRUEFUNG.md). Zwerge tragen ab Minute 1 farbige Mützen und kommen in Trupps einer Farbe. Passende Sorte trifft normale Gegner mit ×1,5, falsche mit ×0,75 (seit 19.12.2026, vorher ×2/×0,5, KI-Gutachten 18.12.: Faktor 4 zwang zum Dauerwechseln); Bosse bleiben bei ×2/×0,5; graue Mützen normal. | ständige kleine Entscheidungen, Lesen des Mobs |
| **Bestellungen durch die Klappe** | Kunden stehen verteilt in der Arena und wollen eine bestimmte Sorte (Geduldsbalken 25 s). Richtige Sorte zugeworfen: Trinkgeld, 12 XP, 8 % Tank. Falsche Sorte kostet 8 s Geduld. | zwingt zur Absprache mit dem Fahrer („bring mich zum Kunden“), verhindert Stehenbleiben |
| **Überhitzung mit aktivem Nachladen** (seit 19.12.2026 nur mit Karte) | Mit der Kompromiss-Karte Überdruck-Ventil (+40 % Feuerrate) überhitzt Dauerfeuer nach etwa 4 s. Im grünen Bereich abdrücken kühlt sofort und gibt 4 s +30 % Schaden, daneben klemmt der Werfer. Ohne die Karte bleibt der Werfer kalt (zweites ChatGPT-Gutachten, Punkt 10: Schütze überladen). | Rhythmus statt Taste halten, als freiwilliges Risiko |

Bot-Test mit den neuen Aufgaben (16 Runden): Ein Schütze, der Sorten und Kunden nutzt, schafft 1.955 Kills und bedient 14,2 Kunden pro Runde. Ein gut zielender Schütze ohne Sorten und Kunden schafft 738 Kills und verpasst fast alle Kunden (Stand `tools/Simulation/out/bericht.md`). Solo-Doppelsteuerung siehe `docs/SOLO-PRUEFUNG.md`.

### 4.2 Schützen-Aufgabe je Fahrzeug (Vorschlag)

Jedes Fahrzeug bekommt eine eigene, zum Thema passende Nebenaufgabe für den Schützen, damit ein Fahrzeugwechsel auch für ihn etwas ändert.

| Fahrzeug | Nebenaufgabe des Schützen (Vorschlag) |
| :--- | :--- |
| Eiswagen | Eissorten und Bestellungen (siehe 4.1) |
| Rasenmäher-Traktor | **Gebaut (07.12.2026), Schützen-Wahl seit 19.12.2026 (ChatGPT-Gutachten 18.12., Punkt 23):** Grasfangkorb. Gemähtes und Gerammtes füllt den Korb, zu voll verstopft das Mähwerk. Der Schütze entscheidet, was aus dem Schnittgut wird: **Mulch sofort** (Sortentaste tippen: Wolke auf den Zielpunkt, blendet kurz, bremst lange, bedient Kleingärtner darin), **Heuballen** (Taste halten: der ganze Korb wird gepresst und rollt beim Loslassen als Ballen durch eine Gasse, Schaden nach Füllung) oder **Lieferung** (aufbewahren: nah an einem Kleingärtner vorbei gibt es eine Portion mit 2 Trinkgeld und Ladung extra, auf die Gefahr, dass der Korb vollläuft). |
| Pizza-Roller | **Gebaut als Greybox (08.12.2026):** Pizza-Ofen im Beiwagen backt alle 4,5 s eine Pizza (höchstens 3), fertige kühlen in 28 s ab. Die Sortentaste wirft die älteste als Frisbee nach rechts; Besteller an der Haustür wollen irgendeine Pizza, heiß geliefert gibt es Trinkgeld und Ladung extra. Gegner auf der Bahn fangen die Pizza ab, kalte Pizzen sind also auch Wurfgeschosse. |
| Hochzeitslimousine | **Gebaut (07.12.2026):** Gaben Rosen, Reis, Konfetti statt Eissorten. Hochzeitsgäste am Straßenrand wollen eine Gabe; geworfen wird nur nach hinten aus dem Schiebedach, Reis lässt Gegner ausrutschen. |
| Müllwagen | **Gebaut als Greybox (07.12.2026):** Mülltrennung am Förderband. Reste von Gegnern, die nah am Wagen sterben oder gerammt werden, laufen über ein Band und fallen im Takt (1,4 s) in die Tonne, deren Klappe der Schütze offen hat (gelb, grün = Glas, blau = Papier, wie die Mützen; Taste wie der Sortenwechsel, solo automatisch). Richtig sortiert lädt die Pressladung, jeder zehnte Fehlwurf ruft das Ordnungsamt. Statt Eiskunden wollen Anwohner ihre Tonne in einer Farbe geleert haben; wegen des Schussfelds vorn muss der Fahrer die Nase hindrehen. Grau aus dem Vorschlag wurde Grün, damit die drei Mützenfarben passen. |
| Feuerwehr-Oldtimer | **Gebaut als Greybox (08.12.2026), Düsen seit 19.12.2026 (ChatGPT-Gutachten 18.12., Punkt 23, ersetzt das Pumpen im Takt):** Die Pumpe füllt den Druck von selbst, der Schütze wählt mit der Sortentaste, wofür er ihn ausgibt: **breit** (Fächer aus drei Strahlen, viel Schub, wenig Schaden: freiräumen), **gebündelt** (ein Strahl, weiter, gut 1,6-facher Schaden, kaum Schub, löscht fast dreimal so schnell: gefährliche Einzelgegner und Lauben) oder **Stoß** (spritzt nicht, lädt schneller und entlädt ab halbem Druck den ganzen Druck als Schwall im Kegel, der betäubt und weit schiebt). Statt Eiskunden brennen Gartenlauben, die alle 7 s einen Feuer-Zwerg (Böller-Zwerg) ausspucken, bis der Strahl sie löscht. Solo wählt die Automatik die Düse. |
| Fahrschulwagen | **Gebaut (08.12.2026):** Der Schütze ist der Fahrlehrer. Der Prüfungsbogen nennt alle 8–13 s die nächste Ansage (Links, Rechts, Stopp); der Schütze hält das Schild mit der Sortentaste hoch, wenn es passt (sonst verfällt die Ansage nach 8 s ohne Strafe). Dann hat der Fahrer 4 s: gut 60° in die Richtung drehen bzw. aus der Fahrt anhalten. Befolgt = Prüfungspunkt: 2 Trinkgeld, 10 XP, 12 % Ladung, zählt wie ein bedienter Kunde (Kette). Falsch herum oder zu spät zählt nicht. Ein Stopp, bei dem der Fahrlehrer selbst bremsen musste (Doppelpedal), zählt nicht. Kunden gibt es im Fahrschulwagen nicht; solo hält die Automatik das Schild sofort hoch. |

### 4.3 Sonderwaffe je Fahrzeug (entschieden 06.12.2026)

Jedes Fahrzeug hat eine eingebaute Sonderwaffe mit Ladung. Sie lädt **nicht über Zeit und nicht über Aufsammeln**, sondern über Zusammenspiel: Abschüsse, erfüllte Schützen-Aufgaben und vor allem abgeschlossene Lieferstopps. Die Abwürfe in der Arena bleiben so für Fässer und Co. **Der Schütze feuert** (Y bzw. Q), **beide sehen die Ladeanzeige**. So sprechen Fahrer und Schütze den Moment ab, etwa wenn eine Gruppe am Lieferstopp hängt. Die Waffe passt jeweils zur Schützen-Aufgabe des Wagens (4.2).

| Fahrzeug | Sonderwaffe | Lädt besonders über | Stand |
| :--- | :--- | :--- | :--- |
| Eiswagen | **Eiskugel:** riesige Kugel im Bogen auf die Zielstelle (bis 32 m), Explosion mit Flächenschaden (90 Schaden, 7 m Radius, Rückstoß). Überlebende frieren 2 s ein und zersplittern, wenn der Fahrer sie rammt. | Lieferstopp 50 %, bedienter Kunde 8 %, Abschuss 0,4 % (Elite 3 %, Boss 25 %); eigene Kills laden nicht. Bot-Test: etwa ein Schuss alle 45 s, knapp 20 % der Kills | gebaut (06.12.2026) |
| Müllwagen | **Pressladung:** der Wagen presst die gesammelten Gegnerreste zu einem Block und schießt ihn nach vorn (passend zum Schussfeld). Der Block rollt 34 m durch die Reihe (3,6 m breit, 80 Schaden je Gegner, drückt zur Seite) und zerfällt am Ende (4,5 m, 40 Schaden). | richtig sortiertes Teil 2 %, geleerte Tonne 8 %, Lieferstopp 50 %; Kills laden nicht. Bot-Test: etwa alle 50 s | gebaut (07.12.2026), Werte geschätzt |
| Rasenmäher-Traktor | **Heuballen-Walze:** aus dem Grasfangkorb gepresster Heuballen, rollt in Zielrichtung 38 m (3,4 m breit, 75 Schaden), walzt platt, schiebt Überlebende vor sich her und zerplatzt am Ende zu einer großen Schnittgut-Wolke. | geleerter Korb (voll 30 %), Kleingärtner 8 %, Lieferstopp 50 %. Bot-Test: etwa alle 65 s | gebaut (07.12.2026), Werte geschätzt |
| Pizza-Roller | **Familienpizza:** riesige Pizza zur Seite, prallt bis zu 14-mal von Gegner zu Gegner (60 Schaden, nächster Gegner in 10 m). | heiße Lieferung 28 %, kalte 13 %, Lieferstopp 50 %; Kills laden nicht. Bot-Test: etwa alle 100 s | gebaut (08.12.2026), Werte geschätzt |
| Hochzeitslimousine | **Brautstrauß:** fliegt nach hinten aus dem Schiebedach (bis 24 m); alle Gegner in 9 m stürzen sich darauf, balgen sich 3,5 s, stehen still und lassen sich überfahren. | Hochzeitsgast 18 %, Dosenketten-Kill 0,6 %, Lieferstopp 50 %. Bot-Test: etwa alle 70 s | gebaut (07.12.2026), Werte geschätzt |
| Feuerwehr-Oldtimer | **Löschschaum-Flut:** Kegel 15 m in Zielrichtung, schiebt alles weg, 4 s rutschig gebremst, löscht Lauben im Kegel und füllt den Wasserdruck. | gelöschte Laube 28 %, Lieferstopp 50 %. Bot-Test: etwa alle 70 s | gebaut (08.12.2026), Werte geschätzt |
| Fahrschulwagen | **Pylonen-Parcours:** sieben Leitkegel (1,7 m Abstand, also gut 10 m Reihe) quer zur Wurfrichtung, bis 22 m weit (außerhalb des Schussfelds 12 m voraus). Sie halten 14 s und lassen keinen Gegner durch; wer sich daran drückt, nutzt sie ab, Schwergewichte (Boss und Co.) werfen sie um. Fährt der Wagen einen Kegel um, fliegt der als Geschoss weiter (50 Schaden für alles auf dem Weg). | befolgte Ansage 12 %, Lieferstopp 50 %; Kills laden nicht. Bot-Test: etwa alle 145 s (der Bot legt sie nur vor dichte Pulks) | gebaut (08.12.2026), Werte geschätzt |

**Mit Karten:** Der Überladene Kondensator verdoppelt auch die Ladung der Eiskugel, der Rammbock-Nachlader füllt sie nach 12 Ramm-Kills. Ist der Sahne-Mörser (7.1) zusätzlich montiert, feuert ein Druck zuerst die geladene Eiskugel, sonst den Mörser.

**Kommunikation:** Pings per Knopfdruck („Hier lang“, „Achtung hinten“, „Tanken!“) für Spieler ohne Sprachchat (gebaut 11.12.2026: Steuerkreuz links/unten/oben bzw. 1/2/3, Symbol über dem Wagen und auf der Minikarte). Der eigentliche Spaß entsteht im Sprachchat oder auf der Couch.

---

## 5. Bewegung, Drift und Rollentausch

**Design-Grundsatz:** Koop-Chaos soll lustig bleiben und nicht in Frust oder Motion Sickness kippen. Deshalb gibt es keine Mechanik, die einem Spieler aktiv die Steuerung ruiniert.

### 5.1 Arcade-Drift und Boost

- Hohe Bodenhaftung, kein Simulations-Rutschen.
- Hält der Fahrer die Drift-Taste beim Lenken, bricht das Heck kontrolliert aus, die Ramm-Hitbox wird breiter und Gegner werden weggeschleudert.
- Nach 1,5 s Driften zündet beim Loslassen ein **2 s Turbo-Schub** (immun gegen Verlangsamung).

### 5.2 Dachsprung-Dodge (freiwilliger Rollentausch)

- **Auslösung:** Ein Spieler drückt die Tausch-Taste, 1,5 s lang erscheint ein Signal-Icon über dem Fahrzeug. Bestätigt der Partner (im Couch-Koop direkt), springen beide Figuren über das Dach und tauschen die Plätze.
- **Effekt:** 0,8 s Fassrollen-Sprung in Lenkrichtung, +35 % Tempo, 0,6 s Unverwundbarkeit. Beim Aufsetzen Druckwelle mit 5 m Radius: sprengt Kleingegner weg und löscht feindliche Projektile.
- **Abklingzeit:** 12 s.
- **Technik:** Der Host ordnet die beiden Peers dynamisch dem Fahrer- bzw. Schützen-Slot zu (siehe 15.2).

### 5.3 Lieferstopp (alle 4 Minuten)

Boxenstopp-Zone und Drive-Thru-Zone der Ausarbeitung sind **eine** Zone beim Kunden, der *Lieferstopp*. So hat jede Etappe genau ein klares Ziel.

- Eine blinkende Zone erscheint auf der Karte, ein Pfeil am Bildschirmrand zeigt dorthin.
- **Einfahren:** Die Rollen werden sofort automatisch getauscht (mit Dachsprung-Animation, ohne Abklingzeit zu verbrauchen).
- **15 s in der Zone halten** (bis 06.12.2026: 20 s, gesenkt nach Bot-Simulation): Lieferung erfüllt. Trinkgeld, +25 % Reparatur, Tank auf 100 % und eine Gratis-Upgrade-Kiste.
- **Ignorieren:** Rollen bleiben, die Lieferung fällt aus (kein Trinkgeld, kein Tank), und ein Elite-Gegner (*Ordnungsamt-Inspektor*) erscheint.
- **Abwechslung (gebaut 11.12.2026, Gutachten Punkt 19):** Stopp 1 ist immer der Boxenstopp oben. Die Stopps 2 und 3 sind in zufälliger Reihenfolge eine **Durchfahrt** (Drive-Thru: drei kleinere Tore, 6 m, 22 m hintereinander im Slalom, einfach durchfahren, nicht halten; Belohnung wie oben) und eine **Wahl** (zwei Zonen in verschiedenen Richtungen: gelb die *Werkstatt* mit 60 % Reparatur und vollem Tank, aber ohne Kartenwahl; türkis die *Großbestellung* mit vollem Tank, zwei Kartenwahlen und 15 Trinkgeld extra, aber ohne Reparatur). Die erste Zone, in die der Wagen fährt, gilt; die andere verschwindet. Rollentausch beim Einfahren bzw. am ersten Tor.

### 5.4 Umgebung und Arenagrenzen

- **3-Stufen-Kollision:**
  1. *Leicht zerstörbar* (Zäune, Schirme, Mülleimer): zersplittern ohne Tempoverlust.
  2. *Mittlere Hindernisse* (Buden, Hecken): werden beim Driften oder im Turbo ohne Widerstand durchbrochen.
  3. *Schwere Ankerpunkte* (Poller, Felsen): sauberes Abgleiten, dienen als Greifhaken-Anker.
- **Arenen:** mittelgroß (350 × 350 m), keine Sackgassen. Außenkanten haben **Katapult-Rampen**, die das Fahrzeug mit Turbo zurück Richtung Zentrum schleudern.

### 5.5 Kamera

- Perspektiv-Kamera, FOV 45°, keine Gierdrehung (Y = 0°), damit die Stick-Achsen auf 16:9 intuitiv bleiben.
- Zwei Neigungen: **−52°** (3/4-Ansicht, mehr Plastizität, Standard) und **−70°** (steiles Top-Down, weniger Parallaxe beim Greifhaken-Zielen). Im Prototyp per `F1` umschaltbar, im fertigen Spiel als Option „Kamera: Schräg / Steil“ in den Einstellungen.
- Kamera folgt dem Fahrzeug mit Look-Ahead in Fahrtrichtung (Fahrer) und in Zielrichtung (Schütze) und zoomt bei hohem Tempo heraus.
- Zielen: Maus-Raycasts schneiden eine horizontale Ebene auf Turmhöhe (Y = 1,0 m), sodass Schüsse unabhängig vom Kamerawinkel parallel zum Boden fliegen.
- Referenz-Implementierung: [Anhang B](#anhang-b-kamera-rig-referenz-code).

---

## 6. Magnet-Greifhaken

Aktive Sekundärfunktion des Schützen. Rechte Maustaste bzw. linker Gamepad-Trigger, Reichweite 18 m, großzügiger Soft-Lock auf interagierbare Objekte. XP-Drops sammelt das Fahrzeug selbst ein, der Schütze muss nicht „aufsammeln“.

- **Objekt-Schleuder:** greift explosive Fässer, Kanister, Kühlboxen, Wasserbälle, Sonnencreme oder Gegner. Seit 06.12.2026 (Sebastians Testlauf) sind Packen und Werfen zwei Drücke: Das gepackte Stück hängt außen am Wagen (links, rechts oder hinten; vorn sitzt die Stoßstangen-Bombe) und explodiert bei Feindkontakt (scharf erst nach 1 s Schonfrist). Der Fahrer belädt die drei Plätze auch durch Drüberfahren, der Schütze wirft. Der nächste Druck wirft es im Bogen genau auf den Zielpunkt (4–32 m); Werfen hat dabei Vorrang vor neuem Greifen (Sebastian, 06.12.2026). Gamepad: Zielhilfe in Stickrichtung.
- **Stoßstangen-Bombe:** Beim Packen 1,5 s gedrückt halten (oder mit Ladung 0,7 s halten) heftet das Fass vorne an die Stoßstange. Beim nächsten Ramm-Treffer detoniert es mit doppeltem Flächenschaden, ohne Selbstschaden.
- **Panzerbrecher und Abschüttler:** reißt gepanzerten Gegnern (z. B. Strandkrabben) den Panzer ab oder dreht sie um 180° für Ramm-Treffer. Reißt Klammer-Kraken vom Fahrzeug und schleudert sie weg.
- **Anker-Schwung (Koop-Physik):** Greift der Schütze einen unbeweglichen Anker (Laterne, Fels, Poller), während der Fahrer einlenkt, schwingt das Auto in einer engen 180°-Kurve herum und fegt mit dem Heck durch Gegnermassen.
- **XP-Staubsauger:** kurzes Antippen ohne Ziel saugt alle XP-Drops in einem 12-m-Kegel an.
- **Tank anzapfen:** Unter 15 % Treibstoff kann der Schütze Wracks und Elites anzapfen (+15 % Tank).

---

## 7. Waffen, Karten und Synergien

### 7.1 Waffen

Bis zu **sechs Waffen** gleichzeitig, montiert an Dach, Seiten, Front und Heck. Jede Waffe hat **fünf Stufen**. Auf Stufe 5 plus passendem Passiv-Modul folgt die **Waffen-Evolution**.

| Waffe | Platz | Wirkung |
| :--- | :--- | :--- |
| Softeis-Werfer (Start) | Dach, zielbar (Hauptwaffe) | Verlangsamt und schadet |
| Waffelrad | Seiten, automatisch | Kreisende Sägeblätter aus Waffeln |
| Streuselkanone | Heck, automatisch | Flächenschaden hinter dem Fahrzeug |
| Sahne-Mörser | Dach, Sonderwaffe (zusätzlich zur eingebauten, 4.3) | Große Explosion an der Zielstelle |
| Lautsprecher | Dach, automatisch | Schockwelle im Takt der Musik, betäubt |
| Frontschild | Front, passiv | Mehr Rammschaden, weniger Schaden beim Aufprall |

**Evolutionen (je zentrale Waffe eine, gebaut 19.12.2026)**

| Waffe (Stufe 5) | Passiv-Modul | Evolution | Familie (7.4) |
| :--- | :--- | :--- | :--- |
| Waffelrad | Turbo-Modul | **Flammenwaffel:** zieht eine Feuerspur, Feuer auf Öl gibt Fettbrand | Explosionen |
| Softeis-Werfer | Kühlbox | **Hirnfrost-Kanone:** friert Gegner ein, Zersplittern beim Rammen | Frost und Rammen |
| Streuselkanone | Driftreifen | **Regenbogen-Spur:** Driften hinterlässt Streusel am Boden, die bremsen und verletzen; +60 % Streusel-Schaden | Drift |
| Sahne-Mörser | Knallzucker | **Sahne-Streubombe:** jede Granate zerplatzt in vier Nachzügler rund um den Einschlag | Explosionen |
| Lautsprecher | Glockenspiel | **Bimmel-Bass:** knallt im Takt der Bimmel, vier größere Schockwellen pro Melodie (nur Eiswagen, ab Runde 2) | Bimmel |
| Greifhaken (Katapult) | Schrottsammler | **Abrissbirne:** Geworfenes prallt 6 m weiter und schlägt ein zweites Mal ein | Greifhaken |

Die Passiv-Module nennen ihre Evolution nicht im eigenen Text; den Hinweis „→ Evolution: …“ setzt die Kartenwahl selbst darunter.

**Evolutions-Kiste** (Belohnung des 1. Bosses): hebt eine Waffe eurer Wahl sofort auf Stufe 5 oder liefert das passende Passiv-Modul. Die Evolutions-Bedingung bleibt bestehen, die Kiste bringt euch nur schneller hin.

### 7.2 Level-up und Kartenwahl

- Bei jedem gemeinsamen Level-up läuft das Spiel **6 s lang mit 90 % Zeitlupe** (Bullet-Time mit Countdown), drei Karten erscheinen.
- **Bedenkzeit (Prüfpaket 11.12.2026, gebaut):** Die erste Kartenwahl einer Runde läuft ohne Uhr, das Spiel steht still, bis beide gewählt haben (bei Uneinigkeit entscheidet dann der Kapitän). Danach gilt die Einstellung „Bedenkzeit“: 6 s (Standard), 12 s oder ohne Uhr. Online gilt die Einstellung des Gastgebers. Jede Karte, die zu einer noch offenen Evolution gehört, nennt diese Evolution („→ Evolution: …“).
- **Takt (19.12.2026, zweites ChatGPT-Gutachten Punkt 17):** Höchstens eine Kartenwahl alle 22 s Spielzeit (die erste sofort). Level-ups, Lieferstopps und Funk-Aufträge dazwischen werden gesammelt; liegen beim Öffnen zwei bereit, ist es eine **Doppel-Aufwertung**: Die gewählte Karte zählt zweimal (Sonderkarten und Karten ohne freie Stufe einmal, der Rest wartet). Bots wählen so alle 29 statt 20 s, ohne über die Runde weniger Aufwertungen zu bekommen.
- **Einigkeit:** Wählen beide dieselbe Karte, rastet sie sofort ein und gibt +10 % Bonus-XP („Teamgeist!“).
- **Uneinigkeit:** Nach 6 s entscheidet das **Kapitäns-Token**. Dessen Besitzer bekommt seinen Wunsch, danach wechselt das Token sofort zum Partner. Das gilt auch für Kompromiss-Karten: Der Kapitän darf eine Kompromiss-Karte durchdrücken. Die einzige Bremse ist das Veto des Partners.
- **Veto:** Jeder Spieler kann einmal pro Run eine unpassende Karte aus der Auswahl streichen.
- **(Vorschlag) Sperrliste:** Im Meta (11.4) lassen sich freigeschaltete Karten dauerhaft aus dem Pool nehmen, damit der Pool mit wachsender Freischaltung nicht verwässert (häufigste Kritik an TerraTech Legion, siehe Kapitel 2).

### 7.3 Kartentypen

**Design-Regel:** Kompromiss-Karten erzeugen Machtspitzen gegen **taktische Risiken** (Treibstoffverbrauch, erlittener Schaden, Ölspuren usw.). Nachteile, die aktiv die Steuerung verschlechtern (wackelndes Zielen, träge Lenkung, blockierte Sicht), sind gestrichen.

| Typ (Farbe) | Mechanik | Beispiele |
| :--- | :--- | :--- |
| **Standard-Module** (Weiß/Blau) | Klassischer Ausbau: neue Waffen, Waffenstufen, Passiv-Module. Kein Nachteil, dafür schwächer. | Waffen und Stufen aus 7.1, Passiv-Module wie Turbo oder Kühlbox |
| **Kompromiss-Karten** (Gelb/Schwarz) | Hohe Machtspitze mit taktischem Risiko. Gewählt wie jede Karte (Einigkeit oder Kapitäns-Token, siehe 7.2). | siehe Tabelle unten |
| **Duo-Synergie-Karten** (Grün) | Belohnen direktes Zusammenspiel von Fahrer und Schütze. | **Drift-Scharfschütze:** +100 % Krit-Schaden für den Schützen, solange der Fahrer driftet.<br>**Rammbock-Nachlader:** Alle 12 überfahrenen Gegner laden die Sonderwaffen (Eiskugel und Sahne-Mörser) sofort nach.<br>**Greifhaken-Katapult:** Herangezogene Objekte explodieren mit doppeltem Radius. |
| **Chaotische Sonderkarten** (Gold/Lila, ca. 10 % Chance) | Einmalige Notfall-Trumpfkarte im Spezial-Slot. Zündet, wenn **beide gleichzeitig** Hupe/Ultimate drücken. | **Die Heilige Handgranate von Speedy Späti:** 3 s Engelschor, Unverwundbarkeit, alle sichtbaren Gegner werden zu XP-Eis am Stiel.<br>**Finanzamt-Luftschlag:** Riesiger Kassenbon-Stempel trifft den stärksten Boss und lässt Trinkgeld regnen.<br>**Zuckerschock-Overdrive:** 10 s unendlich Treibstoff, +80 % Feuerrate, doppeltes Tempo, danach 3 s „Fresskoma“ (langsames Rollen, heilende Donuts).<br>**Geister-Abschleppwagen:** verhindert einmalig 0 HP, zieht das Wrack 5 s mit Mach 2 durch die Horde und repariert 40 % HP. |

**Kompromiss-Karten (aktueller Pool)**

| Karte | Vorteil | Risiko |
| :--- | :--- | :--- |
| Frittenfett-Einspritzung | Fahrer: +35 % Tempo und Drift-Boost; Schütze: +50 % Feuerschaden | zieht eine brennbare Ölspur, +25 % Spritverbrauch (bis 11.12.2026 längerer Bremsweg; gestrichen, weil das gegen den Grundsatz „keine Mechanik ruiniert die Steuerung“ aus Kapitel 5 verstieß) |
| Offenes Verdeck | Schütze: +50 % Krit-Chance und 360°-Sicht | Fahrzeug nimmt +25 % Kollisionsschaden |
| Überladener Kondensator | Sahne-Mörser und eingebaute Sonderwaffe laden doppelt so schnell | 4 % Treibstoff pro Mörser-Schuss |
| Zweiter Tank (aus dem Konzept, bleibt) | doppelte Reichweite (Tankgröße) | eine Waffen-Halterung weniger |
| Schwerer Unterboden (aus dem Konzept, neuer Nachteil) | Rammen schadet doppelt | +30 % Treibstoffverbrauch (ersetzt „Sicht nach hinten blockiert“) |
| Kettenreaktion (19.12.2026) | Wer durch Explosion, Feuer oder Wurf stirbt, explodiert mit 35 % Chance selbst (2,6 m) | Folge-Explosionen in Wagennähe schubsen den Wagen. Zuerst 4 HP Schaden je Folge-Explosion; das kostete den Explosions-Build in der Bot-Messung gut eine Minute und war damit eine Falle statt einer Wahl |

Für den Prototyp werden 6 Kompromiss-Karten gebraucht; Frittenfett-Einspritzung, Offenes Verdeck und Überladener Kondensator ersetzen die alten Karten Turbo-Einspritzung, Glasdach und Großes Magazin.

### 7.4 Builds

**Kartenfamilien (Gutachten 18.12.2026, Punkt 16, gebaut 19.12.2026):** Jede Karte, die zu einer Build-Richtung gehört, trägt ihre Familie rechts im Kopfband mit Stand („Drift 2/5“). Jede schon genommene Karte einer Familie macht die übrigen Karten dieser Familie um 35 % wahrscheinlicher, höchstens dreifach gestapelt. So entsteht eine Richtung, ohne dass das Angebot erzwungen wird. Der Endbildschirm nennt die Familie mit den meisten Karten und die Zahl der Evolutionen.

| Familie | Karten | Regel, die sich ändert |
| :--- | :--- | :--- |
| **Drift** | Streuselkanone +, Turbo-Modul, Drift-Scharfschütze, Driftreifen, Evolution Regenbogen-Spur | Driften ist Verteidigung (40 % weniger Kontaktschaden) und legt eine Schadensspur |
| **Frost und Rammen** | Softeis-Werfer +, Kühlbox, Hirnfrost-Kanone, Frontschild, Schwerer Unterboden, Rammbock-Nachlader, Eisbrecher | Eisbrecher (Duo): Wer einen Stoß überlebt, friert ein; Splitter frieren Umstehende ein, der nächste Stoß zersplittert sie |
| **Greifhaken** | Greifhaken-Katapult, Schrottsammler, Evolution Abrissbirne | Würfe laden Sonderwaffe (6 %) und Sahne-Mörser (15 %), geworfene Dinge prallen nach |
| **Bimmel** (nur Eiswagen, ab Runde 2) | Lockvogel-Bimmel, Lautsprecher, Lautsprecher +, Glockenspiel, Evolution Bimmel-Bass, Stammkundschaft | Die Bimmel wird zur Waffe (Schockwellen im Takt); Stammkundschaft (Duo): bediente Bimmel-Kunden laden Sonderwaffe und Mörser |
| **Explosionen** | Sahne-Mörser, Sahne-Mörser +, Überladener Kondensator, Frittenfett, Flammenwaffel, Knallzucker, Evolution Sahne-Streubombe, Kettenreaktion | Eigene Explosionen 30 % größer, Granaten streuen, Opfer explodieren weiter |

Neu gesperrt in der Firmenzentrale (wie die anderen regelverändernden Karten): Eisbrecher, Stammkundschaft, Kettenreaktion. Die Passiv-Module und Evolutionen sind im Startpool. Bimmel-Karten erscheinen nur, wo die Bimmel spielt.

Bot-Messung 19.12.2026 (je 96 Runden am Strand, Überlebenszeit): „Beide spielen gut“ main 8,1 min, mit allen neuen Karten 7,8 min (mehr Karten verdünnen das Angebot; Greifhaken-Karten nehmen die Bots nicht, weil sie den Haken nicht simulieren). Startpool eines neuen Profils 7,7 → 7,5 min. Bots, die eine Familie bevorzugen (`--build=`): Drift 7,3, Frost 8,1, Bimmel 7,3, Explosionen 7,2 min. „Solo entspannt“: main 6,7, neu 6,7 min; dort ist der Explosions-Build mit 5,3 min deutlich schwächer (Ursache offen, im Solo-Test beobachten). Die Builds sind damit keine Fallen; ob sie Spaß machen, zeigt erst der Duo-Test.

- **Ramm-Build:** Frontschild + Schwerer Unterboden + Müllwagen + Rammbock-Nachlader. Der Fahrer macht den Schaden, der Schütze schützt das Heck und lädt Stoßstangen-Bomben.
- **Artillerie-Build:** Sahne-Mörser + Überladener Kondensator + Offenes Verdeck. Der Schütze macht den Schaden, der Fahrer hält Abstand und sorgt für Treibstoff.
- **Musik-Build:** Lautsprecher + Eiswagen-Bimmel. Gegner werden gebündelt, betäubt und im Takt gesprengt.
- **Fettbrand-Build:** Frittenfett-Einspritzung + Flammenwaffel. Ölspur und Feuer lösen Fettbrand-Explosionen aus (siehe 8.2).

---

## 8. Drops, Ressourcen und Status-Kombos

### 8.1 Ressourcen in der Runde

- **XP-Eiswürfel:** Blau (1 XP), Grün (5 XP), Gold (25 XP). Werden vom Fahrzeug eingesammelt oder per Greifhaken angesaugt.
- **Treibstoff:** Benzinkanister droppen von Elite-Gegnern und liegen am Straßenrand (+30 % Tank).
  - Bei 0 % fährt das Auto im **Reserve-Stottern**: 50 % Tempo, kein Drift-Boost.
  - **Gummiband-Schutz:** Unter 15 % verdreifacht sich die Drop-Chance kleiner Reserve-Kanister (+10 %), der Schütze kann Wracks und Elites anzapfen (+15 %), und jede Lieferung füllt den Tank auf 100 %.
- **Trinkgeld-Scheine** (Meta-Währung): droppen bei Lieferungen, zerstörten Kassen und Zusatzaufträgen der Chefin.
- **Schraubenschlüssel:** +20 % HP-Reparatur.
- **Bimmel-Mega-Magnet:** 5 s kartenweiter XP-Sog.

### 8.2 Status- und Elementar-Kombos

| Kombination | Ergebnis |
| :--- | :--- |
| Ölig/Rutschig (Sonnencreme, Frittenfett) + Feuer (Flammenwaffel, Magma) | **Fettbrand-Explosion:** massiver Flächenschaden |
| Eingefroren (Hirnfrost-Kanone) + Ramm-Treffer | **Zersplittern:** Sofort-Kill bei Standardgegnern, Splitter verletzen Umstehende |
| Betäubt (Stinkwolke, Lautsprecher) + Greifhaken-Wurf | **Doppelter Aufprallschaden** |

---

## 9. Fahrzeuge

Ein Fahrzeug zum Start, weitere werden mit Trinkgeld freigeschaltet. Zum **Early-Access-Start** gibt es vier stark unterschiedliche Fahrzeuge: **Eiswagen, Rasenmäher-Traktor, Müllwagen und Hochzeitslimousine** (ausgewogen, wendig, panzerhaft, schwer zu lenken). Pizza-Roller und Feuerwehr-Oldtimer kommen während des Early Access dazu; der Pizza-Roller ändert das Schussfeld des Schützen grundlegend und braucht eigenes Balancing. **Geändert 11.12.2026 (Prüfpaket, Punkt 18):** Der Rasenmäher-Traktor kommt wie der Feuerwehr-Oldtimer erst als EA-Update, nachdem seine Schützen-Aufgabe eine echte Entscheidung bekommt; der Müllwagen ist nach dem ersten Schlusskunden geschenkt (Fuhrpark 11.4).

| Fahrzeug | Fahrgefühl | Sonderfähigkeit | Schussfeld des Schützen |
| :--- | :--- | :--- | :--- |
| Eiswagen (Start) | ausgewogen, etwas träge | Bimmel-Melodie lockt Gegner an und bündelt sie | rundum; aus der Ausgabe-Klappe (rechte Seite) mit Schadensbonus |
| Rasenmäher-Traktor (gebaut 07.12.2026) | langsam, sehr wendig: 13,5 m/s, Lenkrate 2,9, 90 HP, 20 % weniger Kontaktschaden, 15 % weniger Sprit | Mäht Kleingegner beim Überfahren (Mähwerk vorn) | rundum, kurze Reichweite (75 %, dafür +30 % Schaden) |
| Pizza-Roller mit Beiwagen (gebaut 08.12.2026) | schnell, kippt leicht: 20,5 m/s, zieht kräftig an, wenig Haftung, 145 HP, 28 % weniger Kontaktschaden, 25 % weniger Sprit | Schütze sitzt im Beiwagen mit Pizza-Ofen; Peperoni-Schuss +25 % Schaden | nur rechts (Beiwagen, ±85°; ±70° war im Bot-Abgleich zu eng) |
| Hochzeitslimousine (gebaut 07.12.2026) | lang, schwer zu lenken: 19 m/s, Lenkrate 1,65 (voll erst ab 9 m/s), wenig Haftung, 140 HP, 25 % weniger Kontaktschaden, rammt 30 % kräftiger | Dosenkette am Heck schadet allem, was dicht folgt | nur nach hinten (Schiebedach, ±75°) |
| Müllwagen (gebaut 07.12.2026, Blockbench-Modell) | panzerhaft, sehr langsam: 12,5 statt 16 m/s, breite Ramm-Front (Rammschaden ×1,3), 120 HP, 30 % weniger Kontaktschaden, 10 % mehr Sprit | Sammelt Gegnerreste, die die Sonderwaffe (Pressladung, 4.3) aufladen | nur nach vorn (Beifahrersitz, ±60°) |
| Feuerwehr-Oldtimer (gebaut 08.12.2026) | mittel, starke Bremse: 16 m/s, Bremse 52 statt 30, 140 HP, 30 % weniger Kontaktschaden, Rammbügel (×1,5) | Wasserwerfer schiebt Gegner weg statt sie zu treffen (60 % Schaden, 3,5-facher Rückstoß, hängt am Wasserdruck) | ±120° um vorn (Wasserwerfer hinter der Kabine, hinten die Leiter) |
| Fahrschulwagen (gebaut 08.12.2026, freischaltbar für 350 Trinkgeld) | brav, präzise: 15,5 m/s, kräftige Bremse (36), viel Haftung (24), lenkt schon ab 6 m/s voll, driftet ungern; 95 HP, 10 % weniger Sprit | Doppelpedal: Der Schütze bremst mit der Drift-Taste (A/LB bzw. Leertaste/Shift) mit, der Wagen hält dann an, fährt aber nicht rückwärts. Der Rollentausch („Der Lehrer greift ein“) hat 6 statt 12 s Abklingzeit. Spielt auf den Titel „Zwei am Steuer“ an | vorn und rechts aus dem Beifahrerfenster (Mitte vorn-rechts, ±120°); links hinten sitzt der Fahrschüler im Weg |

**Schussfelder (entschieden 03.12.2026):** Die Schussrichtung ist eine Eigenschaft des Fahrzeugs, kein Schwierigkeitsgrad. Das Startfahrzeug bleibt zugänglich (rundum), die anderen Fahrzeuge unterscheiden sich durch eingeschränkte Felder. „Nur aus der Klappe“ kommt später als freiwilliger Herausforderungs-Modifikator mit mehr Trinkgeld (Meta, Phase 5).

Fahrzeuge und Gegner werden nicht per Keyframes animiert, sondern prozedural (Federphysik für Body Roll, Vertex-Shader für Hoppeln, Squash & Stretch).

---

## 10. Gegner, Biome und Bosse

Gegner fordern die beiden Rollen unterschiedlich: Manche muss der Fahrer umfahren, andere kann nur der Schütze treffen.

### 10.1 Gegnertypen

| Gegner | Verhalten | Wer reagiert |
| :--- | :--- | :--- |
| Mutanten-Möwe | Schwärme aus der Luft, nicht rammbar | Schütze (oder Umgebung: Hydranten, Fischfässer) |
| Strandkrabbe | langsam, von vorn gepanzert | Fahrer rammt von der Seite, oder Schütze dreht/entpanzert per Greifhaken |
| Gartenzwerg-Mob | große Massen am Boden | beide (Rammen oder Flächenwaffen) |
| Quallen-Pfütze | Bodenfalle, macht die Lenkung glitschig | Fahrer |
| Sonnencreme-Spucker | schießt aus der Ferne, blendet den Schützen | Schütze |
| Klammer-Kraken | hängt sich ans Fahrzeug und bremst | beide (Drift zum Abschütteln oder Greifhaken) |
| Ordnungsamt-Inspektor (Elite) | erscheint, wenn ein Lieferstopp ignoriert wird | beide |

**Umgesetzt seit 05.12.2026 (Paket C-08)** nach zwei Vorbildern, die Sebastian genannt hat: *Plants vs. Zombies* (jeder Gegner hat eine klare Antwort, Varianten über Ausrüstung wie Eimer und Schild) und *Serious Sam* (jeder Gegner ist an Form, Bewegung und Ton sofort erkennbar, wenige Spezialisten in einer großen Masse).

| Gegner | Verhalten | Antwort | ab Minute |
| :--- | :--- | :--- | :--- |
| Eimer-Zwerg | Sandeimer als Helm schluckt 45 Schaden | Fahrer: ein Stoß schlägt den Eimer ab | 1:00 |
| Mutanten-Möwe | Schwarm von drei, kreist und stößt herab, nicht rammbar | Schütze | 1:30 |
| Böller-Zwerg | rennt schnell heran, explodiert bei Berührung oder Tod und trifft Nachbarn | Schütze aus der Ferne; Rammen kostet HP | 2:00 |
| Strandkrabbe | dreht langsam, vorn gepanzert | Fahrer von der Seite; Haken dreht sie um | 2:30 |
| Maulwurf | gräbt sich mit Erdhügel unter den Wagen, unter der Erde unverwundbar, taucht auf | Fahrer weicht aus, Schütze trifft ihn oben | 3:00 |
| Sonnencreme-Spucker | hält 9 bis 15 m Abstand, spuckt mit Vorhalt; Creme auf der Scheibe blendet | Fahrer lenkt, Schütze erledigt ihn | 3:30 |
| Rettungsschwimmer | holt sichtbar Anlauf, sprintet geradeaus, ist danach benommen | Fahrer weicht aus, beide strafen ihn danach | 4:30 |
| Quallen-Pfütze (seit 07.12.2026) | kriecht flach dorthin, wo der Wagen in 1,3 s ist; nicht rammbar. Überfahren: platzt, 3 HP, 2,5 s glitschige Lenkung (15 % Haftung) und eine Glibberlache für 12 s | Fahrer umfährt oder springt drüber; Schütze schießt sie vorher ab, die Lache bremst dann die Zwerge | 2:00 (Strand), 3:30 (Camping, selten) |
| Klammer-Krake (seit 07.12.2026) | flink, springt aus 8 m auf den Wagen und saugt sich fest: je Krake −18 % Höchsttempo (bis 50 %, höchstens 3), 2 HP je Sekunde | Fahrer driftet 0,7 s am Stück, springt oder zündet den Turbo: alle fliegen ab (25 Schaden, benommen). Schütze reißt sie mit dem Haken ab oder schießt sie vom Wagen | 4:00 (Strand), 2:30 (Camping, öfter) |

Jeder Typ hat eine Obergrenze und eine Mindestpause (`CombatWorld.SpawnPlan`), damit die Masse Zwerge bleibt. Beim ersten Auftritt zeigt das Spiel einen kurzen Hinweis, wer ihn erledigt. Mit Quallen-Pfütze und Klammer-Krake ist die Liste oben vollständig; beide greifen das Fahren an statt der HP (Code: `CombatWorld.SeaCreatures.cs`).

### 10.2 Biome

Je eine Arena (350 × 350 m), über Lieferungen freischaltbar. Zum **Early-Access-Start** gibt es die Biome 1–3 (Strandpromenade, Campingplatz, Kleingartenkolonie). Seebrücke und Hafen kommen während des Early Access, der Vulkan-Freizeitpark mit dem Finalboss kommt mit Version 1.0.

**Grundsatz:** Jedes Biom unterscheidet sich im Fahren (Sand, Enge, Hecken, Stege, Lava), nicht nur in Farbe und Deko. Gefahren und Hindernisse müssen in der Horde klar lesbar sein; das Auto darf nicht unbemerkt an Geometrie hängen bleiben (beides Kritikpunkte bei TerraTech Legion).

| Biom | Physik und Besonderheit | Interaktive Gegenstände |
| :--- | :--- | :--- |
| **1. Strandpromenade** (Einstieg) | Weite Sandflächen (leichtes Driften), flaches Wasser bremst leicht | **Sonnenschirme:** fliegen beim Rammen als Speere durch Gegnerreihen.<br>**Sonnencreme-Fässer:** rutschige Spur, Auto schneller, Gegner rutschen.<br>**Riesen-Sandburgen:** zerstörbare Trinkgeld-Truhen. |
| **2. Campingplatz** (Greybox seit 05.12.2026, überarbeitet 07.12.2026) | Vier Viertel (Dauercamper, Zeltwiese, Brandecke, Familien) mit Stellplatz-Gruppen und freiem Rasen dazwischen, wenige klare Gassen, Waldrand im Westen, Badesee mit Steg im Osten (Wasser bremst wie am Strand), Rezeption und Platzladen am Start; Rasen bremst leicht (90 %). Werfbares an festen Lagerplätzen (Gastausch, Holzlager, Grillplatz) plus Abwürfe. Gegnermix: mehr Böller-Zwerge und Maulwürfe, keine Krabben und Rettungsschwimmer | **Propangas-Flaschen:** Kettenreaktions-Bomben für Greifhaken-Würfe.<br>**Dixi-Klos:** Umfahren erzeugt eine Stinkwolke, die Gegner betäubt.<br>**Ausgebrannte Wohnwagen:** Anker für 180°-Drifts. |
| **3. Kleingartenkolonie** (gebaut 07.12.2026) | Zerstörbare Hecken-Labyrinthe, eigene Abkürzungen, Gartenzwerg-Massen. Umsetzung: Hauptwege kreuzen am Vereinsheim, Ringweg um die Kolonie, Gartenwege teilen vier Viertel (Alte Kolonie = Heckenlabyrinth, Gemüsebeete offen mit weichen Beeten 78 %, Laubenpieper mit Zwergenparaden, Vereinswiese mit Festzelt, Spielplatz und Teich), Obstwiesen außen. Hecken bremsen, im Drift oder Turbo bricht ein 5-m-Stück heraus und bleibt offen. Rasen 92 %. 15 % mehr Gegner, mehr Maulwürfe und Eimer-Zwerge, keine Krabben, Rettungsschwimmer und Quallen. Öffnet nach 8 Lieferstopps | **Gartenzwerg-Statuen:** explodieren beim Überfahren in Splitter (4,5 m, 30 Schaden).<br>**Düngemittel-Säcke:** ätzende Wolke schmilzt Panzerung (Sandeimer fällt ab, Krabben- und Boss-Panzer schützt 2,5 s nicht, 6 Schaden/s); auch mit dem Greifhaken werfbar.<br>**Rasensprenger und Hydranten:** Fontäne holt Möwen vom Himmel (Hydrant im Drift/Turbo, größer und länger), Zwerge darin werden langsam. |
| **4. Seebrücke und Hafen** (gebaut 07.12.2026) | Schmale Holzstege; Sturz ins Wasser kostet 15 % HP (Rettungsring-Reset an die letzte sichere Stelle). Umsetzung: tiefes Becken ab der Kaikante mit fünf Stegen und Seebrücke zum Leuchtturm, Containerterminal mit Stapeln (Anker) und Gassen, Fischereihafen mit Stegkreuz und Fischmarkt, Werft, Lagerhallen. Möwen früh und oft, Krabben und Kraken, keine Maulwürfe. Öffnet nach 15 Lieferstopps | **Hafenpoller:** Anker zum Herumreißen.<br>**Fischfässer:** locken Möwen aus 22 m auf den Boden zum Überfahren (10 s).<br>**Ladekran-Haken:** unter jedem Kran hängt ein Container, den der Schütze mit dem Greifhaken auf Bosse wirft (90 Schaden, Bosse und Elite +300). |
| **5. Vulkan-Freizeitpark** (Finale, gebaut 07.12.2026, Finalboss „Der Kunde“ seit 10.12.2026) | Lava-Bäche (HP-Verlust, entzünden die Stoßstange), Achterbahn-Abkürzungen. Umsetzung: Vulkan im Nordosten (Anker, Asche bremst auf 85 %), drei Bäche mit Steinbrücken und acht Achterbahn-Dämmen, Lavasee, Achterbahn-Land, Kirmes (Karussell, Riesenrad, Autoscooter), Dino-Land, Eingang „Vulkania“. Lava: 10 HP/s, Stoßstange brennt 3 s, Gegner am Boden verbrennen (18/s, Bosse nicht). 10 % mehr Gegner, mehr Böller-Zwerge, Spucker und Eimer-Zwerge, kein Meeresgetier. Öffnet nach 25 Lieferstopps | **Magma-Fässer:** machen die Stoßstange 8 s zum Feuer-Rammbock (Rammen ×1,75, Panzer schmilzt kurz, Feuer unter dem Gegner).<br>**Achterbahn-Booster-Pads:** katapultieren mit Turbo auf die Dämme (2,5 m hoch) über die Lava.<br>**Riesen-Maskottchen-Piñatas:** sechs Stück, mittel; geben garantiert eine Chaotische Sonderkarte (Slot voll: Erfahrung). |

### 10.3 Bosse

Bosse erscheinen in Minute 7 und 14 jeder Runde. Der 1. Boss gibt eine Evolutions-Kiste (siehe 7.1).

- **Riesen-Strandkorb-Krabbe (Minute 7, Strand):** schiebt das Fahrzeug, nur am Rücken verwundbar. Der Fahrer muss sie umrunden, der Schütze die Schwachstelle treffen (oder sie per Greifhaken umdrehen). Bis 18.12.2026 kam sie in allen Biomen. Seit 19.12.2026 (zweites ChatGPT-Gutachten, Punkt 14) mit 1.600 statt 2.500 HP, und solange sie lebt, kommt nur halb so viel Gedränge nach (Bühne für den Boss). Bots scheiterten vorher gehäuft genau dort.
- **Zwischenboss je Biom (Minute 7, gebaut 19.12.2026, ChatGPT-Gutachten Punkt 22):** Damit die Krabbe nicht zur Pflichtübung wird, hat jedes andere Biom einen eigenen Zwischenboss. Jeder fragt eine andere Zusammenarbeit ab als die Krabbe und als der Abschlussboss desselben Bioms, warnt mit roten Kreisen oder Linien vor, hat eine Phase 2 ab halben HP und gibt beim Sieg die Evolutions-Kiste. Der Greifhaken wirkt bei jedem. Code `core/Combat/CombatWorld.MidBosses.cs`, Modelle `tools/blockbench/zwischenboss_modelle.py`. HP nach Bot-Messung so, dass der Kampf etwa so lange dauert wie die Krabbe mit 2500 HP; bekommt die Krabbe andere HP, ziehen die Zwischenbosse im selben Verhältnis mit (`CombatWorld.MidBossHp`). Werte geschätzt, Menschen-Test offen.
  - **Waschbär Langfinger (Camping, 1800 HP): Verfolgung.** Schleicht flink um den Wagen (Schaden ×0,7). Nimmt Anlauf (rote Linie) und klaut bei Treffer 20 % Sprit, dann flieht er 10 s zu seinem Bau (×1,5, langsamer als der Wagen). Rammen, Haken oder 220 Rohschaden lassen ihn die Beute fallen (ein Kanister, 30 %) und stolpern (×1,8, rammbar). Entkommt er, frisst er die Beute und heilt 8 %. Weicht der Wagen aus, stolpert er auch. Stinkwolken hauen ihn um. Phase 2: Mülltüten mit Bananenschalen (Wagen rutscht), schneller.
  - **Mähroboter Robbi (Kleingarten, 1800 HP): Station besetzen.** Stahlgehäuse ×0,55, mäht mit Ausfallschritten (drei Kreise auf der Spur, springen oder raus). Der Akku hält 18 s (Balken in der Boss-Leiste), dann fährt er zur Ladestation (grüne Platte) und lädt 4 s gepanzert (×0,3). Steht der Wagen auf der Station oder fährt er während des Ladens drauf, bleibt er 7 s mit leerem Akku liegen (×2,2, rammbar): Der Fahrer parkt, der Schütze hält drauf. Rasensprenger (Kurzschluss) und Haken (Not-Aus) legen ihn kurz still. Phase 2: Steinschlag, Akku 13 s.
  - **Hein und Fiete (Hafen, 2 × 1400 HP): Zange und Wiederbeleben.** Zwei Fischhändler nehmen den Wagen links und rechts in die Zange und werfen ein Netz quer über die Stelle, an der der Wagen gleich ist (rote Linie, 1,3 s). Wer drin hängt, fährt 3,5 s mit 40 % Tempo. Verfehlen sie (Tempo oder Richtung geändert, Dachsprung), verheddern sich beide (×1,7). Fällt einer, belebt der andere ihn in 10 s mit 40 % HP wieder; nur beide kurz nacheinander zählen als Sieg. Der Schütze muss also die Ziele verteilen. Phase 2: Fischwürfe legen Köder, die Möwen anlocken. Eine gemeinsame Leiste für beide.
  - **Buhuu, das Geisterbahn-Gespenst (Vulkan, 2100 HP): Scheinwerfer.** Nur im Scheinwerferkegel vor dem Wagen (±31°, 32 m) nimmt es vollen Schaden, im Dunkeln ×0,2. Darum schleicht es hinter den Wagen; der Fahrer hält die Nase drauf, der Schütze schießt. 2 s am Stück angestrahlt, ist es 3,5 s gebannt (×2, rammbar). Fliegt mit Vorwarnlinie buhend durch den Wagen (beschlagene Scheibe). Phase 2: verschwindet und taucht hinter dem Wagen auf.
- **Abschlussboss je Biom (Minute 14, gebaut 08.12.2026):** Jedes Biom hat einen eigenen Boss mit Spezialangriffen, die mit einem roten Zielkreis am Boden vorwarnen, einer Schwäche, die Fahrer und Schütze zusammen ausnutzen, und einer zweiten Phase ab halben HP („wütend“, neue Angriffe). Die Boss-Leiste zeigt Name, Phase und den Zustand (Hitze, Garde, Deckel). Ist das Gegnerfeld voll, weichen die fernsten Kleingegner.
  - **König der Möwen (Strand, 4000 HP):** kreist hoch und unerreichbar, stößt mit Schatten-Vorwarnung herab und klaut bei Treffer Eis (Erfahrung). Verfehlt er, sitzt er benommen im Sand (Rammen ×1,5). Ruft Möwen; Phase 2 Möwenmist (Wagen rutscht, Scheibe verschmiert). Haken, Fontänen und Fischköder holen ihn herunter. Stirbt er, fällt das Geklaute als Gold zurück.
  - **Der Grillkönig (Camping, 5000 HP):** Deckel zu = Schaden ×0,6. Wirft Gasflaschen auf Zielkreise, danach überhitzt er 3,2 s mit offenem Deckel (×2). Stinkwolke lässt ihn würgen (×2), der Haken reißt den Deckel auf. Phase 2: Glut-Spur (8 Schaden/s).
  - **Der Zwergenkönig (Kleingarten, 5600 HP):** acht Eimer-Zwerge umkreisen ihn; solange einer lebt, prallt fast alles ab (×0,15). Ohne Garde 12 s ungeschützt (×1,3), dann ruft er eine neue. Dünger und Haken (Krone) nehmen den Schutz kurz. Dornenringe bremsen den Wagen (55 %, 4 Schaden/s); Phase 2 schießt er Böller-Zwerge.
  - **Die Hafenkrake (Hafen, 5000 HP):** abgetaucht unsichtbar und unverwundbar, taucht mit Warnkreis unter dem Wagen auf (20 Schaden und Stoß), bleibt 9 s oben, schlägt Tentakel-Linien und packt den Wagen (35 % Tempo, zieht heran). Drift, Turbo, Sprung, Haken oder 150 Schaden befreien. Phase 2: Tintenwolke blendet den Schützen.
  - **Vulki, das Magma-Maskottchen (Vulkan, 4800 HP):** glühend nur ×0,3; jeder Treffer kühlt (400 Rohschaden = kalt), die Eiskugel sofort ganz. Erkaltet 6 s bei ×2 und langsam, Lava heizt ihn nach. Wirft Lava-Pfützen (10 Schaden/s, entzünden die Stoßstange) und stampft (11 m, Dachsprung weicht aus); Phase 2 stampft er doppelt.
- **Der Kunde:** Finalboss im Vulkan-Freizeitpark, ein riesiger Mutant, der seine Bestellung will. **Gebaut (10.12.2026):** Er ist dort die Schlussbestellung: Er erscheint, sobald der Wagen am Ziel ankommt, und die Schicht endet, wenn er satt ist (HP 12.000 als Hunger, 240 s Geduld, gewertet wird die Ankunftszeit). **Verfolgung** (12 s): rennt hinterher und grapscht (Zielkreis, Dachsprung weicht aus); er will eine Eissorte (Wunschkugel, wechselt alle 9 s), die richtige zählt doppelt, die falsche halb; der Greifhaken bindet die Schnürsenkel zusammen (stolpert 3 s, doppelter Schaden). **Abwehr/Reklamation** (8 s): Arme verschränkt (Schaden ×0,25), Retouren fallen in Reihen auf den Wagen, ein Beschwerde-Trupp aus Spuckern kommt. Bimmel, Hupe (Wagen ohne Bimmel) oder ein Treffer mit der Sonderwaffe beenden das Schmollen: Er schlingt 4,5 s mit offenem Mund (Schaden ×2). **Phase 2 „Der Kunde ist König“** (Papierkrone): schnellere Wünsche, schneller, Retouren auch beim Verfolgen, Wutanfall-Schockwelle zu Beginn jeder Reklamation. Bots: Duo Ø 39 s, Solo 85–130 s. Werte geschätzt.

Der Zombiemeister kauft als ersten Boss den Zwischenboss, als zweiten den Abschlussboss des Bioms. Bot-Messung (unverwundbar, Boss ab Minute 12): je nach Boss 45–90 s Kampf.

---

## 11. Run-Struktur und Meta-Fortschritt

### 11.1 Kern-Loop

```mermaid
flowchart LR
    subgraph Runde["Runde · 15 Minuten"]
        A[Gegner besiegen<br/>rammen, schießen, greifen] --> B[XP sammeln<br/>Fahrzeug + Greifhaken]
        B --> C[Kartenwahl<br/>6 s Bullet-Time]
        C --> D[Build wächst<br/>Waffen und Synergien]
        D --> A
    end
    Runde -->|Rundenende| E[Lieferung oder Wrack]
    E --> F[Trinkgeld kassieren]
    F --> G[Zentrale: freischalten]
    G -->|nächste Runde| Runde
```

Dazu in jeder Runde: ein Lieferstopp alle 4 Minuten, Bosse in Minute 7 und 14, Zusatzaufträge der Chefin.

### 11.2 Ablauf einer Runde

Ein Run hat ein klares Ziel statt ziellosem Überleben: **drei Lieferetappen à 4 Minuten**, danach der **Final-Sprint** zum Kunden. Er endet mit der Auslieferung oder dem Wrack. Das Ende ist immer ein Höhepunkt (Boss und Final-Sprint), kein Zeitlimit, das einen gerade fertigen Build abwürgt.

Jede Etappe endet an einem **Lieferstopp** beim Kunden (siehe 5.3): Rollentausch, 20 s halten, Trinkgeld, Reparatur, voller Tank und Upgrade-Kiste.

| Zeit | Phase | Was passiert |
| :--- | :--- | :--- |
| 0:00–0:30 | Onboarding im Hof | Diegetisches Tutorial (siehe 11.3) |
| bis 4:00 | Etappe 1: Losfahren | Wenige Gegner, erste Waffen, Arena erkunden. Lieferstopp 1 |
| 4–8 min | Etappe 2: Verdichtung | Mehr Gegner, erste Kompromiss-Karten zahlen sich aus. **Min. 7: 1. Boss.** Lieferstopp 2 |
| 8–12 min | Etappe 3: Eskalation | Gegner füllen den Bildschirm. Lieferstopp 3 |
| 12–15 min | Final-Sprint | **Min. 14: 2. Boss**, danach Sprint zum Kunden und Wertung |

**(Vorschlag)** Die Zeitangaben der Etappen sind aus „3 × 4 Minuten + Final-Sprint“ und den Boss-Minuten des Konzepts abgeleitet und werden im Prototyp feinjustiert.

**Stand Prototyp (07.12.2026):** Mit dem zweiten Boss in Minute 14 ruft der Kunde. Die **Schlussbestellung** liegt 120–180 m entfernt; 10 s in seiner Zone liefern aus und beenden die Runde sofort. Bis dahin drängen bis zu 25 % mehr Gegner nach. Die **Schlusswertung** ist 1.500 Punkte plus 10 pro Sekunde vor 15:00, mal Ketten-Multiplikator: Wer die Kette bis zum Kunden hält, bekommt am meisten. Nach 15:00 wartet der Kunde 60 s **Nachspielzeit**, die Wertung schmilzt dabei bis auf 40 %; danach ist er weg. Die Runde endet also mit Auslieferung, Wrack oder verpasstem Kunden, nie hart nach Zeit. Die Abwägung „erst den Boss (Kettenglieder, Punkte) oder gleich zum Kunden“ ist gewollt. Die Schlusswertung steht auf dem Endbildschirm als eigene Zeile und zählt in die Bestenliste (getrennt nach Solo und Duo). Code: `core/Run/RunDirector.cs`, `ShiftScore.FinalDeliveryPoints`; Werte geschätzt, in Playtests justieren.

### 11.2.1 Lieferdienst mit Ketten (Signatur, entschieden 06.12.2026)

Sebastian fand das Spiel solo und im Duo „ideenlos“ (Diagnose: `docs/review/SPIELGEFUEHL-2026-12.md`). Entschieden ist Richtung A: Die Runde dreht sich um die **Trinkgeld-Kette** des Eiswagens.

- **Kette:** Bediente Kunden (bzw. die Schützen-Aufgabe des Wagens), Lieferstopps (2 Glieder) und Bosse (5 Glieder, seit 11.12.2026: Kühlung voll und Multiplikator +0,5, damit sich der zweite Boss vor der Schlusslieferung lohnt) sind Glieder. **Seit 11.12.2026** (Prüfpaket, beide Gutachter): Drift-Turbos und Würfe sind keine Glieder mehr, sie geben Punkte und kühlen eine laufende Kette um 1,5 s nach, starten aber keine. So hält niemand die Kette allein durch Driften, und der Lieferdienst bleibt der Kern. Jedes Glied füllt die Kühlung auf, danach schmilzt das Eis. Schaden am Wagen lässt es schneller schmelzen (0,3 s pro Schadenspunkt), Ramm-Kills kühlen etwas nach (0,15 s), zählen aber nicht als Glied. Ist die Kühlung leer, reißt die Kette.
- **Multiplikator:** ×1 bis ×5 (+0,1 pro Glied); das Fenster schrumpft von 20 s auf 10 s (bis 11.12.2026: 10 s auf 4 s; länger, weil nur noch Kunden, Stopps und Bosse Glieder sind und Kunden alle 14–22 s kommen). Kunden zahlen in der Kette mehr Trinkgeld.
- **Tagesaufträge der Chefin:** drei pro Runde aus acht (Kette von 12, 8 Kunden, 120 Zwerge überfahren, 12 Drift-Turbos, 2 Lieferstopps, 6 Würfe, ein Boss, 6.000 Punkte). Jeder gibt einen Stern und 20 Trinkgeld. Seit 11.12.2026 ist der erste der drei immer ein Lieferauftrag (Kette, Kunden oder Lieferstopps).
- **Rang S bis D** aus Punkten, Sternen (je 500) und Lieferungen (je 300); lokale Bestenliste getrennt nach Solo und Duo und je Biom, zehn Plätze je Tafel (08.12.2026, [BESTENLISTE.md](BESTENLISTE.md)).
- Umgesetzt im Prototyp: `core/Run/ShiftScore.cs`, `game/src/Boot/Main.Shift.cs`. Werte sind aus der Bot-Simulation geschätzt und werden in Playtests justiert.
- **Wagen als Unikat (Richtung C als zweite Schicht, gebaut 07.12.2026):** Besondere Leistungen hängen sichtbar am Wagen, nur für die laufende Runde: Gartenzwerg als Kühlerfigur (1.000 Gegner überfahren), Riesenwaffel aufs Dach (Kette 20), Krabbe an der Stoßstange (Boss besiegt), Trinkgeldglas auf der Theke (14 Kunden), Flammen-Aufkleber (20 Drift-Turbos), Möwenfeder-Wimpel (8 Würfe mit dem Greifhaken). Jeder erfüllte Tagesauftrag klebt einen Stern aufs Kabinendach. Schaden sieht man dem Wagen an: Dellen unter 70 % HP, Rauch aus der Motorhaube unter 45 %, lose Stoßstange mit Funken unter 20 %; Reparatur am Lieferstopp nimmt das zurück. Der Endbildschirm nennt, was am Wagen hängt. Nur Optik, keine Werte. **(Vorschlag)** Später als Duo-Bild teilen (11.4) und bleibende Trophäen über die Werkstatt.
- **Bimmel als Spielelement (gebaut 07.12.2026, Werte geschätzt):** Die Hupe stimmt die Bimmel-Melodie an (beide Spieler können, solo genauso). Im Umkreis von 50 m bekommen wartende Kunden 10 s Geduld zurück und laufen 6 s lang dem Wagen entgegen (bis 8 m heran); wartet zu wenig Kundschaft, kommt nach 1,5 s ein neuer Kunde in 16 bis 28 m Abstand. Wer die Bimmel gehört hat (Noten über dem Kopf), ist ein Bimmel-Kunde: +1 Trinkgeld und +50 Punkte × Multiplikator. Die Melodie lockt aber auch Gegner: Im Umkreis laufen sie 6 s lang 25 % schneller auf den Wagen zu (bündelt sie fürs Rammen und die Eiskugel, ist bei wenig HP gefährlich). Danach hat die Bimmel 20 s Pause; Hupen in der Pause ist nur ein Hupen. Die Entscheidung ist das Timing: früh bimmeln rettet ungeduldige Kunden und holt Kundschaft, kostet aber Ruhe. Code: `core/Combat/CombatWorld.Chime.cs`, `game/src/Boot/Main.Chime.cs`.
- **Chefin mit Charakter (gebaut 07.12.2026):** Sie reagiert jetzt auf die Schicht statt nur auf Aufträge: Kette 10/20/30 (Lob), gerissene Kette ab 10, erfüllte Tagesaufträge, neue Trophäe, Boss besiegt, Bimmel-Kunde, Bimmel ohne Verkauf, Dauerhupen, gegangene Kunden, Schlusskunde beliefert oder verpasst. Bei 75 s Funkstille (ab Minute 2) erzählt sie aus ihrem Leben (zehn Sprüche, keine Wiederholung pro Runde). Jeder Spruch hat drei Varianten und eine Stimmung (Lob, neutral, Ärger), die Textfarbe und eine Platzhalter-Stimme (Funk-Geplapper) bestimmt, bis die Sprachaufnahmen kommen (17.2). Seit 11.12.2026 (Prüfpaket) schweigt sie in entscheidenden Momenten: bei der Anfahrt auf einen Lieferstopp oder den Schlusskunden (40 m), beim Halten in der Zone und während einer Bosswarnung. Neue Aufträge kommen dann erst danach. Code: `core/Run/ChefRadio.cs`.

**Zusatzaufträge der Chefin:** Zweimal pro Runde meldet sich das Funkgerät, z. B. „Fahrt über 20 Gartenzwerge“ oder „Keine Bremse für 30 Sekunden“. Erfüllt gibt es Trinkgeld und seltene Karten. (Den früheren Auftrag „Tauscht jetzt die Plätze“ gibt es weiter, er bezieht sich jetzt auf den Dachsprung.)

### 11.3 Diegetisches Onboarding

Jeder Run startet im Innenhof von Speedy Späti. Um das Ausfahrtstor zu öffnen, driftet der Fahrer durch eine Pappkarton-Barriere, der Schütze schleudert per Greifhaken ein Fass auf den Tor-Schalter, beide bedienen die erste Bestellung (ein Kunde im gelben Kreis vor dem Tor, seit 11.12.2026; nur Wagen, deren Hauptschuss Kunden bedient: Eiswagen, Müllwagen, Limousine) und drücken gemeinsam die Hupe. Kein Text-Tutorial im Sinne von Erklärtafeln: Unten im Bild steht nur die nächste offene Aufgabe mit ihrer Taste, und Enter überspringt den Hof (umgesetzt 05.12.2026, `docs/PROTOTYP.md`). **(Vorschlag)** Ab dem zweiten Run nur noch an offene Aufgaben erinnern, nicht jede einzeln ankündigen. **Nach dem Hof (gebaut 10.12.2026):** Einsteiger-Tipps erklären jede weitere Mechanik (Kunde und Schützen-Aufgabe je Wagen, Kette, Kartenwahl, Lieferstopp, Sonderwaffe, Bimmel, Boss, Schlusskunde) genau beim ersten Auftauchen, einmal je Profil, einzeln mit Pause dazwischen und in den Einstellungen abschaltbar. Code: `core/Run/ShiftHints.cs`.

**Einstieg über drei Schichten (11.12.2026, Gutachten Punkt 7):** Die erste Runde eines Profils kennt nur Fahren, Schießen, Kunden, Lieferstopps und Kartenwahl mit Standard- und Duo-Karten. Ab der zweiten Runde kommen Tagesaufträge und Funk-Aufträge der Chefin dazu, ab der dritten Kompromiss- und Sonderkarten. Die Bimmel ist seit dem 18.12.2026 schon in der ersten Runde dabei (zweites ChatGPT-Gutachten, Punkt 13): Sie ist das Markenzeichen des Eiswagens und erklärt sich über den Tipp „Bimmel“ von selbst. Nach dem Hof sagt ein Banner, was neu ist. Wer schon eine Schlusslieferung geschafft hat oder eine höhere Schicht wählt, spielt mit allem. Online bestimmt seit dem 18.12.2026 das Profil des Hosts die Stufe (Punkt 5, Protokoll 31): Sie steht im Welcome und im Rundenablauf des Snapshots, der Gast bekommt dieselbe Ansage. Zombiemeister und Duell spielen mit allem. Code: `core/Run/Onboarding.cs`, zum Ausprobieren `--einstieg=1`.

### 11.4 Meta-Fortschritt (Firmenzentrale)

- **Fahrzeuge** mit Trinkgeld freischalten. **Gebaut (08.12.2026), Fuhrpark in der Firmenzentrale:** Eiswagen von Anfang an, Müllwagen 150, Traktor 200, Limousine 250, Fahrschulwagen 350 Trinkgeld (neue Wagen ohne eigenen Preis 250). Eine gute Runde zu zweit bringt laut Bot-Simulation 110–190 Trinkgeld. Die Wagenwahl springt nur zwischen freigeschalteten Wagen und nennt die gesperrten mit Preis. Seit 11.12.2026 gibt es den Müllwagen außerdem geschenkt, sobald der erste Schlusskunde beliefert ist (der Endbildschirm sagt es an). Testläufe mit `--wagen=` umgehen die Sperre.
- **Werkstatt:** dauerhafte Boni, z. B. mehr Treibstoff oder ein Neuwürfeln pro Level-up. **(Vorschlag)** Lieber wenige spürbare Stufen als viele kleine Prozent-Boni.
- **(Vorschlag) Fortschritt für alle Fahrzeuge:** Trinkgeld, Werkstatt und Kartenpool gelten für jedes Fahrzeug. Wer das Fahrzeug wechselt, fängt nicht neu an.
- **Kartenpool:** neue Karten und Waffen in den Pool aufnehmen und über die Sperrliste (7.2) gezielt herausnehmen.
- **Biome** durch erfüllte Lieferungen freischalten.
- **Schwierigkeitsstufen („Schichten“):** wie die Hitze-Stufen in Hades, jede mit einer neuen Regel, z. B. „Nachtschicht: halbe Sicht“. **Gebaut (10.12.2026, Plan 7.3):** sechs Stufen, jede behält die Regeln darunter: Frühschicht (normal), Spätschicht (Feierabendverkehr: 25 % mehr Gegner, Erfahrung je Gegner so gesenkt, dass es zusammen nicht mehr gibt), Nachtschicht (halbe Sicht: dunkel, Scheinwerfer, die Minikarte zeigt Kleingegner nur nah am Wagen), Doppelschicht (Gegner und Bosse +30 % Lebenspunkte), Wochenendschicht (Kunden warten 16 statt 25 s), Feiertagsschicht (Wagen nimmt 25 % mehr Schaden, Lieferstopps reparieren nur halb). Die nächste Stufe öffnet mit der Schlussbestellung auf der höchsten offenen (höchstens eine Stufe pro Runde, auch online). Schichtzulage +15 % Trinkgeld je Stufe. Wahl unter „Schicht fahren“, online gilt die des Gastgebers, Zombiemeister immer Frühschicht. Die Bestenliste merkt sich die Schicht, die Tafeln bleiben aber gemeinsam. **(Vorschlag)** Getrennte Tafeln je Schicht oder Punkte-Aufschlag, sobald es Online-Bestenlisten gibt.
- **Schichtereignisse (gebaut 19.12.2026, Gutachten 18.12.2026 Punkt 27 „neue Regeln statt nur mehr HP“):** Ab der Spätschicht kommen pro Runde 1–3 Ereignisse, die Weg oder Aufgabe ändern: **Baustelle** (Absperrung quer auf dem Weg zum nächsten Ziel, zieht um, durch geht nur Schritttempo), **VIP-Kunde** (drei Gänge in wechselnden Sorten, großes Trinkgeld), **Feierabendwelle** (40 s lang bis zu vier Kunden gleichzeitig), **Kühlungsdefekt** (Kette schmilzt doppelt, ein Werkzeugkasten in der Nähe repariert). Das Briefing nennt sie mit Uhrzeit. Werte in `docs/PROTOTYP.md`. **(Vorschlag)** Abschleppauftrag mit Anhänger als fünftes Ereignis, sobald ein Anhänger fährt.
- **Duo-Statistik:** wie oft ihr gemeinsam geliefert habt, wer wie oft gefahren ist, wer wie oft gecrasht hat. Teilbar als Bild.

**Stand 07.12.2026 (erste Stufe gebaut):** Trinkgeld aus Kunden, Tagesaufträgen und Boni landet am Rundenende auf einem Konto (`user://profil.cfg`, gilt für alle Fahrzeuge). Hauptmenü → „Firmenzentrale“ zeigt Konto, Runden zu zweit/solo, Lieferstopps, Schlussbestellungen und die Trophäen-Vitrine (Trophäen, die je am Wagen hingen). Werkstatt mit vier spürbaren Verbesserungen zu je 3 Stufen (50/120/250 Trinkgeld): Verstärkte Stoßstange +10 HP, Sparsamer Motor −10 % Sprit, Bessere Kühltruhe Kette +1 s, Stärkerer Magnet +20 % Sammelradius (je Stufe). Online gilt die Werkstatt des Gastgebers. Werte geschätzt: Bots zu zweit verdienen ~110 Trinkgeld je Runde (solo ~70), voll ausgebaut (1.680) also nach etwa 15 guten Runden; Wirkung bei Stufe 3: +0,5 min Überleben, +28 % Punkte. 
**Stand 07.12.2026 (zweite Stufe gebaut):** Kartenpool in der Firmenzentrale: Sechs Karten mit eigenem Spielstil (Frittenfett, Offenes Verdeck, Schwerer Unterboden, Greifhaken-Katapult, Geister-Abschlepper, Finanzamt-Luftschlag) sind anfangs gesperrt und kosten je 80 Trinkgeld. Bis zu 3 freie Karten kommen auf die Sperrliste (7.2) und lassen sich kostenlos zurücklegen; online gilt der Pool des Gastgebers. Der Campingplatz öffnet nach 3 Lieferstopps insgesamt. Duo-Statistik: Fahranteil Spieler 1/2, Wracks je Fahrer, Rollentausche, Minuten zu zweit, Bestwert, Vitrine; „Duo-Statistik als Bild speichern“ legt ein PNG (1200×630) unter `user://bilder/` ab und öffnet den Ordner. Bots mit Startpool: Duo 6,9 statt 7,1 min, rund 20 % weniger Punkte, solo 3,7 statt 4,3 min, also spürbarer Fortschritt durchs Freischalten. Werte geschätzt.

---

## 12. Spielmodi

Das Spiel ist für zwei Menschen gebaut. Auf der Store-Seite steht ehrlich „für zwei gemacht“.

**Im Menü (Stand 05.12.2026):** Die erste Seite des Hauptmenüs wählt die Spielart: Einzelspieler (Solo-Doppelsteuerung), zu zweit an einem Rechner, online zu zweit (Steam oder LAN). Zusatzmodi aus 12.1 wie der Zombiemeister bekommen dort je einen eigenen Eintrag, mit einer zweiten Seite für lokal oder online und die Rollenwahl.

| Modus | Wie | Wichtig |
| :--- | :--- | :--- |
| **Online-Koop** | Steam-Freunde und Einladungscode, Host-Prinzip über Steam-Relay | keine Serverkosten |
| **Couch-Koop** | zwei Gamepads oder Gamepad + Maus/Tastatur an einem PC | Steam Remote Play Together von Anfang an: ein Kauf reicht für zwei |
| **Friend's Pass** | kostenloser Demo-Client mit Lobby-Join-Funktion | zweiter Spieler spielt nativ mit, ohne Video-Stream-Lag |
| **Solo-Doppelsteuerung** | ein Spieler steuert beides (Belegung siehe unten) | für erfahrene Spieler, eigene Bestenliste |

Der Solo-Modus mit programmiertem Begleiter ist **gestrichen** (zu aufwendig für den Nutzen).

**Solo entspannt (Standard seit 11.12.2026, Gutachten Punkt 8):** Der Spieler fährt nur (normale Fahrer-Belegung: RT Gas, LT Bremse bzw. WASD). Der Wagen zielt, feuert und bedient Kunden selbst; der automatische Schütze ist derselbe wie der kluge Bot der Simulation (`core/Combat/AutoGunner.cs`), mit menschlicher Nachführung (neues Ziel nach 0,35 s, höchstens 300 °/s). Die Sorte stellt die Solo-Automatik. Greifhaken (RB · rechte Maustaste) zielt mit rechtem Stick bzw. Maus, die Sonderwaffe zündet selbst oder per Y · Q, Sonderkarten per Hupe. Die Doppelsteuerung unten bleibt als Option („Schicht fahren“ → „Solo-Steuerung“). Bot-Simulation (12 Runden Strand): entspannt 149 Trinkgeld je Runde, 6,2 min, zu zweit 181 und 7,0 min; der Automat ist so stark wie ein guter Spieler mit Doppelsteuerung und automatischer Sorte, zu zweit bleibt also besser. Der Zombiemeister-Fahrer behält die Doppelsteuerung.

**Belegung Solo-Doppelsteuerung**

| | Gamepad | Maus + Tastatur |
| :--- | :--- | :--- |
| Fahren | linker Stick lenkt, **Auto-Gas** (Fahrzeug rollt immer vorwärts) | WASD |
| Bremsen/Rückwärts | linker Trigger | S |
| Zielen und Feuern | rechter Stick zielt, rechter Trigger feuert | Maus, linke Taste |
| Greifhaken | rechte Schultertaste | rechte Maustaste |
| Drift | linke Schultertaste | Leertaste |
| Sonderwaffe / Sonderkarte | Y bzw. beide Schultertasten | Q bzw. E |
| Eissorte | **automatisch** (wartender Kunde nahe der Schusslinie in Wurfweite, sonst die Mütze des ersten Zwergs auf der Linie), von Hand per Steuerkreuz | automatisch, zusätzlich von Hand per Mausrad oder E |

Wer die Sorte von Hand wählt, behält sie 4 Sekunden, danach übernimmt wieder die Automatik (umgesetzt 05.12.2026).

Einen Rollentausch gibt es solo nicht; die Tausch-Taste löst nur den Dachsprung als Ausweichmanöver aus.

**(Vorschlag) Rückfallweg, falls sich die Doppelsteuerung nicht gut anfühlt:** Solo nach dem Muster von TerraTech Legion. Der Spieler fährt nur, die Waffen feuern automatisch in ihrem Schussfeld, und die Bestellungen bleiben einfach (die automatische Sorte gibt es seit 04.12.2026 schon; Bot-Simulation: Solo erreicht damit rund 80 % der Duo-Leistung statt 67 %, siehe docs/SOLO-PRUEFUNG.md). So bliebe Solo spielbar, ohne zwei Rollen gleichzeitig zu verlangen.

Remote Play Together und Friend's Pass sind Hebel für Viralität: Ein Streamer kann einen Zuschauer ohne eigenen Kauf mitspielen lassen.

### 12.1 Zusätzliche Modi (Ideen von Sebastian, aufgenommen 04.12.2026)

Beide Modi kommen frühestens nach dem Early-Access-Start; der Zeitpunkt ist offen (17.2). Sie nutzen dieselben Fahrzeuge, Waffen und Karten wie der Koop.

**Zombiemeister (asymmetrisch, 1 gegen 1)**

- Ein Spieler fährt und schießt mit der Solo-Doppelsteuerung, der andere ist der Zombiemeister und lässt die Zwergenwellen los.
- Der Zombiemeister sieht die Arena von oben. Er hat ein Budget, das über Zeit wächst, und gibt es für Gegnertrupps (Mützenfarbe, Elite, Inspektor), Fallen (Ölfleck, Gartenschlauch-Sperre) und am Ende einen Boss aus.
- Der Fahrer gewinnt, wenn er die 15 Minuten übersteht oder alle Lieferstopps schafft. Der Zombiemeister gewinnt, wenn der Wagen vorher zum Wrack wird.
- Danach werden die Seiten getauscht; gewertet wird, wer als Fahrer länger durchhielt.
- Technik: Der Zombiemeister ist ein zusätzlicher Eingabe-Platz im Host-Prinzip und steuert nur Spawns. Das passt zur bestehenden Netz-Architektur (15.2).

**Duell und Wettkampf (1:1 und 2:2)**

- **1:1:** Jeder steuert einen eigenen Wagen inklusive Schießen mit der Solo-Doppelsteuerung. Den Spielfluss und die Bedienung hat Sebastian schon getestet.
- **2:2:** Zwei Teams mit je Fahrer und Schütze, also das normale Koop-Paar gegen ein anderes Paar.
- **Ziel:** Den gegnerischen Wagen ausschalten (Wrack) oder bei Zeitablauf mehr Punkte haben. Punkte gibt es für Kills, bediente Kunden, Lieferstopps und Treffer am Gegner.
- **Sabotage:** dem anderen Team Kunden wegschnappen, Ölspur und Gartenzwerg-Trupps auf den Gegner lenken, ihm mit dem Greifhaken Kanister klauen, mit Lockvogel-Bimmel den Mob zu ihm schicken, Lieferzone blockieren.
- **Technik:** 2:2 braucht vier Spieler in einer Lobby (Steam-Lobby und Host-Prinzip bleiben). Das ist die größte technische Änderung, weil Netz-Snapshot und Lag-Ausgleich bisher genau ein Fahrzeug kennen.


**Gebaut (07.12.2026, erster spielbarer Schritt, nur lokal):**

- **Zombiemeister:** eigener Eintrag im Hauptmenü. Gerät 1 fährt solo, Gerät 2 ist der Meister (Maus oder Gamepad-Zeiger). Budget wächst mit der Zeit und ist gedeckelt (Sparen verschenkt Budget). Katalog: Zwergentrupp mit wählbarer Mützenfarbe, Eimer-Zwerge, Möwen, Böller-Trupp, Strandkrabben, Elite, Ordnungsamt, Ölfleck, Gartenschlauch-Sperre und ab Minute 6 der Boss (höchstens zwei, der zweite ab Minute 12). Alles entsteht 12–34 m vom Wagen entfernt, nie auf ihm. Der normale Gegnerstrom läuft mit 35 % weiter, damit der Fahrer Erfahrung sammelt; die festen Bosse aus 10.3 entfallen. Seitentausch per Start, Wertung wie oben (bei Gleichstand der Zeit entscheidet die Schicht-Wertung). Ohne zweites Gerät spielt ein Computer-Meister.
- **Duell 1:1 und 2:2:** eigener Eintrag im Hauptmenü, eigene kompakte Arena (Strandparkplatz mit Strandkörben), 4 Minuten. Fehlende Spieler ersetzt ein Computer, so geht auch „Koop-Paar gegen Computer-Team“. Punkte und Sabotage wie oben: Kunden wegschnappen, Ölspur, Lockvogel-Bimmel (Zwerge laufen zum Gegner), Greifhaken klaut Sprit, Lieferzone blockieren. Gartenzwerg-Trupps gezielt auf den Gegner lenken geht über die Bimmel. Werte mit Bots grob abgeglichen (Duell dauert 2,5–3 Minuten, meist endet es durch ein Wrack; Eiswagen gegen Müllwagen etwa 60:40 für den Eiswagen, weil sein Schussfeld rundum Kunden leichter bedient). Menschen spielen vorsichtiger als die Bots, das ist mit Menschen zu prüfen.
- **Stand 10.12.2026:** Zombiemeister online (Meister als Eingabe-Platz des Gasts, Seitentausch per Neustart). Duell 1:1 und 2:2 online (Gastgeber rechnet, beide Wagen im Zustand; im 2:2 sitzt an jedem Rechner ein Team, Gerät 1 fährt, Gerät 2 schießt, ohne zweites Gerät schießt der Computer). Duell mit allen sieben Wagen und ihren Sonderwaffen. Musik-Stücke für beide Modi sind verdrahtet (Rückfall auf vorhandene Musik, bis die Stücke aus der Musikliste 5.4/5.5 da sind).
- **Stand 30.12.2026 (Sebastian: „mache beide Modi fertig“):** Zombiemeister im Menü mit den Wegen „An diesem Rechner“, „Online über Steam hosten“ und „Im LAN hosten“. Der Meister sieht von oben (online dauerhaft, am gemeinsamen Bildschirm bleibt der Zeiger im Bild), hat eine Katalogleiste mit Symbolen, Preisen und Freischaltzeiten und kann mit **Anpeitschen** alle Gegner für 6 s um 40 % schneller machen. Schaden am Wagen bringt ihm Budget („Schadenfreude“, 0,5 je HP), damit Angriffe sich lohnen statt nur Zeit zu überbrücken. Der Boss heißt im Katalog wie der Zwischenboss des Bioms.
- **Noch offen:** Abgleich mit Menschen (Bot-Bericht `docs/review/BOT-TESTS-2026-12-10.md`).

### 12.2 Rennmodus „Großer Preis“ (Wunsch von Sebastian, aufgenommen 07.12.2026)

Ein Kart-Rennen im Stil der Fun-Racer, aber mit eigenen Ideen aus dem Setting statt Bananen und Panzern. Sechs Wagen fahren drei Runden auf Strecken, die aus den Biomen der Kampagne gebaut sind. **Zu zweit sitzen beide im selben Wagen wie im Koop:** Spieler 1 fährt, Spieler 2 wirft die Sonderkarten und feuert die Sonderwaffe; er zielt dabei, nach vorn auf Gegner oder nach hinten als Falle. Allein macht einer beides (Belegung wie Solo-Doppelsteuerung). Die anderen fünf Wagen fahren Computer-Fahrer.

**Gebaut (07.12.2026, erster spielbarer Schritt):** Hauptmenü „Rennen“, Wagenwahl mit allen sechs Wagen, Strecke 1 „Großer Preis der Promenade“ (Strandpromenade, rund 1 km mit drei engen Drift-Kurven seit den Bot-Tests vom 07.12.2026), fünf Computer-Fahrer, alle Sonderkarten, alle sechs Sonderwaffen, alle Heimvorteile, Streckenhindernisse, Kaltstart, Windschatten, Ergebnis mit bester Runde. Die Logik ist enginefrei (`core/Race/`, 33 xUnit-Tests), der Headless-Test `--renn-test` fährt ein ganzes Rennen. Die fünf Wagen außer dem Eiswagen sind Greybox-Silhouetten, die Modelle kommen über Blockbench. Alle Werte sind geschätzt und mit Bots grob abgeglichen (Rennen dauert gut 2 Minuten, jeder Wagen kann gewinnen).

**Strecken:** fünf aus den Biomen der Kampagne und dazu die **Standesamt-Allee** (entschieden 07.12.2026), eine eigene kleine Rennstrecke ohne Kampagnen-Biom: lange Prachtallee mit Asphalt (Heimvorteil Limousine), Hochzeitsgesellschaft am Rand, Reis- und Konfetti-Wolken als Hindernisse. Damit hat jeder der sechs Wagen eine Heimstrecke.

**Alle sechs Strecken gebaut (07.12.2026, Sebastian: „Rennen ausbauen“).** In der Wagenwahl wählt Hoch/Runter die Strecke. Jede ist rund 1 bis 1,2 km lang, Heimstrecke eines Wagens und hat eigene Böden, Hindernisse und Querläufer (gleiches Verhalten, Aussehen je Biom):

| Strecke | Heimwagen | Grundboden und Zonen | Hindernisse / Querläufer | Abkürzung |
|---|---|---|---|---|
| Großer Preis der Promenade | Eiswagen | fester Strandsand, Tiefsand-Bogen, Furt, Liegewiese, Bohlensteg | Sandburgen / Krabben | keine |
| Standesamt-Allee | Limousine | Asphalt, lange Prachtallee, Kopfsteinpflaster am Marktplatz, Rasen am Stadtpark, Brunnen-Pfütze | Geschenkestapel / Tauben | Stadtpark (Kiesweg mit Blumenkübeln, für alle) |
| Campingplatz-Rallye | Pizza-Roller | Schotter, Zeltwiese, Holzstege, Badestrand, Furt | Holzstapel / Entenfamilie | Wohnwagen-Gasse (Bohlen, nur Roller und Mäher) und quer durch den Badesee (Wasser) |
| Kleingarten-Pokal | Rasenmäher | Kieswege mit vielen engen Ecken, Rasenstücke, Gehwegplatten, Gartenteich | Kürbisse / Maulwürfe | quer durch den Gartenteich (Wasser) |
| Hafenrunde | Müllwagen | Kaipflaster, Pier-Bohlen, Slipanlage | viele Fischkisten / Gabelstapler | Lagerhalle mit Kistenstapeln (für alle) |
| Vulkan-Freizeitpark-Ring | Feuerwehr | Asphalt, Gischt der Wildwasserbahn, Geisterbahn-Holz, Lavafeld, Wasserspielplatz | Popcornberge / Maskottchen | Lavahöhle (Lava) |

**Abkürzungen** zweigen an einer offenen Stelle der Bande ins Innenfeld ab und münden später wieder ein. Sie haben einen eigenen Boden: Durch Wasser und Lava lohnt es sich nur für die Feuerwehr, die Gasse nur für den Roller (der Mäher passt hinein, ist auf Bohlen aber zu langsam), Stadtpark, Gartenteich und Lagerhalle lohnen sich für alle. Computer-Fahrer rechnen nach, ob die Abkürzung für ihren Wagen schneller ist, und nehmen sie dann meistens. Gassen auf fremden Strecken waren im Test zu stark (der Roller gewann damit über die Hälfte der Rennen) und gibt es deshalb nur auf seiner Heimstrecke.

**Bot-Rennen je Strecke (07.12.2026, 60 Rennen, Siegquote):** Auf jeder Strecke gewinnt der Heimwagen am häufigsten: Promenade Eiswagen 35 %, Standesamt-Allee Limousine 38 %, Campingplatz Roller 35 %, Kleingarten Mäher 32 %, Hafen Müllwagen 37 %, Freizeitpark Feuerwehr 38 %. Ein Rennen dauert 1:50 bis 2:15. Schwach bleiben Eiswagen und Feuerwehr außerhalb ihrer Heimstrecke (im Hafen gewinnt die Feuerwehr nie); das ist gewollt, sollte aber mit Menschen geprüft werden. Aufruf: `tools/Simulation`, `dotnet run -c Release -- --modus=rennen --strecke=Harbour --runs=60` (Spalte „Abkürzungen“ zeigt, wie oft jeder Wagen abkürzt). Die Kulisse ist Greybox; Modelle aus den Biom-Threads (`camping_*`, `garten_*`, `hafen_*`) werden genutzt, sobald sie im Projekt liegen.

**Die Wagen und ihr Heimvorteil.** Jeder Wagen hat einen Heimboden, auf dem er nicht gebremst wird und eine Stärke ausspielt; auf seiner Heimstrecke liegt davon am meisten. So lohnt es sich, je Strecke den Wagen zu wechseln.

| Wagen | Fahrgefühl | Heimvorteil | Heimstrecke (Vorschlag) | Sonderwaffe im Rennen |
| :--- | :--- | :--- | :--- | :--- |
| Eiswagen | ausgewogen | **Sandkönig:** Sand bremst nicht, Driften auf Sand verliert kein Tempo und lädt den Turbo doppelt so schnell | Strandpromenade | **Eiskugel:** im Bogen nach vorn, friert alle am Einschlag 1,4 s ein, räumt Fallen weg |
| Rasenmäher-Traktor | langsam, sehr wendig | **Grasfangkorb:** Rasen bremst nicht und füllt den Korb; voller Korb gibt per Hupe einen Turbo ganz ohne Driften | Kleingartenkolonie | **Heuballen-Walze:** rollt die Strecke entlang und walzt alle um |
| Pizza-Roller | schnell, leicht, dreht sich bei Treffern länger | **Gassenkenner:** Holzbohlen, Schotter und Gassen bremsen nicht (auf dem Campingplatz mit Gassen-Abkürzungen) | Campingplatz | **Familienpizza-Frisbee:** seitlich, prallt von den Banden, trifft mehrere |
| Hochzeitslimousine | hohe Spitze, lenkt schwer | **Prachtallee:** auf Asphalt etwas schneller (+1,5 %), auf der Standesamt-Allee deutlich (+4 %); die Dosenkette bremst jeden, der dicht dahinter fährt (statt Windschatten) | **Standesamt-Allee** (eigene Rennstrecke, entschieden 07.12.2026) | **Brautstrauß:** fliegt nach hinten, alle dort balgen sich darum und halten an |
| Müllwagen | panzerhaft, schiebt alle weg | **Sperrmüll:** Sandburgen, Krabben und Zwergen-Baustellen bremsen nicht; Wegpressen lädt die Sonderwaffe | Seebrücke und Hafen | **Pressladung:** Müllblock rast die Strecke entlang |
| Feuerwehr-Oldtimer | mittel, starke Bremse | **Wassertank:** Wasser und Lava bremsen nicht, sie füllen den Tank der Sonderwaffe | Vulkan-Freizeitpark | **Löschschaum-Flut:** Kegel nach vorn, schiebt Wagen weg und bremst sie |

Fremde Böden bremsen: Sand auf 82 %, Rasen 80 %, Bohlen 78 %, Wasser 70 %, Lava 55 % der Spitze. Die Promenade ist ganz aus festem Strandsand (Sebastian 07.12.2026): Er bremst alle Wagen leicht (96 %) und nimmt ihnen fast die Hälfte der Haftung, auch dem Eiswagen. Dessen Revier bleibt der Tiefsand im langen Bogen, dort rutscht und bremst er nicht. Hinter jedem Wagen fliegt auf Sand eine Sandfontäne, beim Driften stärker.

**Sonderwaffen laden wie in der Kampagne über Zusammenspiel**, nicht über Zeit: Drift-Turbo, Treffer mit Sonderkarten, Überholen und der Heimvorteil (Feuerwehr im Wasser, Müllwagen beim Wegpressen). Seit den Bot-Tests vom 07.12.2026 mit doppelten Werten (Drift-Turbo 16 %, Treffer 36 %, Überholen 6 %), damit sie rund dreimal je Rennen bereit ist.

**Sonderkarten aus Kühlboxen.** Vier Reihen Kühlboxen pro Runde. Wer durchfährt und keine Karte hat, bekommt nach einer Sekunde Glücksrad eine. Vorne im Feld eher Fallen und Verteidigung, hinten eher Aufholer; Knöllchen und Lichtschutzfaktor gibt es für den Führenden nie.

| Sonderkarte | Wirkung | Herkunft im Spiel |
| :--- | :--- | :--- |
| Doppelter Espresso | drei kurze Turbos, einzeln gezündet | die Chefin |
| Sprühsahne | Klecks auf der Strecke, wer drüberfährt, schleudert | Ware aus dem Eiswagen |
| Brausebombe | fliegt in Zielrichtung, prallt zweimal ab, dreht den ersten Wagen | Ware aus dem Späti |
| Möwenschwarm | jagt den Wagen direkt davor, klaut ihm die Sonderkarte (der Werfer bekommt sie) und nimmt ihm kurz die Sicht | Mutanten-Möwen |
| Zwergen-Baustelle | Trupp Gartenzwerge sperrt ein Stück Strecke und bremst stark; Turbo, Lichtschutzfaktor und Müllwagen walzen sie um | Gartenzwerg-Mob |
| Knöllchen | das Ordnungsamt hält den Führenden an, egal wo er ist | Ordnungsamt-Inspektor |
| Lichtschutzfaktor 50 | 6 s unverwundbar und schneller; wer gerammt wird, dreht sich | Sonnencreme |

**Hindernisse auf der Strecke** kommen aus den interaktiven Dingen des Bioms (10.2): Sonnencreme-Spuren als Turbo-Streifen, Sandburgen (bremsen hart, zerfallen und bauen sich wieder auf), Strandkrabben, die quer über die Strecke laufen. Weitere Strecken bringen ihre eigenen: Propangas-Flaschen und Dixi-Klos auf dem Campingplatz, Rasensprenger und Hecken-Abkürzungen im Kleingarten, Stege und Ladekran im Hafen, Lava-Bäche und Achterbahn-Booster im Freizeitpark.

**Kleine Rennregeln:** Kaltstart (Gas genau beim Los: Turbo; zu früh: abgewürgt), Windschatten (+6 %), Bande schiebt zurück, Remplern nach Gewicht, Menschen starten hinten (Startplätze 3 m auseinander), Computer-Fahrer mit Gummiband gegenüber den Menschen. Wer rückwärts über die Linie fährt oder abkürzt, bekommt keine Runde.

**Ziel (Sebastian 07.12.2026):** Wie im Hauptmodus gibt es das Rennen allein und im Koop mit zwei Leuten je Wagen. Zu zweit kommen wieder Waffen und Schüsse dazu, außerdem Abkürzungen und insgesamt mehr Aktion. Der Ausbau startet erst, wenn Koop und Einzelspieler im Hauptmodus weiter fortgeschritten sind; bis dahin bleibt das Rennen beim heutigen Stand.

**Ausgebaut (30.12.2026, Sebastian: „mache beide Modi fertig“):**

- **Fünf Besetzungen:** allein, zu zweit in einem Wagen, zu zweit in zwei Wagen (geteilter Bildschirm), online in einem oder zwei Wagen. In zwei Wagen fährt und wirft jeder selbst.
- **Schüsse (nur zu zweit in einem Wagen):** Der Schütze schießt mit dem Turm (Magazin 10, 1,4 s nachladen). Treffer bremsen leicht und bringen den Gegner ins Wackeln, bis er sich dreht; dafür gibt es Ladung für die Sonderwaffe. Die Computer schießen zurück.
- **Großer Preis:** alle sechs Strecken nacheinander, Punkte 10/8/6/4/2/1, am Ende Pokal und Gesamtstand.
- **Trinkgeld und Bestzeiten:** 15 bis 1 Trinkgeld je Platz, 60/35/20 für das Podest im Großen Preis, 5 für eine neue Bestzeit. Beste Renn- und Rundenzeit je Strecke werden gespeichert und in der Auswahl gezeigt.
- **Darstellung:** alle sechs Wagen mit ihren Modellen, Wagenwahl mit Drehteller und Streckenkarte, neue Anzeige mit Zwischenstand, Kartenfeld und Minikarte, Ergebnistafel. Strecken mit den Pixelmustern des Hauptspiels, Fahrbahnlinien, Spurrillen, Kulisse am Horizont, Dunst und Licht in den Tunneln.
- **Bot-Rennen (120 je Strecke, mit und ohne Schüsse):** Der Heimwagen gewinnt meist am häufigsten (24–45 %). Im Kleingarten lag der Müllwagen mit 39 % weit vor dem Mäher (11 %): Der Mäher ist auf seinem Rasen jetzt 8 % schneller, der Müllwagen lädt durch weggepresste Hindernisse nur noch im Hafen voll. Danach liegen beide dort gleichauf bei 25 bis 32 %. Weiter schwach: die Feuerwehr im Hafen und auf der Allee (3–7 %).

**Noch offen:** eigene Töne für die Sonderkarten, 2:2 mit zwei Wagen und vier Spielern, Abgleich mit Menschen.

---

## 13. Viralität und Clip-Momente

Jede Runde soll mindestens drei Momente liefern, die als 10-Sekunden-Clip funktionieren. Sie werden bewusst gebaut.

- **Dachsprung über die Horde:** Beide Figuren hechten im letzten Moment übers Dach, das Fahrzeug rollt durch die Horde und die Landung sprengt alles weg.
- **Kompromiss-Streit:** 6 s Bullet-Time, Countdown, Kapitäns-Token und Veto. Wer überstimmt wird, hat einen Grund zu meckern.
- **Gemeinsame Sonderkarte:** beide hupen gleichzeitig, Engelschor, der Bildschirm wird zu Eis am Stiel.
- **Spektakulärer Crash:** übertriebene Physik beim Wrack, Eis fliegt über den ganzen Bildschirm.
- **Anker-Schwung:** 180°-Kurve um einen Poller, das Heck fegt durch die Gegnermasse.
- **Bildschirm voller Gegner:** das Genre-Bild schlechthin, in 3D und mit einem fahrenden Eiswagen mittendrin.
- **Funkspruch der Chefin:** absurde Aufträge und Sticheleien im falschen Moment.

**Funktionen für Streamer und Clips**

- **Replay-Taste (gebaut 08.12.2026):** `R` oder die Teilen-/Aufnahme-Taste am Gamepad speichert die letzten 15 Sekunden zweimal: als Hochformat-Clip (1080 × 1920, der Ausschnitt folgt dem Wagen) für TikTok und Shorts und quer (1920 × 1080). Mit FFmpeg als MP4, sonst als AVI.
- **Streamer-Modus (gebaut 08.12.2026):** blendet IP-Adressen und Steam-Namen von Mitspielern aus und schreibt Zeit, Abschnitt, Kette und Punkte in Textdateien für OBS. Die Musik ist ohnehin eigens erzeugt. Kein Konto nötig. Zuschauer-Voting über Twitch entfällt vorerst, weil es eine Twitch-Entwickler-App braucht; größere Schrift fehlt noch (das HUD wird ohnehin doppelt hochskaliert).
- **Duo-Karte am Rundenende:** wer gefahren ist, Kills, Crashs und eine lustige Bilanz („3-mal die Chefin ignoriert“), teilbar als Bild.

---

## 14. Preis, Geschäftsmodell, Post-Launch

Einmalkauf, keine Mikrotransaktionen, keine laufenden Kosten (weder Server noch KI).

- **Preis:** 7,99 $, Start mit 20 % Rabatt. Im Bereich von Megabonk und CloverPit, ein Impulskauf für zwei.
- **Friend's Pass (Hauptweg):** kostenloser Client, mit dem der Partner ohne Kauf mitspielt. Regeln: Er kann nur einer Lobby beitreten, deren Host das Spiel besitzt, nutzt dort alle Inhalte und Freischaltungen des Hosts, kann aber selbst nicht hosten und hat keinen eigenen Meta-Fortschritt. Wer selbst hosten oder eigenen Fortschritt will, kauft.
- **Duo-Paket (Zusatz):** zwei Kopien als Steam-Bundle mit Rabatt, vor allem zum Verschenken. Kostet nichts in der Pflege.
- **Kostenlose Demo** mit einem Biom und einem Fahrzeug, sobald Vertical Slice und Store-Seite stehen. Ohne Next Fest (abgesagt 05.12.2026); den Demo-Start legt Sebastian fest.
- **Early Access:** Start mit drei Biomen (1–3) und vier Fahrzeugen, ohne festes Datum: Sebastian startet, wenn er das Spiel für fertig, ausgereift und gut hält (05.12.2026). Während des Early Access kommen Seebrücke/Hafen sowie Pizza-Roller und Feuerwehr-Oldtimer als kostenlose Updates.
- **Version 1.0:** nach rund vier bis sechs Monaten Early Access, mit Vulkan-Freizeitpark, Finalboss und Schwierigkeitsstufen. Fünf Biome, sechs Fahrzeuge.
- **Demo-Regel:** Die Demo zeigt nichts, was der Early-Access-Start nicht hält (keine Sonderwerte oder Inhalte nur für die Demo). Bei TerraTech Legion kamen mehrere Verrisse von Demo-Spielern, denen die Vollversion schlechter gefiel.
- **Unstable-Zweig:** Balance-Patches laufen vorher als öffentlicher Beta-Zweig auf Steam (wie bei TerraTech Legion).
- **Nach 1.0:** kleine Erweiterungen (Preis noch offen, eher unter 2,99 $; Vorbild TerraTech Legion: neues Fahrzeug mit eigener Schützen-Aufgabe als kleines DLC, neues Biom als Gratis-Update), danach Ports für Switch und PlayStation (CloverPit ging diesen Weg ein Jahr nach Start).
- **Sprachen zum Start:** Deutsch, Englisch, vereinfachtes Chinesisch, Japanisch, Spanisch, Portugiesisch (Brasilien), Russisch.

---

## 15. Technik und Produktions-Pipeline

Im fertigen Spiel läuft keine KI. KI beschleunigt nur die Entwicklung.

### 15.1 Engine, Rendering, Performance

- **Engine:** Godot 4.7.2 mit C# (.NET 8; Umstieg auf Godot 4.8 und .NET 10 geplant, sobald 4.8 stabil ist). (Die Frage „Godot oder Unity“ aus dem Konzept ist damit entschieden.)
- **Simulation:** strikter Fixed Timestep mit 60 Hz für Physik, Trefferabfragen und Netcode-Ticks.
- **Ziel:** 60 FPS auf dem Steam Deck.
- **PS1-Render-Pipeline:** interne Auflösung 960 × 540 mit Nearest-Upscaling, abschaltbarer Vertex-Snapping- und Affine-Texture-Shader, Dither-Transparenz für verdeckende Objekte, max. 25.000 Dreiecke pro Frame.
- **Massen-Gegner (datenorientiert):** keine `RigidBody3D`-Nodes für Gegner. Gegner sind C#-Structs in einem flachen Array, Kollision über ein 2D Spatial Hash Grid (XZ, 4 × 4 m Zellen), Rendering per `MultiMeshInstance3D` (GPU-Instancing).
- **Limits:** max. 400 aktive Gegner, 600 gepoolte Projektile (keine GC-Spikes), 80 dynamische Props.

### 15.2 Netzwerk und Koop

- **Transport:** Steamworks Networking Sockets über Valves Relay (SDR). Keine eigenen Server.
- **Host-autoritativ:** Der Host berechnet Physik und Simulation. Weil beide im selben Fahrzeug sitzen, gibt es nur ein Spieler-Physikobjekt.
- **Rollen-Entkopplung:** Clients senden neutrale `PlayerInputPacket`s (`StickLeft`, `AimWorldXZ`, `ButtonsBitmask`). Der Host ordnet `Peer_1`/`Peer_2` dynamisch `DriverSlot` bzw. `GunnerSlot` zu.
- **Gegen Latenz:** Client-Side Prediction der Fahrzeugbewegung beim Gast (30-Hz-Snapshots vom Host) und 150 ms Rewind-Toleranz für Greifhaken und Schüsse.
- **Reconnect (geplant, noch nicht gebaut):** Der komplette Run-State passt in unter 15 KB. Heute endet die Runde bei Verbindungsabbruch.
- **Unterstützt:** Couch-Koop, Online-Koop, Remote Play Together, Friend's Pass.

### 15.3 System-Architektur und Telemetrie

- **Unified Stat System:** `ModifiableStat` mit `BaseValue`, `FlatBonus`, `PercentAdditive`, `PercentMultiplicative`.
- **Gameplay Event Bus:** zentrale C#-Events, z. B. `OnDriftStarted`, `OnEnemyRammed`, `OnPropHooked`, `OnRoleSwapped`, `OnDeliveryCompleted`.
- **Daten:** Waffen, Evolutionen, Karten und Biom-Tabellen als Godot-`Resource` (`.tres`). Gegner-Archetypen liegen als Tabelle im Kern (`core/Combat/EnemyArchetype.cs`: Lebenspunkte, Radius, Tempo, Kontaktschaden, Bewegungsart, Immunitäten), weil der Kern ohne Godot läuft und die Bot-Simulation dieselben Werte braucht. Neue Gegner = neue Zeile, kein neues Feld im Struct.
- **Blame-Tracker:** zählt Missgeschicke im Hintergrund, speist Chefin-Funksprüche und Duo-Statistik.
- **Replay-Puffer (gebaut 08.12.2026, Sebastian wollte ihn trotz Kürzungsvorschlag im Review):** Ringpuffer der letzten 15 Sekunden mit 30 Bildern je Sekunde, schon beim Aufnehmen als JPEG komprimiert (ca. 20 bis 40 MB statt 120 MB), dazu der Ton vom Master-Bus. Export als AVI (Motion-JPEG, ohne Encoder), mit FFmpeg weiter zu MP4 (H.264/AAC, 1080 × 1920 und 1920 × 1080, harte Pixel). Code `core/Clips/`, `game/src/Clips/`.

### 15.4 Balancing und QA

- Umgesetzt als `tools/Simulation` (`dotnet run -c Release -- --runs=16`, `--unverwundbar` für Minute 7 bis 15, `--only=…`, `--out=…`), läuft in CI mit. Ursprüngliche Planung: `--headless --simulate=5000`: zwei deterministische Testbots (*Ramm-Fahrer* und *Artillerie-Fahrer*) spielen 5.000 Runs in wenigen Minuten und schreiben eine Telemetrie-CSV (Winrate, Treibstoff-Notstände, DPS pro Waffe/Karte).
- Der Mensch entscheidet, welche Builds stark sein sollen.

### 15.5 Produktions-Pipeline (solo, KI-gestützt)

Das Projekt bleibt eine Solo-Produktion mit Claude Code als Werkzeug. Extern kommen höchstens Sprachaufnahmen und Muttersprachler-Prüfungen dazu.

| Bereich | Werkzeug und KI-Einsatz | Mensch entscheidet / macht |
| :--- | :--- | :--- |
| Code | Claude Code schreibt C#-Systeme, `.tscn`-Szenen, `.tres`-Daten, `.gdshader`, Bot-Simulationen und Netcode-Stresstests direkt im Repo | Architektur, Spielgefühl, Code-Review |
| 3D-Modelle | Blockbench mit MCP-Brücke: Claude baut Blockout, gruppiert Teile (`chassis`, `wheel_fl`, `turret_mount`), prüft per Screenshot, exportiert `.glb` nach Godot. Dazu eigene Blockbench-Export-Plugins und Skripte auf `.bbmodel`-JSON | finaler Feinschliff jedes Fahrzeugs und Gegners von Hand in Blockbench |
| Texturen, Billboards, UI | Aseprite CLI, Batch-Export (`aseprite -b … --sheet atlas.png --data atlas.json`); Effekte als 4–6-Frame-Loops über `AnimatedSprite3D` (Y-Billboard) | Palette und Pixel-Art |
| Animation | keine Keyframes; prozedural per C#-Federphysik und Vertex-Shader | Gefühl und Timing |
| Audio | Retro-SFX per Python-Skript; Chefin-Sprachaufnahmen per FFmpeg-Batch durch Walkie-Talkie-Filter; Musik-Entwürfe lokal mit ACE-Step 1.5 (Plan: [MUSIKLISTE.md](MUSIKLISTE.md)) | Musik-Auswahl, Schnitt, Bimmel-Motiv, Sprecher (Menschen); ACE-Step-Musik geht final ins Spiel und wird offengelegt (17.1) |
| Texte und Lokalisierung | KI-Entwürfe für Karten, Funksprüche und Übersetzungen; Godot-`.csv` mit automatischem UI-Überlauf-Check | finale Texte selbst, Prüfung durch Muttersprachler |
| Prototyp-Grafik | Platzhalter in frühen Tests | werden vor jeder veröffentlichten Version entfernt |

**Steam-KI-Offenlegung (Linie seit 05.12.2026: offen):** Weil die Musik aus ACE-Step 1.5 stammt (17.1), zeigt die Store-Seite ohnehin einen KI-Hinweis. Das frühere Ziel einer Seite ohne Hinweis ist damit erledigt. Das Spiel tritt offen als Solo-Projekt mit KI-Werkzeugen auf: Der Hinweis nennt Musik, KI-Rohformen der Modelle und KI-Textentwürfe und sagt, was von Hand kommt. Code-Werkzeuge gelten laut Steam als Effizienz-Werkzeuge und sind nicht offenzulegen. Jedes Modell wird weiter von Hand fertiggestellt, jetzt aus Stilgründen. Texte für Formular und Store-Seite: [KI-OFFENLEGUNG.md](KI-OFFENLEGUNG.md).

---

## 16. Produktionsplan, Kennzahlen, Risiken

### 16.1 3-Wochen-Prototyp

| Woche | Fokus (Produktions-Code) | Bewusste Platzhalter |
| :--- | :--- | :--- |
| 1 | Fahrzeug-Controller, Kamera, 3-Stufen-Physik: Arcade-Drift, Boost, Dachsprung-Dodge, `KoopCameraRig` (−52°/−70°), zerstörbare Hindernisse, Anker-Poller | kein Multiplayer, keine Waffen, keine Menüs, Greybox |
| 2 | Spatial Hash Grid, Waffen, Greifhaken: Gegner-Array (300 Kapseln), Softeis-Werfer, Waffelrad, Streuselkanone, Magnet-Greifhaken, XP- und Treibstoff-Drops | ein Biom (Strand-Arena), ein Fahrzeug (Eiswagen), keine Bosse |
| 3 | Steamworks-P2P und Kartensystem: Peer-zu-Rolle-Zuordnung, Client-Side Prediction, 6-s-Kartenwahl mit Veto und Kapitäns-Token, 6 Kompromiss- und 2 Sonderkarten, 15-Minuten-Timer | kein Meta-Fortschritt, Platzhalter-SFX, nur DE/EN |

**Abnahme nach Tag 21:** Playtest mit 5 externen Duos über Steam. Weiter zum Vertical Slice, wenn Fahren und Zielen für den Gast ohne spürbaren Lag funktionieren und mindestens 4 von 5 Duos sofort eine zweite Runde spielen wollen.

### 16.2 Phasen bis zum Start

Nach jeder Phase entscheidet ein Go/No-Go, ob es weitergeht.

1. **Prototyp (3 Wochen):** siehe 16.1. Frage: Ist Fahren plus Schießen zu zweit lustig?
2. **Clip-Test (1 Woche):** fünf kurze Clips auf TikTok, X und YouTube Shorts. Frage: Reagieren Menschen auf den Hook?
3. **Vertical Slice (6 Wochen):** ein Biom fertig, zwei Fahrzeuge, alle Kartentypen, ein Boss, finaler Look. Steam-Seite geht online.
4. **Demo (4 Wochen):** Demo und Friend's Pass, Kontakt zu Streamern, Discord aufbauen. Kein Next Fest (abgesagt 05.12.2026).
5. **Early-Access-Inhalt (6 Wochen und mehr):** Biome 1–3, vier Fahrzeuge, Meta-Fortschritt, Solo-Doppelsteuerung, Übersetzungen. Läuft parallel zur Demo; Fahrzeug 2 und Biom 2 dürfen schon nach dem Prototyp-Go als Greybox entstehen.
6. **Early-Access-Start:** sobald die EA-Reife erreicht ist (Umsetzungsplan, Abnahme M5) und Sebastian das Spiel für fertig hält; danach wöchentliche Fehlerbehebungen und alle zwei bis drei Wochen ein Inhalts-Update (Hafen, Pizza-Roller, Feuerwehr-Oldtimer).
7. **Version 1.0 (4–6 Monate nach EA-Start):** Vulkan-Freizeitpark mit Finalboss, Schwierigkeitsstufen. Fünf Biome, sechs Fahrzeuge.

Es gibt keine festen Termine (05.12.2026). Die Reihenfolge der Phasen und ihre Abhängigkeiten stehen im Umsetzungsplan.

### 16.3 Kennzahlen und Go/No-Go

Die Schwellen sind eigene Zielwerte, keine Branchenstandards.

| Phase | Messen | Weiter, wenn |
| :--- | :--- | :--- |
| Prototyp | Testrunden mit 5 fremden Duos | mind. 4 von 5 wollen sofort noch eine Runde, Gast-Steuerung lagfrei |
| Clip-Test | Aufrufe, Teilen, Kommentare wie „wo kann ich das spielen?“ | mind. ein Clip läuft deutlich besser als der Kanal-Durchschnitt |
| Steam-Seite | Wunschlisten pro Woche | stetiges Wachstum ohne bezahlte Werbung |
| Demo | mittlere Spielzeit, Anteil Koop-Runden, Wunschlisten-Sprung zum Demo-Start | mittlere Spielzeit über 30 Minuten |
| Start | Reviews und Verkäufe der ersten Woche | über 85 % positive Reviews |

### 16.4 Risiken und Gegenmaßnahmen

| Risiko | Gegenmaßnahme |
| :--- | :--- |
| Genre ist überfüllt, Spieler erkennen Klone | Rollen-Split, Dachsprung und Kompromiss-Karten in jedem Clip und auf der ersten Store-Seite zeigen |
| Nähe zu RIGMAROLE und Co-Drive Chaos | beide vorab anspielen. Abgrenzung: genau zwei Rollen, kurze Bullet-Heaven-Runden, Humor-Setting |
| Vergleich mit TerraTech Legion (Fahrzeug-Survivors, solo) | nicht beim Bausystem mithalten wollen; Tiefe kommt aus der Absprache zu zweit. Store-Text: „Fahrzeug-Survivors, aber einer fährt, einer schießt“ |
| Solo macht keinen Spaß, schlechte Reviews | Solo-Doppelsteuerung früh testen; Friend's Pass senkt die Hürde, einen Partner zu finden; ehrlich „für zwei gemacht“ sagen |
| Koop-Chaos kippt in Frust oder Motion Sickness | keine Steuerungs-Sabotage, aktiver Dachsprung, zerstörbare Umgebung, Katapult-Rampen statt Sackgassen |
| Netzwerk-Latenz macht Steuern als Gast schwammig | Bewegungsvorhersage, Rewind-Toleranz, frühe Online-Tests über große Entfernungen |
| KI-Hinweis auf Steam schreckt Teile des Publikums ab | offen und vollständig offenlegen statt beschönigen ([KI-OFFENLEGUNG.md](KI-OFFENLEGUNG.md)); keine KI-Bilder in Capsule und Werbung; Herkunft jedes Assets in [ASSETS.md](ASSETS.md) belegen |
| Schnelle KI-Klone nach einem Erfolg | Tempo bei Updates, Community auf Discord, eigener PS1-Look mit Feinschliff von Hand, Humor der Chefin |
| Friendslop-Müdigkeit | echte Tiefe durch Builds, Evolutionen und Status-Kombos |

---

## 17. Entscheidungen und offene Punkte

### 17.1 Entschieden am 2. Dezember 2026

| Thema | Entscheidung | Wo eingearbeitet |
| :--- | :--- | :--- |
| Early Access | Ja. EA-Start mit Biomen 1–3 und vier Fahrzeugen, 1.0 mit fünf Biomen und sechs Fahrzeugen | 9, 10.2, 14, 16.2 |
| Vulkan-Freizeitpark und Finalboss | kommen erst mit Version 1.0 | 10.2, 10.3, 14 |
| Team | bleibt Solo-Pipeline mit Claude Code | 15.5 |
| Friend's Pass vs. Duo-Paket | Friend's Pass als Hauptweg, Duo-Paket als Geschenk-Option | 14 |
| Setting | Eiswagen/Speedy Späti bleibt; Fahrschulwagen kommt als freischaltbares Fahrzeug dazu | 3, 9 |
| Boxenstopp und Drive-Thru | eine Zone: Lieferstopp | 5.3, 11.2 |
| Kapitäns-Token und Kompromiss-Karten | Token darf auch Kompromiss-Karten durchdrücken, Veto ist die Bremse | 7.2, 7.3 |
| Sonderwaffe | Ladung, keine Munition. Seit 06.12.2026: jedes Fahrzeug hat eine eigene Sonderwaffe (Eiswagen: Eiskugel), sie lädt über Abschüsse, Schützen-Aufgaben und Lieferstopps statt über Zeit; der Schütze feuert, beide sehen die Ladung | 4, 4.3, 9 |
| Belohnung 1. Boss | Evolutions-Kiste, Bedingung bleibt | 7.1, 10.3 |
| Schwerer Unterboden | Nachteil +30 % Treibstoffverbrauch | 7.3 |
| Dritte Prototyp-Waffe | Streuselkanone | 16.1 |
| Solo-Doppelsteuerung | Auto-Gas, Belegung wie in 12; Eissorte wechselt solo automatisch (04.12.2026) | 12 |
| Kamera-Umschalter | Prototyp: `F1`; fertiges Spiel: Option in den Einstellungen | 5.5 |
| Schussfelder (03.12.2026) | Fahrzeug-Eigenschaft statt Schwierigkeitsgrad; Eiswagen rundum mit Klappen-Bonus; „Nur aus der Klappe“ als späterer Herausforderungs-Modifikator | 9 |
| Engine | Godot 4.7.2 mit C# (Version in `.godot-version`) | 15.1 |
| Schützen-Aufgaben (04.12.2026) | Eissorten gegen farbige Mützen und Bestellungen durch die Klappe; Überhitzung mit aktivem Nachladen bleibt | 4.1 |
| Stehenbleiben und Automatik-Waffen (04.12.2026) | Waffelräder drehen nur bei Fahrt voll, Streusel nur beim Driften, Lautsprecher beim Drift-Turbo, Feuer nur in Fahrt | 4 |
| Weitere Fahrzeuge (04.12.2026) | jedes Fahrzeug bekommt eine eigene Schützen-Nebenaufgabe (Vorschläge in 4.2) | 4.2 |
| Zusätzliche Modi (04.12.2026) | Zombiemeister sowie Duell/Wettkampf 1:1 und 2:2 mit Sabotage werden aufgenommen; 1:1 mit Solo-Doppelsteuerung | 12.1 |
| Musik (04.12.2026) | Musik wird lokal mit ACE-Step 1.5 erzeugt und final verwendet; die KI-Nutzung für Musik wird im Steam-Formular und auf der Store-Seite offengelegt | 3, 15.5, [MUSIKLISTE.md](MUSIKLISTE.md) |
| Next Fest (05.12.2026) | keine Teilnahme am Steam Next Fest; alle Fest-Fristen (Anmeldeschluss, Presse-Vorschau, Demo-Prüfung) sind aus dem Plan gestrichen | 14, 16.2, [UMSETZUNGSPLAN.md](UMSETZUNGSPLAN.md) |
| Early-Access-Termin (05.12.2026) | kein festes Datum; Sebastian startet den Early Access, wenn er das Spiel für fertig, ausgereift und gut hält. Messlatte ist die EA-Reife-Liste (Plan, M5) | 14, 16.2 |
| Signatur „Lieferdienst mit Ketten“ (06.12.2026) | Trinkgeld-Kette, die wie Eis schmilzt, drei Tagesaufträge der Chefin pro Runde, Rang S bis D und Bestenliste getrennt nach Solo und Duo. Der Wagen als Unikat (Trophäen, sichtbare Schäden) ist die zweite Schicht, gebaut 07.12.2026 | 11.2.1, [SPIELGEFUEHL-2026-12.md](review/SPIELGEFUEHL-2026-12.md) |
| Rennmodus (07.12.2026) | Zusätzlicher Spielmodus „Großer Preis“: Kart-Rennen mit den sechs Wagen auf Strecken aus den Biomen, Heimvorteil des Originalwagens, Sonderwaffen bleiben, eigene Sonderkarten und Hindernisse aus dem Setting. Alle sechs Strecken gebaut, je eine pro Biom plus die „Standesamt-Allee“ als Heimstrecke der Limousine, mit Abkürzungen (07.12.2026). Ziel: allein und zu zweit je Wagen, zu zweit mit Waffen, Schüssen, Abkürzungen und mehr Aktion; Ausbau erst, wenn Koop und Einzelspieler im Hauptmodus weiter sind (07.12.2026). Ausgebaut am 30.12.2026 | 12.2 |
| Replay-Taste und Streamer-Modus (07.12.2026) | Replay-Export wird gebaut (gegen die Kürzung aus dem Review), Streamer-Modus nur mit dem, was ohne fremde Konten geht; Twitch-Voting entfällt vorerst. Gebaut 08.12.2026 | 13, 15.3 |
| Eiswagen-Grafik (05.12.2026) | der Blockout aus Blockbench gefällt Sebastian als Grafik; Pixel-Textur und Feinschliff folgen | 3, [ART-BIBLE.md](ART-BIBLE.md) |
| Voxel-Paletten-Look (08.12.2026) | Der Look ist offiziell Voxel aus Blockbench mit den Farben der 32er-Palette (statt glatter PS1-Modelle mit Pixeltexturen). Böden bekommen Pixelmuster aus dem Boden-Shader, jedes Biom eigenes Licht, Himmel, Nebel und Umland. Meshy und Asset-Packs sind kein Hauptweg (Stilbruch). Reihenfolge des Grafikplans: Umgebung und Licht, Requisiten per Blockbench-Skript, Lebendigkeit, zuletzt Pixeltexturen | 3, [ART-BIBLE.md](ART-BIBLE.md) |
| Gutachten Paket D (11.12.2026) | Sebastian setzt die Punkte 6, 17, 19, 20 und 31 der Gutachten-Auswertung um: Kunden kommen als Paar links und rechts; Fahrschul-Schild „Abzweigung“ (Fahrer wählt); Lieferstopps 2 und 3 als Durchfahrt und Wahl; Boss-Sieg 5 Kettenglieder; Evolution mit eigenem Jubel; Endbildschirm nach dem Wrack mit Hauptursache, Tipp und Build-Vorschlag; Final-Sprint mit Fanfare, schnellerer Musik und großem Pfeil. Überhitzung bleibt bis zum Duo-Test (Bot-Vergleich ohne klaren Unterschied) | 5.3, 11.2.1, [PROTOTYP.md](PROTOTYP.md) |

| Evolutionen und Kartenfamilien (19.12.2026, Gutachten 18.12., Punkt 16) | Je zentrale Waffe eine Evolution (neu: Regenbogen-Spur, Sahne-Streubombe, Bimmel-Bass, Abrissbirne), fünf Kartenfamilien Drift, Frost und Rammen, Greifhaken, Bimmel, Explosionen mit 11 neuen Karten und Familien-Gewichtung im Angebot | 7.1, 7.3, 7.4 |
| Einstieg und Solo (11.12.2026, Gutachten 7 und 8) | Hof-Tor öffnet erst nach der ersten Bestellung; Systeme kommen über die ersten drei Runden (Tagesaufträge und Funk-Aufträge ab Runde 2, Kompromiss- und Sonderkarten ab Runde 3, Bimmel seit 18.12. ab Runde 1; online nach dem Profil des Hosts); Solo ist standardmäßig „entspannt“ (nur fahren, Wagen schießt und bedient selbst), Doppelsteuerung bleibt Option | 11.3, 12 |
| Schütze entlasten (19.12.2026, zweites ChatGPT-Gutachten 10, 14, 17) | Überhitzung nur noch mit der Kompromiss-Karte Überdruck-Ventil; Krabbe in Minute 7 mit 1.600 HP und halbem Gedränge; Kartenwahl höchstens alle 22 s mit Doppel-Aufwertung. Bot-Bericht `docs/review/SCHUETZE-ENTLASTEN-2026-12-19.md` | 4.1, 7.2, 10.3 |

Die Mechanik-Punkte hat Claude empfohlen, Sebastian hat sie am selben Tag bestätigt.

### 17.2 Noch offen

1. **Preis der Erweiterungen nach 1.0:** noch unklar, eher günstiger als 2,99 $.
2. **Setting-Test (optional):** Im Clip-Test (Phase 2) können zur Absicherung Standbilder alternativer Settings (Fahrschule, Umzug, Rentnerpaar im Wohnmobil) gegen den Eiswagen getestet werden.
3. **KI-Linie:** Linie „offen“ ist umgesetzt (05.12.2026, [KI-OFFENLEGUNG.md](KI-OFFENLEGUNG.md)); für den Store-Absatz hat Sebastian Ton A gewählt, Feinschliff folgt. Vor dem Absenden des Formulars die Steam-Regeln neu prüfen.
4. **Sprachaufnahmen der Chefin:** selbst einsprechen oder Sprecherin buchen.
5. **Eigenveröffentlichung oder Publisher?** Weiterhin offen (CloverPit hatte einen).
6. **Konkurrenz anspielen:** RIGMAROLE und Co-Drive Chaos vor Produktionsstart anspielen. TerraTech Legion ist analysiert (Kapitel 2); kurz anspielen lohnt fürs Rammen-Gefühl, die Demo ist kostenlos.
7. **Abschlussboss im Early Access:** erledigt 08.12.2026, jedes Biom hat einen eigenen Abschlussboss (10.3). Offen bleibt das Urteil nach dem Menschen-Test.
8. **Schützen-Aufgaben der anderen Fahrzeuge:** Vorschläge in 4.2 bestätigen oder ändern. Der Müllwagen ist seit 07.12.2026 als Greybox mit Förderband und Anwohnern spielbar und wartet auf den Menschen-Test.
9. **Zeitpunkt der Zusatzmodi:** Zombiemeister und Duell/Wettkampf vor oder nach 1.0.
10. **Rennmodus (12.2):** Heimstrecken bestätigen (so gebaut am 07.12.2026: Eiswagen Strand, Pizza-Roller Campingplatz, Mäher Kleingarten, Müllwagen Hafen, Feuerwehr Vulkan-Freizeitpark). Die Limousine bekommt die eigene Strecke „Standesamt-Allee“ (entschieden 07.12.2026). Zu zweit geht seit dem 30.12.2026 beides: ein Wagen oder zwei Wagen (geteilter Bildschirm, online). Offen ist noch, ob der Rennmodus zum EA-Start gehört.
11. **Nach dem Start (Prüfpaket 11.12.2026, Punkt 32):** Wagen-Meilensteine (z. B. 100 Runden im Müllwagen) mit Lackierungen als Belohnung, ohne Werte. Erst nach dem EA-Start und den Duo-Tests entscheiden.

---

## Anhang A: Was die Ausarbeitung ersetzt hat

| Thema | Konzept (alt, ersetzt) | Gesamtstand (gilt) |
| :--- | :--- | :--- |
| Nachteile der Kompromiss-Karten | Zielen wackelt, Lenkung träger, Sicht blockiert | nur taktische Risiken (Treibstoff, Schaden, Ölspur); Duo-Synergie-Karten neu |
| Freiwilliger Rollentausch | 2 s, in denen niemand fährt oder schießt | Dachsprung-Dodge: 0,8 s Sprung, Unverwundbarkeit, Druckwelle, 12 s Abklingzeit |
| Verpasster Rollentausch | Fahrer „übermüdet“, Lenkung schwankt | Ordnungsamt-Inspektor (Elite) erscheint; Zone gibt Reparatur, Treibstoff, Upgrade-Kiste |
| Schütze und Magnet | Schütze sammelt Gegenstände per Magnet | Fahrzeug sammelt selbst; Schütze hat den Magnet-Greifhaken |
| Kartenwahl | beide stimmen zu; wer zuerst zustimmt, wählt beim nächsten Mal zuerst; Zufallskarte bei Uneinigkeit | 6 s Bullet-Time, Teamgeist-Bonus, Kapitäns-Token, 1 Veto pro Spieler |
| Kartentypen | Kompromiss-Karten + schwächere normale Karten | vier Typen: Standard, Kompromiss, Duo-Synergie, Chaotische Sonderkarten |
| Rundenstruktur | Überleben in drei Akten | drei Lieferetappen mit Drive-Thru-Zonen und Final-Sprint |
| Hindernisse | nicht näher definiert | 3-Stufen-Kollision, zerstörbare Umgebung, Katapult-Rampen |
| Tutorial | nicht definiert | diegetisches Onboarding im Hof |
| Solo-Modus | Solo mit Begleiter + Solo-Doppelsteuerung | nur Solo-Doppelsteuerung; Begleiter gestrichen |
| Mitspielen ohne Kauf | Remote Play Together | zusätzlich kostenloser Friend's Pass |
| Engine | Godot 4 oder Unity | Godot 4.3+ mit C# (.NET 8) |
| Umfang | EA: 3 Biome, 4 Fahrzeuge; 1.0: 5 Biome, 6 Fahrzeuge | bleibt so (Entscheidung 02.12.); die Angabe „1.0 = 3 Biome, 4 Fahrzeuge“ der Ausarbeitung gilt für den EA-Start |
| Boxenstopp und Lieferung | Pause-Zone alle 4 Minuten | eine gemeinsame Zone: Lieferstopp |
| Sonderwaffe | Munition | Ladung über Zusammenspiel (06.12.2026, vorher über Zeit) |

## Anhang B: Kamera-Rig (Referenz-Code)

Aus der Ausarbeitung übernommen, unverändert.

```csharp
using Godot;

public partial class KoopCameraRig : Node3D
{
    [ExportGroup("Targets")]
    [Export] public Node3D VehicleTarget { get; set; }
    [Export] public Camera3D Camera { get; set; }

    [ExportGroup("Angle Presets")]
    [Export] public float Angle34Deg = -52.0f;
    [Export] public float Distance34 = 22.0f;
    [Export] public float AngleSteepDeg = -70.0f;
    [Export] public float DistanceSteep = 25.5f;

    [ExportGroup("Coop Framing & Zoom")]
    [Export] public float FollowLerpSpeed = 8.0f;
    [Export] public float LookAheadDriver = 2.5f;
    [Export] public float LookAheadGunner = 1.5f;
    [Export] public float MaxSpeedZoomOut = 5.0f;

    private bool _useSteepAngle = false;
    private float _currentPitchDeg;
    private float _currentDistance;
    private Vector3 _gunnerAimDirXZ = Vector3.Zero;
    private readonly Plane _aimPlane = new Plane(Vector3.Up, 1.0f);

    public override void _Ready()
    {
        _currentPitchDeg = Angle34Deg;
        _currentDistance = Distance34;
        Camera.Projection = Camera3D.ProjectionType.Perspective;
        Camera.Fov = 45.0f;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.F1)
            _useSteepAngle = !_useSteepAngle;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (VehicleTarget == null || Camera == null) return;
        float dt = (float)delta;

        float targetPitch = _useSteepAngle ? AngleSteepDeg : Angle34Deg;
        float targetBaseDist = _useSteepAngle ? DistanceSteep : Distance34;

        float speedFactor = 0.0f;
        if (VehicleTarget is RigidBody3D rb)
            speedFactor = Mathf.Clamp(rb.LinearVelocity.Length() / 25.0f, 0.0f, 1.0f);

        _currentPitchDeg = Mathf.Lerp(_currentPitchDeg, targetPitch, dt * 6.0f);
        _currentDistance = Mathf.Lerp(_currentDistance, targetBaseDist + (speedFactor * MaxSpeedZoomOut), dt * 4.0f);

        Vector3 forwardXZ = -VehicleTarget.GlobalTransform.Basis.Z;
        forwardXZ.Y = 0;
        forwardXZ = forwardXZ.Normalized();

        Vector3 desiredFocus = VehicleTarget.GlobalPosition
                               + (forwardXZ * LookAheadDriver)
                               + (_gunnerAimDirXZ * LookAheadGunner);

        GlobalPosition = GlobalPosition.Lerp(desiredFocus, dt * FollowLerpSpeed);
        RotationDegrees = new Vector3(_currentPitchDeg, 0.0f, 0.0f);
        Camera.Position = new Vector3(0.0f, 0.0f, _currentDistance);
    }

    public Vector3 UpdateAndGetGunnerAimWorld(Vector2 screenMousePos, Vector2 gamepadRightStick)
    {
        Vector3 targetWorld = VehicleTarget.GlobalPosition;
        if (gamepadRightStick.LengthSquared() > 0.04f)
        {
            _gunnerAimDirXZ = new Vector3(gamepadRightStick.X, 0.0f, gamepadRightStick.Y).Normalized();
            targetWorld = VehicleTarget.GlobalPosition + (_gunnerAimDirXZ * 10.0f);
        }
        else
        {
            Vector3 rayOrigin = Camera.ProjectRayOrigin(screenMousePos);
            Vector3 rayDir = Camera.ProjectRayNormal(screenMousePos);
            Vector3? hit = _aimPlane.IntersectsRay(rayOrigin, rayDir);
            if (hit.HasValue)
            {
                targetWorld = hit.Value;
                Vector3 delta = targetWorld - VehicleTarget.GlobalPosition;
                delta.Y = 0;
                _gunnerAimDirXZ = delta.LengthSquared() > 0.1f ? delta.Normalized() : Vector3.Zero;
            }
        }
        return targetWorld;
    }
}
```

## Anhang C: Quellen

**Projektquellen** (unter `docs/quellen/`)

- `Konzept_Zwei_am_Steuer.pdf`: ursprüngliches Konzept vom 29.11.2026, 13 Seiten. Enthält keine eingebetteten Kommentare oder Annotationen, nur Links zu den Marktquellen.
- `zwei_am_steuer_game_design_tech_spec_export.md`: ausgearbeitetes Gameplay- und Technik-Konzept.

**Marktquellen aus dem Konzept** (Links im PDF)

- Marktanalyse: Erfolgreiche Indie- und KI-Spiele 2025–2026 (eigener Bericht)
- How To Market A Game: State of Bullet Heavens 2026
- How To Market A Game: Spieler erkennen Klone
- Bottom Feeder: Survivors-likes und Couch-Koop
- Recognizing Patterns: Koop dominiert Demos und Wunschlisten
- Notebookcheck: Megabonk-Verkäufe
- Steam-Seiten: RIGMAROLE, Driveloop: Survivors, Co-Drive Chaos, Rogue Tanks; Steambase: Dungeons & Drivers
- Icon Era: Vampire Survivors Spielerzahlen seit dem Koop-Update
- Game Developer: CloverPit-Konsolenversionen
- Outlook Respawn: Steam-Offenlegungsregeln für KI seit Januar 2026

**Konkurrenzanalysen** (unter `docs/analysen/`)

- `terratech-legion.md`: TerraTech Legion, Stand 04.12.2026, mit allen Web-Quellen
