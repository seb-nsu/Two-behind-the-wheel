# Zwei am Steuer – Game Design Document (Gesamtstand)

**Stand:** 2. Dezember 2026 · **Arbeitstitel:** Zwei am Steuer · **Plattform:** PC/Steam (Steam Deck verifiziert als Ziel) · **Preis:** 7,99 $

Dieses Dokument führt zwei Quellen zu einem widerspruchsfreien Stand zusammen:

1. **Ursprüngliches Konzept** vom 29.11.2026 (`docs/quellen/Konzept_Zwei_am_Steuer.pdf`): Pitch, Markt, Setting, Figuren, Fahrzeuge, Gegner, Meta-Fortschritt, Geschäftsmodell, Produktionsplan.
2. **Ausarbeitung** (`docs/quellen/zwei_am_steuer_game_design_tech_spec_export.md`): verfeinerte Mechaniken, Kamera, Technik-Architektur (Godot 4.3+ C#, Steamworks P2P), Produktions-Pipeline, 3-Wochen-Prototyp.

**Regel bei Abweichungen:** Wo die Ausarbeitung eine frühere Idee bewusst ersetzt, gilt die Ausarbeitung. Inhalte, die nur im Konzept stehen, bleiben gültig. Was eine Entscheidung von Sebastian braucht, steht gesammelt in [Kapitel 17 – Offene Punkte](#17-offene-punkte-und-widersprüche). Stellen, an denen dieses Dokument eine Lücke vorläufig füllt, sind mit **(Vorschlag)** markiert.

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
17. [Offene Punkte und Widersprüche](#17-offene-punkte-und-widersprüche)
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

**Folgerung:** Ein gemeinsames Fahrzeug ist nicht neu (RIGMAROLE, Co-Drive Chaos). Neu ist die Kombination aus genau zwei festen Rollen, Rollentausch, Kompromiss-Karten und klassischem Bullet-Heaven-Fortschritt. Vor Produktionsstart sollten RIGMAROLE und Co-Drive Chaos angespielt werden, um den Abstand zu prüfen.

---

## 3. Setting, Story und Ton

Zwei Aushilfen eines Lieferdienstes müssen ihre Ware durch eine Ferienregion bringen, die über Nacht von Kreaturen überrannt wurde. Der Ton ist komisch und leicht absurd, nie düster.

**Die Geschichte in drei Sätzen:** Die Firma *Speedy Späti* liefert alles, überall, immer. Seit ein Meteorit an der Küste eingeschlagen ist, mutieren Möwen, Strandkrabben und Gartenzwerge zu Horden. Die Chefin schickt euch trotzdem los, denn der Kunde ist König.

**Figuren**

- **Die zwei Aushilfen:** die Spielfiguren. Sie springen beim Rollentausch über das Dach und tauschen die Plätze.
- **Die Chefin:** meldet sich per Funkgerät mit absurden Zusatzaufträgen und Kommentaren zu euren Missgeschicken (gespeist vom Blame-Tracker, siehe 15.3). Eingesprochen von Menschen.
- **Der Kunde:** Finalboss, ein riesiger Mutant, der seine Bestellung will.
- **Der Ordnungsamt-Inspektor:** Elite-Gegner, der erscheint, wenn ihr eine Boxenstopp-Zone ignoriert.

**Look:** Low-Poly im Stil der PlayStation 1 mit kräftigen Farben und gut lesbaren Silhouetten: günstig zu produzieren und auf schwacher Hardware lauffähig. Gemeinsame 32-Farben-Master-Palette, Texturen in 64×64 bzw. 128×128 px. Der finale Feinschliff aller Modelle ist Handarbeit, damit der Stil eigen bleibt (zur Rolle von KI im Blockout siehe 15.5).

**Sound:** Surf-Rock und Schlager-Parodien, die mit der Gefahr lauter werden. Hupen, Bimmeln und das Funkgerät der Chefin (Walkie-Talkie-Filter). Retro-SFX werden synthetisch erzeugt.

---

## 4. Rollen: Fahrer und Schütze

Der Fahrer entscheidet, wo das Fahrzeug ist, der Schütze, was es trifft. Beide Rollen haben eigene Werkzeuge, damit keiner nur Beifahrer ist.

| | Fahrer | Schütze |
| :--- | :--- | :--- |
| **Steuert** | Gas, Bremse, Lenkung, Drift, Hupe | Zielen und Feuern mit Hauptwaffe, Sonderwaffe auslösen, Magnet-Greifhaken |
| **Sieht besonders** | Gefahrenpfeile am Bildschirmrand, Straßenzustand | Gegner-Lebensbalken, Schwachstellen von Bossen |
| **Eigene Aktion** | Rammen, Driften (schleudert Gegner weg), Drift-Turbo | Greifhaken (ziehen, werfen, verankern, XP ansaugen), Nachladen, Waffe wechseln |
| **Ressource** | Treibstoff (geteilt mit dem Fahrzeug, siehe 8) | Ladung der Sonderwaffe (siehe offene Punkte) |
| **Gamepad** | linker Stick lenken, Trigger Gas/Bremse | rechter Stick zielen, rechter Trigger feuern, linker Trigger Greifhaken |
| **Maus + Tastatur** | WASD | Maus zielen, linke Taste feuern, rechte Taste Greifhaken |

**Gemeinsame Aktionen:** Rollentausch anfragen/bestätigen, Level-up-Karten wählen, Sonderkarte zünden (beide drücken gleichzeitig Hupe/Ultimate).

**Auto-Feuer:** Wie im Genre üblich schießen die meisten Waffen automatisch. Der Schütze steuert eine zielbare Hauptwaffe, den Greifhaken und die Sonderwaffe. So bleibt er beschäftigt, ohne dass das Spiel zum reinen Twin-Stick-Shooter wird.

**Kommunikation:** Pings per Knopfdruck („Hier lang“, „Achtung hinten“, „Tanken!“) für Spieler ohne Sprachchat. Der eigentliche Spaß entsteht im Sprachchat oder auf der Couch.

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

### 5.3 Boxenstopp-Zonen (alle 4 Minuten)

- Eine blinkende Zone erscheint auf der Karte.
- **Durchfahren:** Rollen werden automatisch getauscht, dazu +25 % Reparatur, +50 % Treibstoff und eine Gratis-Upgrade-Kiste.
- **Ignorieren:** Rollen bleiben, aber ein Elite-Gegner (*Ordnungsamt-Inspektor*) erscheint.

### 5.4 Umgebung und Arenagrenzen

- **3-Stufen-Kollision:**
  1. *Leicht zerstörbar* (Zäune, Schirme, Mülleimer): zersplittern ohne Tempoverlust.
  2. *Mittlere Hindernisse* (Buden, Hecken): werden beim Driften oder im Turbo ohne Widerstand durchbrochen.
  3. *Schwere Ankerpunkte* (Poller, Felsen): sauberes Abgleiten, dienen als Greifhaken-Anker.
- **Arenen:** mittelgroß (350 × 350 m), keine Sackgassen. Außenkanten haben **Katapult-Rampen**, die das Fahrzeug mit Turbo zurück Richtung Zentrum schleudern.

### 5.5 Kamera

- Perspektiv-Kamera, FOV 45°, keine Gierdrehung (Y = 0°), damit die Stick-Achsen auf 16:9 intuitiv bleiben.
- Zwei Neigungen per Umschalter (`F1`): **−52°** (3/4-Ansicht, mehr Plastizität) und **−70°** (steiles Top-Down, weniger Parallaxe beim Greifhaken-Zielen).
- Kamera folgt dem Fahrzeug mit Look-Ahead in Fahrtrichtung (Fahrer) und in Zielrichtung (Schütze) und zoomt bei hohem Tempo heraus.
- Zielen: Maus-Raycasts schneiden eine horizontale Ebene auf Turmhöhe (Y = 1,0 m), sodass Schüsse unabhängig vom Kamerawinkel parallel zum Boden fliegen.
- Referenz-Implementierung: [Anhang B](#anhang-b-kamera-rig-referenz-code).

---

## 6. Magnet-Greifhaken

Aktive Sekundärfunktion des Schützen. Rechte Maustaste bzw. linker Gamepad-Trigger, Reichweite 18 m, großzügiger Soft-Lock auf interagierbare Objekte. XP-Drops sammelt das Fahrzeug selbst ein, der Schütze muss nicht „aufsammeln“.

- **Objekt-Schleuder:** greift explosive Fässer, Treibstoffkanister oder Requisiten. Sofortiges Loslassen schleudert das Objekt wie eine Abrissbirne in Gegnerhorden.
- **Stoßstangen-Bombe:** Gedrückthalten heftet das Objekt vorne an die Stoßstange. Beim nächsten Ramm-Treffer detoniert es mit doppeltem Flächenschaden, ohne Selbstschaden.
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
| Sahne-Mörser | Dach, Sonderwaffe | Große Explosion an der Zielstelle |
| Lautsprecher | Dach, automatisch | Schockwelle im Takt der Musik, betäubt |
| Frontschild | Front, passiv | Mehr Rammschaden, weniger Schaden beim Aufprall |

**Evolutionen (Beispiele)**

| Waffe (Stufe 5) | Passiv-Modul | Evolution |
| :--- | :--- | :--- |
| Waffelrad | Turbo | **Flammenwaffel:** zieht eine Feuerspur |
| Softeis-Werfer | Kühlbox | **Hirnfrost-Kanone:** friert Gegner ein, Zersplittern beim Rammen |

### 7.2 Level-up und Kartenwahl

- Bei jedem gemeinsamen Level-up läuft das Spiel **6 s lang mit 90 % Zeitlupe** (Bullet-Time mit Countdown), drei Karten erscheinen.
- **Einigkeit:** Wählen beide dieselbe Karte, rastet sie sofort ein und gibt +10 % Bonus-XP („Teamgeist!“).
- **Uneinigkeit:** Nach 6 s entscheidet das **Kapitäns-Token**. Dessen Besitzer bekommt seinen Wunsch, danach wechselt das Token sofort zum Partner.
- **Veto:** Jeder Spieler kann einmal pro Run eine unpassende Karte aus der Auswahl streichen.

### 7.3 Kartentypen

**Design-Regel:** Kompromiss-Karten erzeugen Machtspitzen gegen **taktische Risiken** (Treibstoffverbrauch, erlittener Schaden, Ölspuren usw.). Nachteile, die aktiv die Steuerung verschlechtern (wackelndes Zielen, träge Lenkung, blockierte Sicht), sind gestrichen.

| Typ (Farbe) | Mechanik | Beispiele |
| :--- | :--- | :--- |
| **Standard-Module** (Weiß/Blau) | Klassischer Ausbau: neue Waffen, Waffenstufen, Passiv-Module. Kein Nachteil, dafür schwächer. | Waffen und Stufen aus 7.1, Passiv-Module wie Turbo oder Kühlbox |
| **Kompromiss-Karten** (Gelb/Schwarz) | Hohe Machtspitze mit taktischem Risiko. Beide Spieler müssen per Tastendruck zustimmen. | siehe Tabelle unten |
| **Duo-Synergie-Karten** (Grün) | Belohnen direktes Zusammenspiel von Fahrer und Schütze. | **Drift-Scharfschütze:** +100 % Krit-Schaden für den Schützen, solange der Fahrer driftet.<br>**Rammbock-Nachlader:** Alle 12 überfahrenen Gegner setzen die Sonderwaffe zurück.<br>**Greifhaken-Katapult:** Herangezogene Objekte explodieren mit doppeltem Radius. |
| **Chaotische Sonderkarten** (Gold/Lila, ca. 10 % Chance) | Einmalige Notfall-Trumpfkarte im Spezial-Slot. Zündet, wenn **beide gleichzeitig** Hupe/Ultimate drücken. | **Die Heilige Handgranate von Speedy Späti:** 3 s Engelschor, Unverwundbarkeit, alle sichtbaren Gegner werden zu XP-Eis am Stiel.<br>**Finanzamt-Luftschlag:** Riesiger Kassenbon-Stempel trifft den stärksten Boss und lässt Trinkgeld regnen.<br>**Zuckerschock-Overdrive:** 10 s unendlich Treibstoff, +80 % Feuerrate, doppeltes Tempo, danach 3 s „Fresskoma“ (langsames Rollen, heilende Donuts).<br>**Geister-Abschleppwagen:** verhindert einmalig 0 HP, zieht das Wrack 5 s mit Mach 2 durch die Horde und repariert 40 % HP. |

**Kompromiss-Karten (aktueller Pool)**

| Karte | Vorteil | Risiko |
| :--- | :--- | :--- |
| Frittenfett-Einspritzung | Fahrer: +35 % Tempo und Drift-Boost; Schütze: +50 % Feuerschaden | zieht eine brennbare Ölspur, längerer Bremsweg |
| Offenes Verdeck | Schütze: +50 % Krit-Chance und 360°-Sicht | Fahrzeug nimmt +25 % Kollisionsschaden |
| Überladener Kondensator | Sonderwaffe lädt doppelt so schnell | 4 % Treibstoff pro Schuss |
| Zweiter Tank (aus dem Konzept, bleibt) | doppelte Reichweite (Tankgröße) | eine Waffen-Halterung weniger |
| Schwerer Unterboden (aus dem Konzept, neuer Nachteil) | Rammen schadet doppelt | **(Vorschlag)** +30 % Treibstoffverbrauch statt „Sicht nach hinten blockiert“ |

Für den Prototyp werden 6 Kompromiss-Karten gebraucht; Frittenfett-Einspritzung, Offenes Verdeck und Überladener Kondensator ersetzen die alten Karten Turbo-Einspritzung, Glasdach und Großes Magazin.

### 7.4 Builds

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

Ein Fahrzeug zum Start, weitere werden mit Trinkgeld freigeschaltet. Für Version 1.0 sind **vier** Fahrzeuge geplant, „radikal unterschiedlich“; welche vier, ist offen (siehe 17). Die übrigen folgen nach dem Start.

| Fahrzeug | Fahrgefühl | Sonderfähigkeit |
| :--- | :--- | :--- |
| Eiswagen (Start) | ausgewogen, etwas träge | Bimmel-Melodie lockt Gegner an und bündelt sie |
| Rasenmäher-Traktor | langsam, sehr wendig | Mäht Kleingegner beim Überfahren |
| Pizza-Roller mit Beiwagen | schnell, kippt leicht | Schütze sitzt seitlich, Schussfeld nur zur Seite |
| Hochzeitslimousine | lang, schwer zu lenken | Dosenkette am Heck schadet allem, was folgt |
| Müllwagen | panzerhaft, sehr langsam | Sammelt Gegnerreste als Munition |
| Feuerwehr-Oldtimer | mittel, starke Bremse | Wasserkanone schiebt Gegner weg statt sie zu treffen |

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
| Ordnungsamt-Inspektor (Elite) | erscheint, wenn eine Boxenstopp-Zone ignoriert wird | beide |

### 10.2 Biome

Je eine Arena (350 × 350 m), über Lieferungen freischaltbar. Für 1.0 sind **drei** Biome geplant; welche, ist offen (siehe 17).

| Biom | Physik und Besonderheit | Interaktive Gegenstände |
| :--- | :--- | :--- |
| **1. Strandpromenade** (Einstieg) | Weite Sandflächen (leichtes Driften), flaches Wasser bremst leicht | **Sonnenschirme:** fliegen beim Rammen als Speere durch Gegnerreihen.<br>**Sonnencreme-Fässer:** rutschige Spur, Auto schneller, Gegner rutschen.<br>**Riesen-Sandburgen:** zerstörbare Trinkgeld-Truhen. |
| **2. Campingplatz** | Enge Gassen zwischen Parzellen, viel Rammgelegenheit | **Propangas-Flaschen:** Kettenreaktions-Bomben für Greifhaken-Würfe.<br>**Dixi-Klos:** Umfahren erzeugt eine Stinkwolke, die Gegner betäubt.<br>**Ausgebrannte Wohnwagen:** Anker für 180°-Drifts. |
| **3. Kleingartenkolonie** | Zerstörbare Hecken-Labyrinthe, eigene Abkürzungen, Gartenzwerg-Massen | **Gartenzwerg-Statuen:** explodieren beim Überfahren in Splitter.<br>**Düngemittel-Säcke:** ätzende Wolke schmilzt Panzerung.<br>**Rasensprenger und Hydranten:** holen Möwen vom Himmel. |
| **4. Seebrücke und Hafen** | Schmale Holzstege; Sturz ins Wasser kostet 15 % HP (Rettungsring-Reset) | **Hafenpoller:** Anker zum Herumreißen.<br>**Fischfässer:** locken Möwen auf den Boden zum Überfahren.<br>**Ladekran-Haken:** Schütze zieht Container auf Bosse. |
| **5. Vulkan-Freizeitpark** (Finale) | Lava-Bäche (HP-Verlust, entzünden die Stoßstange), Achterbahn-Abkürzungen | **Magma-Fässer:** machen die Stoßstange 8 s zum Feuer-Rammbock.<br>**Achterbahn-Booster-Pads:** katapultieren auf erhöhte Schienen.<br>**Riesen-Maskottchen-Piñatas:** droppen garantiert eine Chaotische Sonderkarte. |

### 10.3 Bosse

Bosse erscheinen in Minute 7 und 14 jeder Runde.

- **Riesen-Strandkorb-Krabbe:** schiebt das Fahrzeug, nur am Rücken verwundbar. Der Fahrer muss sie umrunden, der Schütze die Schwachstelle treffen (oder sie per Greifhaken umdrehen).
- **König der Möwen:** stiehlt Eis von der Ladefläche. Wer zu viel verliert, verliert Erfahrung.
- **Der Kunde:** Finalboss im Vulkan-Freizeitpark, ein riesiger Mutant, der seine Bestellung will. Phasen wechseln zwischen Verfolgungsjagd und Abwehr.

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

Dazu in jeder Runde: Boxenstopp-Zonen und Lieferungen alle 4 Minuten, Bosse in Minute 7 und 14, Zusatzaufträge der Chefin.

### 11.2 Ablauf einer Runde

Ein Run hat ein klares Ziel statt ziellosem Überleben: **drei Lieferetappen à 4 Minuten**, danach der **Final-Sprint** zum Kunden. Er endet mit der Auslieferung oder dem Wrack.

Jede Etappe endet an einer **Drive-Thru-Zone** beim Kunden: 20 s darin halten bringt Trinkgeld, Reparatur und vollen Tank.

| Zeit | Phase | Was passiert |
| :--- | :--- | :--- |
| 0:00–0:30 | Onboarding im Hof | Diegetisches Tutorial (siehe 11.3) |
| bis 4:00 | Etappe 1: Losfahren | Wenige Gegner, erste Waffen, Arena erkunden. Lieferung 1 und 1. Boxenstopp |
| 4–8 min | Etappe 2: Verdichtung | Mehr Gegner, erste Kompromiss-Karten zahlen sich aus. **Min. 7: 1. Boss.** Lieferung 2 und 2. Boxenstopp |
| 8–12 min | Etappe 3: Eskalation | Gegner füllen den Bildschirm. Lieferung 3 und 3. Boxenstopp |
| 12–15 min | Final-Sprint | **Min. 14: 2. Boss**, danach Sprint zum Kunden und Wertung |

**(Vorschlag)** Die Zeitangaben der Etappen sind aus „3 × 4 Minuten + Final-Sprint“ und den Boss-Minuten des Konzepts abgeleitet. Ob Boxenstopp-Zone und Drive-Thru-Zone dieselbe Zone sind, ist offen (siehe 17).

**Zusatzaufträge der Chefin:** Zweimal pro Runde meldet sich das Funkgerät, z. B. „Fahrt über 20 Gartenzwerge“ oder „Keine Bremse für 30 Sekunden“. Erfüllt gibt es Trinkgeld und seltene Karten. (Den früheren Auftrag „Tauscht jetzt die Plätze“ gibt es weiter, er bezieht sich jetzt auf den Dachsprung.)

### 11.3 Diegetisches Onboarding

Jeder Run startet im Innenhof von Speedy Späti. Um das Ausfahrtstor zu öffnen, driftet der Fahrer durch eine Pappkarton-Barriere, der Schütze schleudert per Greifhaken ein Fass auf den Tor-Schalter, und beide drücken gemeinsam die Hupe. Kein Text-Tutorial.

### 11.4 Meta-Fortschritt (Firmenzentrale)

- **Fahrzeuge** mit Trinkgeld freischalten.
- **Werkstatt:** kleine dauerhafte Boni, z. B. mehr Treibstoff oder ein Neuwürfeln pro Level-up.
- **Kartenpool:** neue Karten und Waffen in den Pool aufnehmen.
- **Biome** durch erfüllte Lieferungen freischalten.
- **Schwierigkeitsstufen („Schichten“):** wie die Hitze-Stufen in Hades, jede mit einer neuen Regel, z. B. „Nachtschicht: halbe Sicht“.
- **Duo-Statistik:** wie oft ihr gemeinsam geliefert habt, wer wie oft gefahren ist, wer wie oft gecrasht hat. Teilbar als Bild.

---

## 12. Spielmodi

Das Spiel ist für zwei Menschen gebaut. Auf der Store-Seite steht ehrlich „für zwei gemacht“.

| Modus | Wie | Wichtig |
| :--- | :--- | :--- |
| **Online-Koop** | Steam-Freunde und Einladungscode, Host-Prinzip über Steam-Relay | keine Serverkosten |
| **Couch-Koop** | zwei Gamepads oder Gamepad + Maus/Tastatur an einem PC | Steam Remote Play Together von Anfang an: ein Kauf reicht für zwei |
| **Friend's Pass** | kostenloser Demo-Client mit Lobby-Join-Funktion | zweiter Spieler spielt nativ mit, ohne Video-Stream-Lag |
| **Solo-Doppelsteuerung** | ein Spieler steuert beides (linker Stick fahren, rechter Stick zielen) | für erfahrene Spieler, eigene Bestenliste |

Der Solo-Modus mit programmiertem Begleiter ist **gestrichen** (zu aufwendig für den Nutzen).

Remote Play Together und Friend's Pass sind Hebel für Viralität: Ein Streamer kann einen Zuschauer ohne eigenen Kauf mitspielen lassen.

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

- **Replay-Taste:** speichert die letzten 15 Sekunden als Hochformat-Clip (1080 × 1920) für TikTok und Shorts.
- **Streamer-Modus:** urheberrechtsfreie Musik, größere Schrift, optional Zuschauer-Voting über den nächsten Zusatzauftrag (Twitch-Chat-Anbindung, keine KI).
- **Duo-Karte am Rundenende:** wer gefahren ist, Kills, Crashs und eine lustige Bilanz („3-mal die Chefin ignoriert“), teilbar als Bild.

---

## 14. Preis, Geschäftsmodell, Post-Launch

Einmalkauf, keine Mikrotransaktionen, keine laufenden Kosten (weder Server noch KI).

- **Preis:** 7,99 $, Start mit 20 % Rabatt. Im Bereich von Megabonk und CloverPit, ein Impulskauf für zwei.
- **Duo-Paket:** zwei Kopien als Steam-Bundle mit Rabatt.
- **Friend's Pass:** kostenloser Client, damit der Partner auch ohne Kauf mitspielen kann (Verhältnis zum Duo-Paket siehe 17).
- **Kostenlose Demo** mit einem Biom und einem Fahrzeug, rechtzeitig zum Steam Next Fest.
- **Version 1.0:** drei stark unterschiedliche Biome und vier Fahrzeuge.
- **Nach dem Start:** weitere Biome und Fahrzeuge, danach Ports für Switch und PlayStation (CloverPit ging diesen Weg ein Jahr nach Start). Ob die Erweiterungen kostenlos oder kostenpflichtig sind und ob es einen Early Access gibt, ist offen (siehe 17).
- **Sprachen zum Start:** Deutsch, Englisch, vereinfachtes Chinesisch, Japanisch, Spanisch, Portugiesisch (Brasilien), Russisch.

---

## 15. Technik und Produktions-Pipeline

Im fertigen Spiel läuft keine KI. KI beschleunigt nur die Entwicklung.

### 15.1 Engine, Rendering, Performance

- **Engine:** Godot 4.3+ mit C# (.NET 8). (Die Frage „Godot oder Unity“ aus dem Konzept ist damit entschieden.)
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
- **Reconnect:** Der komplette Run-State passt in unter 15 KB.
- **Unterstützt:** Couch-Koop, Online-Koop, Remote Play Together, Friend's Pass.

### 15.3 System-Architektur und Telemetrie

- **Unified Stat System:** `ModifiableStat` mit `BaseValue`, `FlatBonus`, `PercentAdditive`, `PercentMultiplicative`.
- **Gameplay Event Bus:** zentrale C#-Events, z. B. `OnDriftStarted`, `OnEnemyRammed`, `OnPropHooked`, `OnRoleSwapped`, `OnDeliveryCompleted`.
- **Daten:** Waffen, Evolutionen, Karten, Gegner-Archetypen und Biom-Tabellen als Godot-`Resource` (`.tres`).
- **Blame-Tracker:** zählt Missgeschicke im Hintergrund, speist Chefin-Funksprüche und Duo-Statistik.
- **Replay-Puffer:** Ringpuffer der letzten 900 Frames (ca. 120 MB RAM), Export als 1080 × 1920 MP4.

### 15.4 Balancing und QA

- Start per `--headless --simulate=5000`: zwei deterministische Testbots (*Ramm-Fahrer* und *Artillerie-Fahrer*) spielen 5.000 Runs in wenigen Minuten und schreiben eine Telemetrie-CSV (Winrate, Treibstoff-Notstände, DPS pro Waffe/Karte).
- Der Mensch entscheidet, welche Builds stark sein sollen.

### 15.5 Produktions-Pipeline (solo, KI-gestützt)

| Bereich | Werkzeug und KI-Einsatz | Mensch entscheidet / macht |
| :--- | :--- | :--- |
| Code | Claude Code schreibt C#-Systeme, `.tscn`-Szenen, `.tres`-Daten, `.gdshader`, Bot-Simulationen und Netcode-Stresstests direkt im Repo | Architektur, Spielgefühl, Code-Review |
| 3D-Modelle | Blockbench mit MCP-Brücke: Claude baut Blockout, gruppiert Teile (`chassis`, `wheel_fl`, `turret_mount`), prüft per Screenshot, exportiert `.glb` nach Godot. Dazu eigene Blockbench-Export-Plugins und Skripte auf `.bbmodel`-JSON | finaler Feinschliff jedes Fahrzeugs und Gegners von Hand in Blockbench |
| Texturen, Billboards, UI | Aseprite CLI, Batch-Export (`aseprite -b … --sheet atlas.png --data atlas.json`); Effekte als 4–6-Frame-Loops über `AnimatedSprite3D` (Y-Billboard) | Palette und Pixel-Art |
| Animation | keine Keyframes; prozedural per C#-Federphysik und Vertex-Shader | Gefühl und Timing |
| Audio | Retro-SFX per Python-Skript; Chefin-Sprachaufnahmen per FFmpeg-Batch durch Walkie-Talkie-Filter | Musik, Sprecher (Menschen) |
| Texte und Lokalisierung | KI-Entwürfe für Karten, Funksprüche und Übersetzungen; Godot-`.csv` mit automatischem UI-Überlauf-Check | finale Texte selbst, Prüfung durch Muttersprachler |
| Prototyp-Grafik | Platzhalter in frühen Tests | werden vor jeder veröffentlichten Version entfernt |

**Steam-KI-Offenlegung:** Code-Werkzeuge und Aseprite gelten als reine Entwicklungswerkzeuge. Modelle, die vollständig per KI erzeugt und unverändert übernommen werden, wären kennzeichnungspflichtig. Deshalb wird jedes Modell nach dem KI-Blockout von Hand fertiggestellt, und finale Texte stammen von Menschen. Ziel ist eine Steam-Seite ohne KI-Hinweis (Prüfung siehe 17).

---

## 16. Produktionsplan, Kennzahlen, Risiken

### 16.1 3-Wochen-Prototyp

| Woche | Fokus (Produktions-Code) | Bewusste Platzhalter |
| :--- | :--- | :--- |
| 1 | Fahrzeug-Controller, Kamera, 3-Stufen-Physik: Arcade-Drift, Boost, Dachsprung-Dodge, `KoopCameraRig` (−52°/−70°), zerstörbare Hindernisse, Anker-Poller | kein Multiplayer, keine Waffen, keine Menüs, Greybox |
| 2 | Spatial Hash Grid, Waffen, Greifhaken: Gegner-Array (300 Kapseln), Softeis-Werfer, Waffelrad, Magnet-Greifhaken, XP- und Treibstoff-Drops | ein Biom (Strand-Arena), ein Fahrzeug (Eiswagen), keine Bosse |
| 3 | Steamworks-P2P und Kartensystem: Peer-zu-Rolle-Zuordnung, Client-Side Prediction, 6-s-Kartenwahl mit Veto und Kapitäns-Token, 6 Kompromiss- und 2 Sonderkarten, 15-Minuten-Timer | kein Meta-Fortschritt, Platzhalter-SFX, nur DE/EN |

**Abnahme nach Tag 21:** Playtest mit 5 externen Duos über Steam. Weiter zum Vertical Slice, wenn Fahren und Zielen für den Gast ohne spürbaren Lag funktionieren und mindestens 4 von 5 Duos sofort eine zweite Runde spielen wollen.

### 16.2 Phasen bis zum Start

Nach jeder Phase entscheidet ein Go/No-Go, ob es weitergeht.

1. **Prototyp (3 Wochen):** siehe 16.1. Frage: Ist Fahren plus Schießen zu zweit lustig?
2. **Clip-Test (1 Woche):** fünf kurze Clips auf TikTok, X und YouTube Shorts. Frage: Reagieren Menschen auf den Hook?
3. **Vertical Slice (6 Wochen):** ein Biom fertig, zwei Fahrzeuge, alle Kartentypen, ein Boss, finaler Look. Steam-Seite geht online.
4. **Demo (4 Wochen):** Demo und Friend's Pass für das nächste passende Steam Next Fest, Kontakt zu Streamern, Discord aufbauen.
5. **Inhalt für den Start (6 Wochen):** drei Biome, vier Fahrzeuge, Meta-Fortschritt, Solo-Doppelsteuerung, Übersetzungen.
6. **Start:** danach wöchentliche Fehlerbehebungen und alle zwei bis drei Wochen ein Inhalts-Update.
7. **Ausbau nach dem Start (4–6 Monate):** weitere Biome und Fahrzeuge bis zum vollen Umfang (fünf Biome, sechs Fahrzeuge), Schwierigkeitsstufen, Finalboss.

Bis zum Start sind es rund fünf Monate. Phase 5 und 7 hängen von der offenen Frage „Early Access oder 1.0“ ab (siehe 17).

### 16.3 Kennzahlen und Go/No-Go

Die Schwellen sind eigene Zielwerte, keine Branchenstandards.

| Phase | Messen | Weiter, wenn |
| :--- | :--- | :--- |
| Prototyp | Testrunden mit 5 fremden Duos | mind. 4 von 5 wollen sofort noch eine Runde, Gast-Steuerung lagfrei |
| Clip-Test | Aufrufe, Teilen, Kommentare wie „wo kann ich das spielen?“ | mind. ein Clip läuft deutlich besser als der Kanal-Durchschnitt |
| Steam-Seite | Wunschlisten pro Woche | stetiges Wachstum ohne bezahlte Werbung |
| Demo | mittlere Spielzeit, Anteil Koop-Runden, Wunschlisten-Sprung zum Next Fest | mittlere Spielzeit über 30 Minuten |
| Start | Reviews und Verkäufe der ersten Woche | über 85 % positive Reviews |

### 16.4 Risiken und Gegenmaßnahmen

| Risiko | Gegenmaßnahme |
| :--- | :--- |
| Genre ist überfüllt, Spieler erkennen Klone | Rollen-Split, Dachsprung und Kompromiss-Karten in jedem Clip und auf der ersten Store-Seite zeigen |
| Nähe zu RIGMAROLE und Co-Drive Chaos | beide vorab anspielen. Abgrenzung: genau zwei Rollen, kurze Bullet-Heaven-Runden, Humor-Setting |
| Solo macht keinen Spaß, schlechte Reviews | Solo-Doppelsteuerung früh testen; Friend's Pass senkt die Hürde, einen Partner zu finden; ehrlich „für zwei gemacht“ sagen |
| Koop-Chaos kippt in Frust oder Motion Sickness | keine Steuerungs-Sabotage, aktiver Dachsprung, zerstörbare Umgebung, Katapult-Rampen statt Sackgassen |
| Netzwerk-Latenz macht Steuern als Gast schwammig | Bewegungsvorhersage, Rewind-Toleranz, frühe Online-Tests über große Entfernungen |
| KI-Label auf Steam | KI nur für Blockout, Code und Entwürfe; jedes finale Asset von Hand fertig |
| Schnelle KI-Klone nach einem Erfolg | Tempo bei Updates, Community auf Discord, handgemachter Stil |
| Friendslop-Müdigkeit | echte Tiefe durch Builds, Evolutionen und Status-Kombos |

---

## 17. Offene Punkte und Widersprüche

Diese Punkte lassen sich aus den beiden Quellen nicht eindeutig klären und brauchen eine Entscheidung von Sebastian.

### Umfang und Geschäftsmodell

1. **Early Access oder direkt 1.0?** Das Konzept plant Early Access (3 Biome, 4 Fahrzeuge) und eine Vollversion mit 5 Biomen und 6 Fahrzeugen. Die Ausarbeitung nennt 3 Biome und 4 Fahrzeuge als „Version 1.0“. Gibt es noch einen Early Access?
2. **Erweiterungen kostenlos oder kostenpflichtig?** Konzept: kleine Erweiterungen für je 2,99 $ (ein Biom, zwei Fahrzeuge). Ausarbeitung: weitere Inhalte als kostenlose Post-Launch-Updates.
3. **Welche 3 Biome und welche 4 Fahrzeuge kommen in 1.0?** Der Finalboss „Der Kunde“ sitzt im Vulkan-Freizeitpark (Biom 5). Wenn der nicht in 1.0 ist: Gibt es in 1.0 einen anderen Finalboss, oder kommt der Freizeitpark in die Auswahl?
4. **Friend's Pass und Duo-Paket:** Wenn der Partner kostenlos mitspielen kann, verliert das Duo-Paket an Reiz. Beides behalten? Darf der Friend's Pass alle Inhalte des Hosts nutzen oder nur Demo-Inhalte?

### Mechanik

5. **Boxenstopp-Zone und Drive-Thru-Zone:** Beide kommen alle 4 Minuten. Sind sie dieselbe Zone (Lieferung + Rollentausch + Boni) oder zwei getrennte Ziele pro Etappe?
6. **Kapitäns-Token und Kompromiss-Karten:** Kompromiss-Karten brauchen laut Ausarbeitung die Zustimmung beider. Darf das Kapitäns-Token bei Uneinigkeit trotzdem eine Kompromiss-Karte erzwingen, oder fällt die Wahl dann auf eine andere Karte?
7. **Sonderwaffe: Munition oder Abklingzeit?** Das Konzept nennt „Munition der Sonderwaffe“ als Ressource des Schützen. Die neuen Karten (Überladener Kondensator, Rammbock-Nachlader) gehen von Laden/Cooldown aus. Dieses Dokument nimmt eine Ladung (Cooldown) an.
8. **Belohnung des 1. Bosses:** Das Konzept gibt „Waffen-Entwicklung“ als Boss-Belohnung. Evolutionen brauchen jetzt Stufe 5 + Passiv-Modul. Ist die Boss-Belohnung eine Evolutions-Kiste (ersetzt die Bedingung) oder etwas anderes?
9. **Schwerer Unterboden:** Der alte Nachteil (Sicht nach hinten blockiert) verstößt gegen die neue Regel. Vorschlag: +30 % Treibstoffverbrauch. Passt das?
10. **Dritte Prototyp-Waffe:** Woche 2 nennt „3 Waffen“, listet aber nur Softeis-Werfer und Waffelrad (plus Greifhaken). Zählt der Greifhaken als dritte, oder kommt z. B. die Streuselkanone dazu?
11. **Steuerung bei Solo-Doppelsteuerung:** Gas/Bremse, Feuern und Greifhaken liegen alle auf Triggern. Wie wird das für einen Spieler belegt (Auto-Gas, Schultertasten)?
12. **Kamera-Umschalter `F1`:** Nur Entwickler-Werkzeug für den Prototyp, oder eine Spieler-Option im fertigen Spiel?

### Produktion und Rahmen

13. **Team:** Die Ausarbeitung geht von einer Solo-Pipeline mit Claude Code aus. Bleibt es dabei, oder arbeitet jemand mit (z. B. für Musik oder Sprecher)?
14. **„Handgemacht“ und Steam-Hinweis:** Das Konzept verspricht, dass alle Modelle von Hand gebaut werden, und hält KI-Werkzeuge für nicht offenlegungspflichtig. Die Ausarbeitung lässt Claude den Blockout bauen und warnt, dass unveränderte KI-Modelle kennzeichnungspflichtig wären. Reicht „KI-Blockout, Feinschliff von Hand“ für das Versprechen und für Steam? Vor der Steam-Seite die aktuellen Regeln prüfen.
15. **Setting:** Das Konzept fragt, ob das Eiswagen-Setting bleibt. Die Ausarbeitung baut voll darauf auf (Speedy Späti, Softeis, Bimmel). Als bestätigt betrachten?
16. **Eigenveröffentlichung oder Publisher?** Weiterhin offen (CloverPit hatte einen).
17. **Konkurrenz anspielen:** RIGMAROLE und Co-Drive Chaos vor Produktionsstart anspielen. Noch offen.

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
| Umfang 1.0 | 5 Biome, 6 Fahrzeuge | 3 Biome, 4 Fahrzeuge (Details offen, siehe 17) |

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
