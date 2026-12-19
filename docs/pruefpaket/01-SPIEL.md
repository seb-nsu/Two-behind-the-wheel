# 01 · Das Spiel

**Titel:** Zwei am Steuer (englisch: Two Behind The Wheel) · **Genre:** Koop-Survivors-like („Bullet Heaven“) in 3D · **Plattform:** PC über Steam, Steam Deck als Ziel · **Spieler:** genau zwei (online, an einem PC, solo mit Doppelsteuerung) · **Preis geplant:** 7,99 $ · **Vertrieb:** Early Access, danach 1.0 · **Entwicklung:** Solo-Entwickler, stark KI-gestützt (Programmierung, Rohmodelle, Musik, Stimme; siehe 02-STAND.md)

## 1. Pitch

Ein Survivors-like für genau zwei Spieler in einem klapprigen Eiswagen: Einer fährt, einer schießt, und beide müssen sich jede Sekunde absprechen. Eine Runde („Schicht“) dauert etwa 15 Minuten.

**Hook:** „Megabonk, aber zu zweit in einem Eiswagen.“ Einer lenkt, der andere ballert, und jedes Kompromiss-Upgrade macht einen stärker und bringt das Duo in ein taktisches Risiko.

**Kernversprechen**

- **Teamarbeit, die man hört:** Der Fahrer sieht die Gefahr, der Schütze die Ziele. Ohne Reden geht nichts; das soll Clips und Streams liefern.
- **Builds wie im Genre:** Waffen stapeln, Synergien finden, Evolutionen, am Ende ein Bildschirm voller Gegner.
- **Rollentausch als Höhepunkt:** Beide springen übers Dach und tauschen die Plätze, mit Unverwundbarkeit und Schockwelle.
- **Lieferdienst mit Ketten:** Die Runde dreht sich um eine Trinkgeld-Kette aus Kunden, Drifts und Würfen, die wie Eis schmilzt.

**Geplante Alleinstellung:** feste, asymmetrische Rollen statt vier gleicher Spieler; Kompromiss- und Duo-Karten, über die beide abstimmen; genau zwei Spieler (Paare, beste Freunde, Couch-Koop) mit Friend's Pass; Humor-Setting statt Endzeit und Panzer.

## 2. Setting und Ton

Die Firma *Speedy Späti* liefert alles, überall, immer. Seit ein Meteorit an der Küste eingeschlagen ist, mutieren Möwen, Strandkrabben und Gartenzwerge zu Horden. Die Chefin schickt ihre zwei Aushilfen trotzdem los, denn der Kunde ist König. Ton: komisch, leicht absurd, nie düster.

- **Die Chefin** meldet sich per Funk mit Tagesaufträgen, Lob, Ärger und Geschichten aus ihrem Leben, wenn es ruhig wird.
- **Der Kunde** ist der Finalboss: ein riesiger Mutant, der seine Bestellung will.
- **Look:** Voxel-Low-Poly aus Blockbench, feste 32-Farben-Palette, optionale PS1-Effekte (Vertex-Wackeln, 15-Bit-Farbe). Kräftige Farben, klare Silhouetten.
- **Musik:** Surf-Rock und Schlager-Parodie, wird mit der Gefahr lauter und wechselt mit Etappe, Lieferzone, Boss und Rundenende.

## 3. Die zwei Rollen

| | Fahrer | Schütze |
| :--- | :--- | :--- |
| Steuert | Gas, Bremse, Lenkung, Drift, Hupe/Bimmel | Hauptwaffe zielen und feuern, Sonderwaffe, Magnet-Greifhaken, Schützen-Aufgabe des Wagens |
| Eigene Aktion | Rammen, Driften (schleudert Gegner weg), Drift-Turbo | Greifhaken: Fässer packen und werfen, Gegner umdrehen, Kraken abreißen, XP ansaugen; Eissorte wechseln, Kunden bedienen |
| Ressource | Treibstoff | Ladung der Sonderwaffe (lädt über Zusammenspiel, nicht über Zeit) |

- Die meisten Waffen feuern automatisch wie im Genre, sind aber an Fahrmanöver gekoppelt: Waffelräder drehen nur in Fahrt, Streusel nur beim Driften, Lautsprecher knallt beim Drift-Turbo. Stehenbleiben ist damit keine Taktik.
- **Schützen-Aufgabe im Eiswagen:** drei Eissorten gegen farbige Zwergenmützen (passend doppelter Schaden), Kunden in der Arena wollen eine bestimmte Sorte durch die Klappe, die Waffe überhitzt und wird im richtigen Moment aktiv nachgeladen.
- **Dachsprung (Rollentausch):** Einer fragt an, der andere bestätigt; beide springen übers Dach. 0,6 s unverwundbar, Druckwelle beim Landen, 12 s Abklingzeit.
- **Gemeinsam:** Level-up-Karten wählen, Sonderkarte zünden (beide drücken gleichzeitig).

## 4. Ablauf einer Schicht

1. **Hof (30 s):** spielerisches Tutorial. Fahrer driftet durch Kartons, Schütze wirft ein Fass auf den Torschalter, beide hupen. Danach erklären einzelne Einsteiger-Tipps jede Mechanik beim ersten Auftauchen.
2. **Drei Etappen à 4 Minuten**, jede endet an einem **Lieferstopp**: einfahren, Rollen tauschen automatisch, 15 s in der Zone halten. Belohnung: Trinkgeld, Reparatur, voller Tank, Upgrade-Kiste. Wer ihn ignoriert, bekommt den Ordnungsamt-Inspektor als Elite-Gegner.
3. **Minute 7:** erster Boss (Riesen-Strandkorb-Krabbe, nur am Rücken verwundbar).
4. **Minute 14:** Abschlussboss des Bioms, gleichzeitig ruft der Schlusskunde 120 bis 180 m entfernt. **Final-Sprint:** Wer ihn mit gehaltener Kette erreicht, bekommt die höchste Wertung. Erst den Boss oder gleich zum Kunden? Die Abwägung ist gewollt.
5. **Ende:** Auslieferung, Wrack oder verpasster Kunde (60 s Nachspielzeit). Rang S bis D, Bestenliste getrennt nach Solo und Duo.

**Laufend:** Trinkgeld-Kette (×1 bis ×5, schmilzt, reißt bei Schaden schneller), drei Tagesaufträge der Chefin pro Schicht, Bimmel (lockt Kunden und Gegner, 20 s Pause), Kartenwahl bei jedem Level-up.

## 5. Karten und Builds

- Bis zu sechs Waffen an Dach, Seiten, Front und Heck, je fünf Stufen; Stufe 5 plus passendes Passiv-Modul ergibt eine **Evolution** (z. B. Waffelrad + Turbo = Flammenwaffel).
- **Kartenwahl:** 6 s Zeitlupe, drei Karten. Wählen beide dieselbe, gibt es Bonus-XP („Teamgeist!“). Sonst entscheidet das **Kapitäns-Token**, das danach zum Partner wechselt. Jeder hat einmal pro Run ein **Veto**.
- **Kartentypen:** Standard-Module (ohne Nachteil); **Kompromiss-Karten** (Machtspitze gegen taktisches Risiko wie mehr Spritverbrauch oder mehr erlittenen Schaden, nie gegen schlechtere Steuerung); **Duo-Karten** (belohnen Zusammenspiel, z. B. +100 % Krit, solange der Fahrer driftet); seltene **Chaos-Sonderkarten**, die beide gleichzeitig zünden (z. B. „Die Heilige Handgranate von Speedy Späti“).

## 6. Wagen

Jeder Wagen hat ein eigenes Schussfeld, eine eigene Aufgabe für den Schützen und eine eigene Sonderwaffe. Freischaltung mit Trinkgeld im Fuhrpark.

| Wagen und Fahrgefühl | Schussfeld | Aufgabe des Schützen | Sonderwaffe |
| :--- | :--- | :--- | :--- |
| Eiswagen (Start), ausgewogen | rundum, Bonus aus der Klappe | Eissorten gegen Mützenfarben, Kunden bedienen | Eiskugel: Flächenschaden, friert ein |
| Müllwagen, panzerhaft und langsam | nur vorn | Müll vom Förderband in die richtige Tonne sortieren | Pressladung: Müllblock rollt durch die Reihe |
| Rasenmäher-Traktor, langsam und wendig, mäht beim Überfahren | rundum, kurze Reichweite | Grasfangkorb: Mulch-Wolke sofort (tippen), Heuballen pressen (halten) oder für eine Lieferung aufheben | Heuballen-Walze |
| Hochzeitslimousine, lang und schwer zu lenken | nur hinten (Schiebedach) | Rosen, Reis, Konfetti an Hochzeitsgäste werfen | Brautstrauß: Gegner balgen sich darum |
| Pizza-Roller mit Beiwagen, schnell und kippelig | nur rechts (Beiwagen) | Pizzen backen und als Frisbee heiß an die Haustür liefern | Familienpizza, die von Gegner zu Gegner prallt |
| Feuerwehr-Oldtimer, starke Bremse, Wasserwerfer schiebt statt zu treffen | ±120° nach vorn | Düse wählen (breit, gebündelt, Druckstoß), brennende Lauben löschen | Löschschaum-Flut |
| Fahrschulwagen, brav und präzise, Doppelpedal für den Schützen | vorn und rechts (±120°) | Fahrlehrer: Schild „Links/Rechts/Stopp“ hochhalten, der Fahrer muss folgen | Pylonen-Parcours als Sperre |

## 7. Biome

Je eine Arena von etwa 350 × 350 m, über Lieferungen freigeschaltet. Jedes Biom soll sich im Fahren unterscheiden, nicht nur in Farbe.

| Biom | Fahrregel und Besonderheit | Interaktive Objekte | Abschlussboss |
| :--- | :--- | :--- | :--- |
| 1. Strandpromenade | Sand driftet leicht, Wasser bremst | Sonnenschirme als Speere, Sonnencreme-Spur, Sandburgen mit Trinkgeld | König der Möwen: stößt herab und klaut Eis, verfehlt er, sitzt er benommen im Sand |
| 2. Campingplatz | Rasen bremst leicht, Stellplätze, Badesee | Propangas-Flaschen, Dixi-Klos (Stinkwolke), Wohnwagen als Anker | Grillkönig: Deckel zu = gepanzert, nach Gasflaschen-Wurf offen |
| 3. Kleingartenkolonie | Hecken-Labyrinth, im Drift durchbrechbar | Zwergenstatuen, Dünger (schmilzt Panzer), Rasensprenger holen Möwen runter | Zwergenkönig mit Garde aus Eimer-Zwergen |
| 4. Seebrücke und Hafen | schmale Stege, Sturz ins Wasser kostet HP | Poller als Anker, Fischfässer locken Möwen, Ladekran-Container werfen | Hafenkrake: taucht unter dem Wagen auf und packt ihn |
| 5. Vulkan-Freizeitpark | Lava-Bäche, Achterbahn-Dämme | Magma-Fässer (Feuer-Rammbock), Booster-Pads, Piñatas | Vulki, das Magma-Maskottchen (muss abgekühlt werden), danach Finalboss „Der Kunde“ |

Abschlussbosse haben je eine Schwäche, die Fahrer und Schütze zusammen ausnutzen, Angriffe mit rotem Zielkreis und eine zweite Phase. **Der Kunde** will eine wechselnde Eissorte, verschränkt in der „Reklamation“ die Arme, bis Bimmel oder Sonderwaffe ihn umstimmen, und wird in Phase 2 zum König mit Papierkrone.

## 8. Gegner

Vorbilder: *Plants vs. Zombies* (jeder Gegner hat eine klare Antwort) und *Serious Sam* (sofort an Form und Ton erkennbar, wenige Spezialisten in großer Masse). Masse sind Gartenzwerge mit farbigen Mützen. Dazu: Eimer-Zwerg (Helm, ein Stoß schlägt ihn ab), Mutanten-Möwe (nicht rammbar), Böller-Zwerg (explodiert), Strandkrabbe (vorn gepanzert), Maulwurf (gräbt sich unter den Wagen), Sonnencreme-Spucker (blendet den Schützen), Rettungsschwimmer (Sprint mit Anlauf), Quallen-Pfütze (macht die Lenkung glitschig), Klammer-Krake (saugt sich fest und bremst), Ordnungsamt-Inspektor (Elite).

## 9. Spielmodi

| Modus | Beschreibung |
| :--- | :--- |
| Koop online | zwei Spieler über Steam oder LAN, Host-Prinzip ohne Server |
| Koop an einem PC | zwei Gamepads oder Gamepad plus Maus/Tastatur; Remote Play Together geplant |
| Solo-Doppelsteuerung | einer steuert beides (Auto-Gas, Twin-Stick-Zielen, Eissorte wechselt automatisch); eigene Bestenliste. Ehrlich als „für zwei gemacht“ beworben |
| Zombiemeister (1 gegen 1) | einer fährt solo, der andere schickt mit wachsendem Budget Gegnertrupps, Fallen und einen Boss; danach Seitentausch |
| Duell 1:1 und 2:2 | eigene kleine Arena, 4 Minuten: gegnerischen Wagen zum Wrack machen oder mehr Punkte; Sabotage wie Kunden wegschnappen, Ölspur, Lockvogel-Bimmel |
| Rennen „Großer Preis“ | Kart-Rennen mit sechs Wagen auf sechs Strecken aus den Biomen (mit Höhen, Brücken, Tunneln), Heimvorteil je Wagen, Sonderkarten aus dem Setting; zu zweit fährt einer, der andere wirft |

## 10. Meta-Fortschritt (Firmenzentrale)

- Trinkgeld aus jeder Schicht landet auf einem Konto, das für alle Wagen gilt.
- **Fuhrpark:** Wagen freischalten (150 bis 350 Trinkgeld; eine gute Duo-Runde bringt etwa 110 bis 190).
- **Werkstatt:** vier spürbare Verbesserungen mit je drei Stufen statt vieler kleiner Prozent-Boni.
- **Kartenpool:** gesperrte Karten freikaufen, bis zu drei Karten auf eine Sperrliste setzen.
- **Schichten (Schwierigkeit):** sechs Stufen wie die Hitze in Hades, jede mit neuer Regel (mehr Gegner, Nachtschicht mit halber Sicht, mehr HP, ungeduldige Kunden, mehr Schaden).
- **Duo-Statistik** (wer wie oft gefahren ist, Wracks je Fahrer) als teilbares Bild; Trophäen, die während der Runde sichtbar am Wagen hängen (Zwerg als Kühlerfigur, Krabbe an der Stoßstange).

## 11. Clip- und Streamer-Funktionen

Replay-Taste speichert die letzten 15 s als Hochformat- und Querformat-Video; Streamer-Modus blendet Namen und Adressen aus und schreibt Werte für OBS; Fotomodus mit Kamerafahrten. Bewusst gebaute Clip-Momente: Dachsprung über die Horde, Streit bei der Kartenwahl, gemeinsame Chaos-Karte, spektakulärer Crash, Anker-Schwung um einen Poller.

## 12. Geschäftsmodell

- Einmalkauf 7,99 $, Start mit Rabatt, keine Mikrotransaktionen, keine laufenden Kosten.
- **Friend's Pass:** kostenloser Client, mit dem ein Freund beim Käufer mitspielt (nur beitreten, kein eigener Fortschritt). Muss noch mit Valve geklärt werden.
- Duo-Paket (zwei Kopien) als Geschenkoption, kostenlose Demo mit einem Biom und einem Wagen.
- Early Access ohne festes Datum, „wenn es fertig, ausgereift und gut ist“; 1.0 etwa vier bis sechs Monate später. Nach 1.0 kleine Erweiterungen (neuer Wagen als günstiges DLC, neues Biom gratis), später Konsolen.

## 13. Bekannte Konkurrenz (Stand der Entwickler-Recherche, Dezember 2026)

| Spiel | Was es ist | Abstand laut Entwickler |
| :--- | :--- | :--- |
| RIGMAROLE | 1–4 Spieler teilen sich einen Kriegswagen, Fantasy-Straßenkampf | am nächsten dran, aber vier Spieler, Aufträge statt kurzer Runden |
| TerraTech Legion | Fahrzeug-Survivors mit Bausystem, seit 04/2026, 9,99 $, ca. 82–86 % positiv | nur Einzelspieler; nächster Verwandter beim Fahrgefühl |
| Driveloop: Survivors | 3D-Survivors mit Kampfauto, solo | kein Rollen-Split |
| Dungeons & Drivers | Fahrzeug-Survivors 1–4 Spieler | jeder fährt sein eigenes Fahrzeug |
| Co-Drive Chaos | mehrere Spieler steuern ein Auto | reines Fahrchaos ohne Builds |
| Can't Drive This | einer fährt, der andere baut die Straße | asymmetrisch, aber Party-Rennspiel |
| Ship of Fools | zwei verteidigen ein Schiff, Roguelite | gemeinsames Gefährt, aber freie Rollen, kein Fahren |
| Vampire Survivors, Brotato, Megabonk | Genre-Größen | gleichartige Spieler, kein Fahrzeug |

Steam hat seit Mai 2026 den offiziellen Tag „Bullet Heaven“.
