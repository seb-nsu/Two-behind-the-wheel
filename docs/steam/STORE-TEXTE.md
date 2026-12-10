# Store-Texte DE/EN (Entwurf)

**Paket:** Plan 3.21 · **Stand:** 10. Dezember 2026 · **Status:** Entwurf von Claude, Endfassung macht Sebastian (**S**).

Alles, was in Steamworks unter „Store-Seite bearbeiten“ als Text eingetragen wird, an einer Stelle. Die englische Fassung ist die Hauptfassung (Standardsprache des Stores), die deutsche wird als Übersetzung hinterlegt. Die KI-Angaben stammen wörtlich aus [KI-OFFENLEGUNG.md](../KI-OFFENLEGUNG.md); dort ändern, hier nachziehen.

Länge prüfen: `python3 tools/steam_bilder.py --texte docs/steam/STORE-TEXTE.md` (Kurzbeschreibung höchstens 300 Zeichen, keine Links).

**Regeln aus der Steamworks-Dokumentation** (Store-Beschreibung, abgerufen 10.12.2026): Kurzbeschreibung nur Klartext, keine Formatierung, keine zeitgebundenen Sätze wie „Jetzt erhältlich“ oder „Erscheint am …“. Lange Beschreibung darf Überschriften, Fettdruck, Screenshots und Schleifen-GIFs enthalten (jedes Bild unter 5 MB, alle zusammen unter 15 MB). Keine Links und keine angedeuteten Web-Adressen, keine nachgebauten Steam-Knöpfe („Wunschliste“-Grafik), keine Werbung für andere Spiele. Text in Bildern muss je Sprache neu hochgeladen werden, also möglichst textlose GIFs.

---

## 1. Name

| Feld | Wert |
| :--- | :--- |
| Name im Store (Englisch, Standard) | Two Behind The Wheel |
| Name auf Deutsch | Zwei am Steuer |
| Entwickler / Publisher | (Sebastian: Name oder Studioname eintragen) |
| Franchise | – |

Offen bei Sebastian: ob der deutsche Store den deutschen Namen zeigen soll. Steam erlaubt einen eigenen Namen je Sprache. Vorschlag: ja, „Zwei am Steuer“ ist im Spiel überall der Titel.

## 2. Kurzbeschreibung

<!-- kurz:en -->
> A co-op bullet heaven for exactly two players in one rickety ice cream truck. One drives, one shoots, and every upgrade is a joint decision. Drift through hordes of mutant seagulls and garden gnomes, swap seats with a roof jump, and deliver the order anyway. The customer is king.
<!-- /kurz -->

<!-- kurz:de -->
> Koop-Bullet-Heaven für genau zwei Spieler in einem klapprigen Eiswagen. Einer fährt, einer schießt, jedes Upgrade entscheidet ihr gemeinsam. Driftet durch Horden mutierter Möwen und Gartenzwerge, tauscht per Dachsprung die Plätze und liefert trotzdem aus. Der Kunde ist König.
<!-- /kurz -->

## 3. Lange Beschreibung („Über dieses Spiel“)

Aufbau nach dem, was auf Store-Seiten am besten wirkt: erst der Hook in zwei Sätzen, dann ein GIF, dann die Merkmale als kurze Absätze mit fetter Überschrift, je ein GIF dazwischen. GIF-Platzhalter stehen als `[GIF: …]`; sie entstehen mit dem Fotomodus (Kamerafahrten) und der Replay-Taste, siehe [TRAILER.md](TRAILER.md).

### Englisch

**One drives. One shoots. Nobody stops.**
Speedy Späti delivers everything, everywhere, always. Since a meteorite hit the coast, seagulls, beach crabs and garden gnomes have mutated into hordes. Your boss sends you out anyway. Two temps, one ice cream truck, fifteen minutes per shift.

[GIF: Kreisfahrt um den Eiswagen mitten in der Horde]

**Two roles, one vehicle**
The driver rams, drifts and charges the turbo. The gunner aims, fires, grabs barrels with the magnet hook and hurls them into the crowd. You can't win without talking to each other, and you will talk a lot.

**Swap seats mid-run**
Press swap together and both of you jump over the roof. You're invulnerable in the air, and the landing knocks back everything around you.

**Builds you pick together**
Stack weapons, find synergies, evolve your gear. Compromise cards make one of you stronger and put the duo at risk. Duo cards reward real teamwork. Every level-up is a short negotiation.

[GIF: Kartenwahl mit beiden Markern, dann Explosion]

**Your boss is on the radio**
She sends absurd side jobs, comments on your mishaps and remembers who crashed the truck. Deliver on time, ring the chime for customers and keep your tip chain alive.

**More than one truck**
Unlock more vehicles with their own job for the gunner, each with a different firing arc. A garbage truck sorts trash on the move, a lawn tractor mows a path through the horde.

**Play how you want**
Online co-op over Steam, couch co-op on one PC, or solo with twin-stick controls when your partner is busy. The Friend's Pass lets a friend join you for free.

**About AI in this game**
Two Behind The Wheel is a solo project. I use AI tools where they save one person time: for coding, for rough 3D shapes and for the music, which a local AI model generates and I select and edit by hand. Game design, art direction, pixel art, the final polish and every decision about what goes into the game are done by hand.

### Deutsch

**Einer fährt. Einer schießt. Keiner hält an.**
Speedy Späti liefert alles, überall, immer. Seit ein Meteorit an der Küste eingeschlagen ist, mutieren Möwen, Strandkrabben und Gartenzwerge zu Horden. Die Chefin schickt euch trotzdem los. Zwei Aushilfen, ein Eiswagen, fünfzehn Minuten pro Schicht.

[GIF: Kreisfahrt um den Eiswagen mitten in der Horde]

**Zwei Rollen, ein Wagen**
Der Fahrer rammt, driftet und lädt den Turbo. Der Schütze zielt, feuert, greift Fässer mit dem Magnethaken und schleudert sie in die Menge. Ohne Absprache gewinnt ihr nicht, und ihr werdet viel reden.

**Plätze tauschen mitten in der Runde**
Drückt beide auf Tauschen, und ihr springt übers Dach. In der Luft seid ihr unverwundbar, die Landung schleudert alles um euch weg.

**Builds, die ihr gemeinsam baut**
Waffen stapeln, Synergien finden, Ausrüstung entwickeln. Kompromiss-Karten machen einen von euch stärker und bringen das Duo in Gefahr. Duo-Karten belohnen echtes Zusammenspiel. Jedes Level-up ist eine kurze Verhandlung.

[GIF: Kartenwahl mit beiden Markern, dann Explosion]

**Die Chefin am Funk**
Sie schickt absurde Zusatzaufträge, kommentiert eure Missgeschicke und merkt sich, wer den Wagen geschrottet hat. Liefert pünktlich, bimmelt die Kunden herbei und haltet die Trinkgeld-Kette am Leben.

**Mehr als ein Wagen**
Schaltet weitere Fahrzeuge frei, jedes mit eigener Aufgabe für den Schützen und eigenem Schussfeld. Der Müllwagen trennt Müll während der Fahrt, der Rasenmäher-Traktor mäht eine Schneise durch die Horde.

**Spielt, wie ihr wollt**
Online-Koop über Steam, Couch-Koop an einem PC oder allein mit Doppelsteuerung, wenn der Partner keine Zeit hat. Mit dem Friend's Pass spielt ein Freund kostenlos mit.

**Zu KI in diesem Spiel**
Zwei am Steuer ist ein Solo-Projekt. Ich nutze KI-Werkzeuge, wo sie mir als Einzelnem Zeit sparen: beim Programmieren, für Rohformen der 3D-Modelle und für die Musik, die ein lokales KI-Modell erzeugt und ich von Hand auswähle und schneide. Spielidee, Gestaltung, Pixel-Art, Feinschliff und die Entscheidung, was ins Spiel kommt, bleiben Handarbeit.

### Vor dem Eintragen prüfen

- **Demo-Regel (GDD 14):** Der Text verspricht nur, was der Early-Access-Start hält. Er nennt deshalb keine Zahlen für Biome und Wagen. Die beiden Wagen-Beispiele (Müllwagen, Traktor) müssen zum EA-Start drin sein, sonst andere nennen.
- **Friend's Pass:** Den Satz erst stehen lassen, wenn Valve den Pass freigegeben hat (S-02, Plan 4.2). Sonst streichen und unter „Spielt, wie ihr wollt“ Remote Play Together nennen, sobald es getestet ist (Plan 4.5).
- **KI-Absatz:** Wortlaut A aus KI-OFFENLEGUNG.md Abschnitt 4, dort ist der Feinschliff noch offen.

## 4. Early-Access-Fragen

Steam verlangt bei Early Access sechs Antworten. Entwurf, Zahlen und Zeitraum setzt Sebastian ein.

| Frage | Englisch (Entwurf) | Deutsch |
| :--- | :--- | :--- |
| Why Early Access? | The core loop is fun and stable. We want players' help with balance, card synergies and new vehicles before 1.0, and co-op lives from feedback by real duos. | Die Grundschleife macht Spaß und läuft stabil. Bei Balance, Karten-Synergien und neuen Wagen wollen wir die Hilfe echter Duos, bevor 1.0 kommt. |
| Approximately how long? | About four to six months. | Etwa vier bis sechs Monate. |
| How is the full version planned to differ? | More biomes, more vehicles with their own gunner jobs, a final boss, difficulty shifts and more cards. | Weitere Biome, weitere Wagen mit eigener Schützen-Aufgabe, ein Finalboss, Schwierigkeitsstufen und mehr Karten. |
| Current state? | (Sebastian: Biome, Wagen, Modi zum EA-Start aufzählen.) | (dito) |
| Price during and after? | The price will rise slightly with 1.0. | Der Preis steigt mit 1.0 leicht. (Offen, siehe GDD 17.2) |
| Community involvement? | Discord and Steam forums, public beta branch for balance patches. | Discord und Steam-Forum, öffentlicher Beta-Zweig für Balance-Patches. |

## 5. Tags

Steam erlaubt bis zu 20 Tags; die ersten fünf wiegen am meisten. „Bullet Heaven“ gibt es seit Mai 2026 als offiziellen Tag.

| Platz | Tag | Warum |
| :--- | :--- | :--- |
| 1 | Bullet Heaven | Genre, so suchen Survivors-Fans |
| 2 | Co-op | Kern des Spiels |
| 3 | Online Co-Op | Hauptweg (Friend's Pass) |
| 4 | Local Co-Op | Couch-Koop |
| 5 | Driving | der Twist |
| 6 | Action Roguelike | Nachbar-Genre mit viel Reichweite |
| 7 | Roguelite | Meta-Fortschritt (Firmenzentrale) |
| 8 | Funny | Ton |
| 9 | Vehicular Combat | Rammen, Wagen als Waffe |
| 10 | Top-Down Shooter | Ansicht und Schütze |
| 11 | Casual | kurze Runden, niedriger Preis |
| 12 | Split Screen | nur eintragen, falls Couch auf einem Bildschirm als Split gilt; sonst „Shared/Split Screen“ |
| 13 | Retro | PS1-Look |
| 14 | Low-poly | Look |
| 15 | Colorful | Look |
| 16 | Early Access | automatisch bei EA |
| 17 | Singleplayer | Solo-Doppelsteuerung |
| 18 | Arcade | Fahrgefühl |
| 19 | Comedy | Chefin, Kunde ist König |
| 20 | Indie | Solo-Projekt |

**Spielerzahl- und Funktionsangaben** (eigene Häkchen in Steamworks, keine Tags): Single-player, Online Co-op, Shared/Split Screen Co-op, Remote Play Together (erst nach Test, Plan 4.5), Steam Achievements (sobald es sie gibt), Full Controller Support, Steam Cloud (erst mit Plan 5.6), Family Sharing.

**Steam Deck:** erst nach Test auf echtem Gerät angeben (Plan 4.7).

## 6. Sprachen

Steam fragt je Sprache Oberfläche, Ton und Untertitel ab.

| Sprache | Oberfläche | Ton (Sprache) | Untertitel | Stand |
| :--- | :--- | :--- | :--- | :--- |
| Deutsch | ja | ja (Chefin, sobald eingesprochen) | ja | fertig |
| Englisch | ja | offen | ja | fertig |
| Spanisch (Spanien), Portugiesisch (Brasilien), Russisch, Japanisch, Chinesisch (vereinfacht) | ja | nein | ja | KI-Entwurf, erst nach Muttersprachler-Prüfung (Plan 5.11) eintragen |

Die Funk-Texte der Chefin stehen immer als Text im Bild; das zählt als Untertitel.

## 7. Systemanforderungen (Vorlage, Plan 3.24)

Werte nach den Messungen im Prototyp (60 FPS bei 300 Gegnern auf Sebastians Rechner) und dem Ziel Steam Deck. Vor dem Eintragen auf einem schwachen Rechner nachmessen.

| | Minimum | Empfohlen |
| :--- | :--- | :--- |
| Betriebssystem | Windows 10 64 Bit | Windows 10/11 64 Bit |
| Prozessor | 4 Kerne, 2,5 GHz (z. B. Intel Core i5-6500) | 6 Kerne, 3 GHz |
| Arbeitsspeicher | 4 GB | 8 GB |
| Grafik | OpenGL 3.3 / Vulkan 1.1 mit 2 GB (z. B. GeForce GTX 750 Ti, Intel UHD 620) | Vulkan, 4 GB (z. B. GTX 1060) |
| Speicher | 1 GB frei | 1 GB frei |
| Netzwerk | Breitband für Online-Koop | Breitband für Online-Koop |
| Linux / SteamOS | Ubuntu 22.04 oder neuer, sonst wie Windows | |

## 8. Inhaltsfragebogen (Altersfreigabe, Vorlage für Plan 3.24)

Steam fragt Inhalte ab; die Angaben bestimmen Hinweise und Länder-Freigaben. Vorschlag:

| Bereich | Angabe | Begründung |
| :--- | :--- | :--- |
| Gewalt | gelegentliche Comic-Gewalt, kein Blut | Gegner zerplatzen zu Eis und Konfetti, fliegen weg |
| Sexuelle Inhalte, Nacktheit | keine | |
| Drogen, Alkohol | keine | vor dem Absenden die Grill- und Camping-Gegner auf Bierdosen o. Ä. durchsehen |
| Glücksspiel | keine | Karten sind keine Lootboxen, nichts kostet echtes Geld |
| Schimpfwörter | keine | Chefin flucht nicht |
| Nutzerinhalte, Chat | nein | kein Text-Chat im Spiel; Sprache über Steam |

Bei „gelegentliche Comic-Gewalt“ dürfen alle Screenshots als „für alle Altersgruppen geeignet“ markiert werden (mindestens vier, siehe [CAPSULES.md](CAPSULES.md)).

## Quellen

- Steamworks, Store-Beschreibung: https://partner.steamgames.com/doc/store/page/description
- Steamworks, Tags: https://partner.steamgames.com/doc/store/tags
- PC Gamer, Mai 2026: Steam führt „Bullet Heaven“ als Tag ein: https://pcgamer.com/gaming-industry/its-official-steam-decrees-bullet-heaven-the-name-of-the-vampire-survivors-genre
