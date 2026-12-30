# Prototyp (Phase 1)

**Stand:** 5. Dezember 2026 (Phase 1 gemergt, Teile aus Phase 3 vorgezogen, Hauptmenü und Eiswagen-Modell neu) · gehört zu [UMSETZUNGSPLAN.md](UMSETZUNGSPLAN.md), Phase 1

## Woche 1: Fahrzeug, Kamera, Physik (Aufgaben 1.1–1.5)

| # | Aufgabe | Stand | Wo im Code |
| :--- | :--- | :--- | :--- |
| 1.1 | Fahrzeug-Controller: Arcade-Drift, Drift-Turbo (1,5 s → 2 s), Bremsen, Rammen | fertig, Werte warten auf 1.6 | `core/Vehicle/ArcadeDriveModel.cs`, `game/src/Vehicle/VehicleController.cs` |
| 1.2 | `KoopCameraRig` nach Anhang B, C −52°/−70° (bis 07.12.2026 F1) | fertig | `game/src/CameraRig/KoopCameraRig.cs` |
| 1.3 | 3-Stufen-Kollision, Anker-Poller, Katapult-Rampen | fertig | `core/World/CollisionTier.cs`, `game/src/World/` |
| 1.4 | Dachsprung-Dodge: Anfrage, Bestätigung, 0,8 s Sprung, Druckwelle, 12 s Abklingzeit | fertig | `core/Vehicle/RoofJumpController.cs` |
| 1.5 | Input-Schicht: zwei Gamepads oder Gamepad + M/T, `PlayerInputPacket` | fertig | `core/Input/`, `game/src/Controls/` |
| 1.6 | Fahrgefühl anspielen und Werte nachjustieren | **Sebastian** | `game/data/vehicles/eiswagen_tuning.tres` |

Bewusste Platzhalter laut GDD 16.1: kein Multiplayer, keine Menüs, Greybox. (Inzwischen überholt: Online-Koop seit Woche 3, Hauptmenü und Eiswagen-Modell seit 05.12.2026.)

## Woche 2: Gegner, Waffen, Greifhaken (Aufgaben 1.7–1.11)

| # | Aufgabe | Stand | Wo im Code |
| :--- | :--- | :--- | :--- |
| 1.7 | Gegner-Array (Structs), Spatial Hash 4 × 4 m, `MultiMeshInstance3D`, 300 Kapseln | fertig | `core/Combat/EnemyField.cs`, `SpatialHashGrid.cs`, `game/src/Combat/CombatRenderer.cs` |
| 1.8 | Softeis-Werfer (zielbar), Waffelrad, Streuselkanone, Projektil-Pool 600 | fertig | `core/Combat/CombatWorld.cs`, `ProjectilePool.cs` |
| 1.8+ | Schussfeld Eiswagen: rundum, Ausgabe-Klappe rechts +30 % (Entscheidung 03.12.) | fertig | `core/Combat/FiringArc.cs` |
| 1.9 | Greifhaken: Ziehen, Schleudern, Stoßstangen-Bombe, Anker-Schwung, XP-Staubsauger, Tank anzapfen | fertig | `core/Combat/HookController.cs`, `game/src/Combat/HookSystem.cs` |
| 1.10 | XP- und Treibstoff-Drops, Reserve-Stottern, Gummiband-Schutz | fertig | `core/Combat/DropField.cs`, `RunResources.cs` |
| 1.11 | Performance-Messung | fertig: 60 FPS bei 300 Gegnern auf Sebastians Rechner | `--benchmark`, siehe unten |
| 1.12 | Kampfgefühl anspielen | **Sebastian** | – |

Die Ramm-Puppen aus Woche 1 sind ersetzt: Blaue Kapseln sind der Gartenzwerg-Mob, lila Kapseln Elite-Gegner (mehr HP, droppen
Gold-XP und einen Kanister). Rote Zylinder sind explosive Fässer. Seit Woche 3 öffnet jedes Level-up die Kartenwahl.

**Greifhaken (Schütze, LT bzw. rechte Maustaste):** Der gelbe Ring zeigt das Ziel, das der Haken gerade erfasst (Soft-Lock 5 m um den Zielpunkt, Reichweite 18 m).
- Fass oder Gegner: drücken = heranziehen, das Stück hängt danach links, rechts oder hinten am Wagen und explodiert, sobald ein Gegner dagegenläuft. Seit 06.12.2026 wirft das Loslassen nicht mehr sofort, man hat beliebig Zeit zum Zielen. Werfen hat Vorrang: Hängt etwas am Wagen, wirft der nächste Druck, auch wenn ein neues Ziel im Visier ist (Sebastian 06.12.2026). Angehängtes wird erst nach 1 s scharf und pulsiert dann. Überfahrene Wurfobjekte (Fässer, Kanister, Kühlboxen, Wasserbälle, Sonnencreme) wandern auf einen freien der drei Plätze; sind alle belegt, zerbrechen sie wie früher.
- Werfen: mit Ladung erneut drücken und loslassen. Das älteste Stück fliegt im Bogen genau auf den Zielpunkt (roter Landering, 4–32 m, 10 m ≈ 0,65 s Flugzeit). Mit dem Gamepad gibt der Stick nur die Richtung vor: Die Zielhilfe sucht in einem 25°-Kegel die dichteste Gegnergruppe, sonst landet der Wurf 18 m weit (im Hof der Schalter).
- Stoßstangen-Bombe: beim Packen durchgehend gedrückt halten (1,5 s) oder mit Ladung lange halten (0,7 s). Das Fass klebt vorne und explodiert beim nächsten Ramm-Treffer.
- Wurfteile am Strand (06.12.2026): rotes Fass (Explosion), Sonnencreme (Rutschspur in Wurfrichtung), blaue Kühlbox (friert 3 s ein, Rammen zersplittert), Wasserball (großer Rückstoß, 1,2 s betäubt). Am Campingplatz zündet eine geworfene Gasflasche die Flaschen in der Nähe.
- Gelber Poller oder grauer Fels: gedrückt halten = Anker-Schwung (bis 1,6 s), dabei lenkt der Fahrer ein.
- Ohne Ziel kurz antippen = XP-Staubsauger im 12-m-Kegel.
- Unter 15 % Tank gibt ein gepackter Elite-Gegner +15 % Treibstoff.

**Neue Taste:** `F6` schaltet den Stresstest an (dauerhaft 300 Gegner).

**Was beim Anspielen (1.12) wichtig ist:** Fühlt sich ein Treffer mit dem Softeis an? Ist der Soft-Lock des Greifhakens zu großzügig oder zu knapp?
Macht das Schleudern von Fässern Spaß? Ist der Anker-Schwung verständlich? Reicht der Tank (ca. 150 s Vollgas), und ist das Reserve-Stottern fair?

### Performance (1.11)

`godot --headless --path game -- --benchmark` hält 300 Gegner, fährt Kreise und schießt 20 s lang.

| Messung (03.12.2026) | Gegner | Kampf-Tick Ø | p99 | max |
| :--- | :--- | :--- | :--- | :--- |
| Cloud-Container, 4 Kerne Xeon 2,3 GHz, headless | 298–300 | 0,39 ms | 0,68 ms | 2,0 ms |
| Sebastians Rechner, mit Grafik | 300 | – | – | – |

Auf Sebastians Rechner (03.12.2026): **60 FPS Ø** bei 300 Gegnern. Ziel erreicht; 60 ist vermutlich durch VSync gedeckelt, also Luft nach oben.
Steam Deck ist noch nicht gemessen.

Ein Tick hat bei 60 Hz ein Budget von 16,7 ms. Die Kampf-Simulation braucht davon also gut 2 %. Die Bildrate lässt sich in der Cloud nicht
messen (nur Software-Rendering). **Bitte einmal auf deinem Rechner messen:** `Godot_v4.7.2-stable_mono_win64_console.exe --path game -- --benchmark`
(mit Grafik, ohne `--headless`). Die letzte Zeile `BENCHMARK: …` zeigt FPS Ø; Ziel sind 60.

## Woche 3: Netzwerk und Karten (Aufgaben 1.13–1.17)

| # | Aufgabe | Stand | Wo im Code |
| :--- | :--- | :--- | :--- |
| 1.13 | Steamworks.NET (NuGet 2024.8.0), Lobby nur für Freunde, Einladung über das Overlay, Networking Sockets über Valves Relay, Test-App-ID 480 | fertig, echter Test offen (1.18) | `game/src/Net/SteamTransport.cs`, `NetSession.cs` |
| 1.13+ | LAN-Verbindung über ENet als zweiter Weg (zum Testen ohne Steam, auch in der CI) | fertig | `game/src/Net/EnetTransport.cs` |
| 1.14 | Host rechnet alles, Gast schickt nur Eingaben. Fahrzeug-Vorhersage für den Gast mit Zurücksetzen und Nachspielen, 150 ms Rewind für Treffer des Gast-Schützen | fertig | `core/Net/`, `game/src/Boot/Main.Net.cs` |
| 1.15 | Latenztest 50/100/200 ms mit Schwankung und 2 % Paketverlust | fertig | `tests/…/NetworkTests.cs`, CI-Schritt „Netz-Smoke-Test“ |
| 1.16 | Kartenwahl: 6 s Bullet-Time (Zeit × 0,1), Teamgeist, Kapitäns-Token, Veto; 15 Karten als `.tres` | fertig | `core/Cards/`, `game/data/cards/`, `game/src/Cards/` |
| 1.17 | 15-Minuten-Lauf in 3 Etappen, Lieferstopp-Zone, Platzhalter-Töne, DE/EN-Texte | fertig | `core/Run/RunDirector.cs`, `game/src/Run/`, `game/locale/texte.csv` |
| 1.18 | Echter Online-Test über zwei Steam-Accounts | **Sebastian** | siehe unten |

**Kartenwahl.** Jedes Level-up (und jeder erledigte Lieferstopp) zeigt drei Karten. Die Zeit läuft 6 s lang zehnmal langsamer. Die erste Wahl einer Runde hat keine Uhr (das Spiel steht, bis beide gewählt haben); danach gilt Einstellungen → „Bedenkzeit“ (6 s, 12 s oder ohne Uhr; online die des Gastgebers). Karten, die zu einer offenen Evolution gehören, nennen sie unten mit Rezept („→ EVOLUTION: Flammenwaffel (Waffelrad + ×4 + Turbo-Modul)“, seit 19.12.2026; der Kartentext selbst nennt die Evolution nicht mehr). Seit 11.12.2026.

**Rollentausch am Lieferstopp (19.12.2026).** Einstellungen → „Rollentausch am Lieferstopp“: automatisch (Standard, Dachsprung beim Einfahren, bei der Durchfahrt erst nach dem dritten Tor) oder frei (nur Tausch-Taste plus Bestätigung). Online gilt die Einstellung des Gastgebers.

**Abschlussboss besiegt (19.12.2026).** Gegner in 40 m sind 3 s betäubt und werden weggestoßen, 8 s lang kommen nur 40 % nach: Der Weg zum Schlusskunden ist frei.
Beide wählen mit Stick links/rechts (A/D) und bestätigen mit A (Leertaste).
- Gleiche Wahl: **Teamgeist**, die Karte und dazu 10 % eines Levels als XP.
- Verschiedene Wahl oder Zeit um: der **Kapitän** entscheidet. Das Token wandert danach zum Partner, aber nur, wenn ihr euch uneinig wart.
- **Veto** mit Y (Q): streicht eine Karte aus dem Angebot, einmal pro Spieler und Lauf. Die letzte Karte kann man nicht streichen.

Die Karten: 6 Standard-Module (Softeis stärker/schneller, Waffelrad, Streusel, Magnet, Panzerung), 1 Duo-Synergie (Drift-Scharfschütze),
6 Kompromiss-Karten (Frittenfett, Offenes Verdeck, Kondensator, Zweiter Tank, Schwerer Unterboden, **Lockvogel-Bimmel**) und 2 Sonderkarten.
Lockvogel-Bimmel ist neu und nur ein Vorschlag (+50 % XP, +30 % Gegner), weil das GDD nur fünf Kompromiss-Karten nennt.
Der Kondensator hängt im Prototyp an der Streuselkanone (1 % Tank pro Salve), weil es noch keine Kühltruhe gibt.

**Sonderkarten** landen im Sonderkarten-Slot (Anzeige im HUD). Beide drücken innerhalb von 0,35 s die Hupe (X bzw. H). Solo reicht ein Druck.
- **Heilige Handgranate:** 3 s unverwundbar, alle Gegner im Umkreis von 32 m werden zu XP.
- **Zuckerschock:** 10 s kein Spritverbrauch, +80 % Feuerrate, doppeltes Tempo. Danach 3 s Fresskoma: langsam, aber man heilt.

**Eiskugel (Sonderwaffe des Eiswagens, 06.12.2026).** Der Balken oben rechts zeigt die Ladung, beide sehen ihn. Sie lädt nur über Zusammenspiel: Lieferstopp +50 %, bedienter Kunde +8 %, Abschuss +0,4 % (Elite +3 %, Boss +25 %); Kills der Eiskugel selbst laden nicht. Voll: Balken pulsiert, Banner „Eiskugel geladen!“. Der Schütze feuert mit Y (Q) auf seine Zielstelle (bis 32 m). Nach 0,6 s Flug: 90 Schaden im Radius 7 m mit Rückstoß, Überlebende frieren 2 s ein und zersplittern beim Rammen. Ist zusätzlich der Sahne-Mörser montiert, schießt ein Druck zuerst die geladene Eiskugel. Solo feuert der eine Spieler mit derselben Taste. Online rechnet der Host, der Gast bekommt Ladung (Snapshot) und Flug (Ereignis).

**Lauf und Lieferstopp.** Der Timer oben zählt 15 Minuten herunter, aufgeteilt in drei Etappen zu 4 Minuten plus Final-Sprint.
75 s vor Etappenende öffnet ein Lieferstopp 60–110 m entfernt; ein Pfeil am Bildrand zeigt hin. Beim Einfahren tauscht ihr sofort
die Rollen mit Dachsprung (ohne Abklingzeit). 15 s in der Zone bleiben (bis 06.12.2026: 20 s) = geliefert: voller Tank, +25 % Reparatur und eine Gratis-Kartenwahl.
Verpasst ihr den Stopp, kommt der Ordnungsamt-Inspektor (große orange Kapsel, 900 HP). `F7` spult eine Minute vor.

**Paket D der Gutachten-Auswertung (11.12.2026).** Was sich an Runde und Koop-Entscheidungen geändert hat:
- **Kunden als Paar:** Kunden kommen links und rechts des Wagens (24–42 m, eher schräg voraus) mit verschiedenen Sorten. Wartet schon einer, kommt der nächste auf die andere Seite. Der Schütze wählt, wen er bedient, und damit, wohin der Fahrer lenkt. Von der Bimmel gerufene Kunden kommen wie bisher einzeln.
- **Lieferstopps variieren:** Stopp 1 bleibt der Boxenstopp. Stopp 2 und 3 sind in zufälliger Reihenfolge eine *Durchfahrt* (drei orange Tore im Slalom, einfach durchfahren) und eine *Wahl* (gelbe Werkstatt: 60 % Reparatur, keine Karte; türkise Großbestellung: zwei Karten, +15 Trinkgeld, keine Reparatur). Minikarte und Pfeil zeigen beide Zonen. Protokoll 30.
- **Boss-Sieg in der Kette:** 5 statt 3 Glieder, Kühlung voll, Multiplikator +0,5. Der zweite Boss lohnt sich so vor der Schlusslieferung.
- **Fahrschulwagen:** Knapp ein Drittel der Ansagen ist eine *Abzweigung* („← ? →“): Der Fahrer wählt links oder rechts, beides besteht.
- **Evolution feiern:** Eigener Jubel-Ton, Standbild-Ruck, Kamera, Rumble und ein Banner mit dem, was die Waffe jetzt kann.
- **Evolutionen und Kartenfamilien (19.12.2026, Gutachten Punkt 16):** Sechs Evolutionen statt zwei: neu Regenbogen-Spur (Streusel Stufe 5 + Driftreifen), Sahne-Streubombe (Mörser Stufe 5 + Knallzucker), Bimmel-Bass (Lautsprecher Stufe 5 + Glockenspiel, nur Eiswagen) und Abrissbirne (Greifhaken-Katapult + Schrottsammler). Karten tragen ihre Familie rechts im Kopfband („Drift 2/5“), schon genommene Familienkarten machen die übrigen wahrscheinlicher. Neue Regelkarten: Eisbrecher (Duo, Gerammte frieren ein), Stammkundschaft (Duo, Bimmel-Kunden laden die Sonderwaffe), Kettenreaktion (Kompromiss, Explosionsopfer explodieren, Wagen wird geschubst); alle drei kosten in der Firmenzentrale Trinkgeld. Der Endbildschirm nennt Build und Evolutionen. Code `core/Combat/CombatWorld.Builds.cs`, Tests `BuildTests`. Bot-Simulation: `--build=drift|frost|haken|bimmel|explosion` lässt die Bots eine Familie bevorzugen, `--ohne-karte=id,id` nimmt Karten heraus.
- **Wrack-Endbildschirm:** „Daran ist es gescheitert“ mit der Hauptursache des Schadens (Gedränge, Rammen ohne Schwung, Spucker, Böller, Quallen/Kraken, Lava, Bosse) und ihrem Anteil, ein Tipp, ein Build-Vorschlag (eine passende Karte, die das Duo noch nicht voll hatte) und die verpassten Lieferstopps. Code `core/Run/WreckAdvice.cs`.
- **Final-Sprint inszeniert:** Fanfare, Kamera-Ruck, Musik 8 % schneller solange der Kunde wartet, großer rosa Pfeil, der im Takt pumpt.
- **Überhitzung geprüft:** `--ohne-hitze` schaltete sie ab (Spiel und Bot-Simulation; seit 19.12.2026 ist sie ohnehin aus, `--mit-hitze` schaltet sie wie früher ein). Bot-Vergleich je 64 Runden, „Beide spielen gut“: mit Überhitzung 8,0 min, 2.780 Kills, 618 Softeis-Kills; ohne 8,2 min, 3.110 Kills, 724 Softeis-Kills. Der Unterschied liegt fast im Rauschen (±0,3 min). Bots laden perfekt nach und spüren die Last nicht, die Gutachter beim Schützen sehen; das klärt nur der Duo-Test.
- Bilder: `--koop-bilder=ORDNER` (braucht ein Fenster). Bot-Vergleich zum alten Stand: `--wie-vorher` (Kunden einzeln, alle Stopps als Boxenstopp).

**Abschlussbosse je Biom (08.12.2026).** In Minute 14 kommt statt der zweiten Krabbe der Boss des Bioms: König der Möwen (Strand), Grillkönig (Camping), Zwergenkönig (Kleingarten), Hafenkrake (Hafen), Vulki (Vulkan). Werte und Schwächen in GDD 10.3, Code `core/Combat/CombatWorld.Bosses.cs`, Darstellung `game/src/Combat/CombatRenderer.Bosses.cs`, Meldungen `game/src/Boot/Main.Bosses.cs`. Angriffe warnen mit rotem Zielkreis vor, ab halben HP Phase 2 („WÜTEND“ in der Leiste). Die Boss-Leiste oben zeigt Name, Phase, eine Anzeige (Hitze, Garde, Deckel) und den Hinweis, was gerade hilft. Online rechnet der Host, der Gast bekommt Ablauf und Anzeige im Snapshot (Protokoll 24). Spieltest `--boss-test` (alle fünf nacheinander, `--capture=ORDNER` speichert Bilder). Bot-Simulation: `--boss-ab=SEKUNDEN` holt den Boss früher, z. B. `--unverwundbar --boss-ab=720` misst die Kampfdauer.

**Zwischenbosse je Biom (19.12.2026).** In Minute 7 kommt nur am Strand die Krabbe; Camping hat Waschbär Langfinger (klaut Sprit, Verfolgung), der Kleingarten Mähroboter Robbi (Ladestation besetzen), der Hafen Hein und Fiete (Netz, beleben sich gegenseitig), der Vulkan Buhuu, das Geisterbahn-Gespenst (nur im Scheinwerfer verwundbar). Werte in GDD 10.3, Code `core/Combat/CombatWorld.MidBosses.cs`, Tests `MidBossTests`, Spieltest `--boss-test` (zeigt sie nach den Abschlussbossen, je einmal mit Haken). Bot-Simulation: `--zwischenboss-ab=SEKUNDEN` holt den Zwischenboss früher und misst die Kampfdauer, z. B. `--unverwundbar --zwischenboss-ab=60 --only=duo`. Online Protokoll 34.

**Final-Sprint und Schlussbestellung (07.12.2026).** In Minute 14 kommt mit dem zweiten Boss der Anruf des Kunden: Ein rosa Ziel mit Riesenwaffel liegt 120–180 m entfernt, rosa Pfeil am Bildrand und rosa Ring auf der Minikarte. 10 s in seinem Ring (12 m) liefern aus, die Runde endet sofort mit „AUSGELIEFERT!“. Bis zum Ende gibt es bis zu 25 % mehr Gegner. Schlusswertung: 1.500 Punkte plus 10 pro Sekunde vor 15:00, mal Ketten-Multiplikator, also lohnt es sich, die Kette bis zum Kunden zu halten. Ab 15:00 läuft 60 s Nachspielzeit (Timer rot, „Nachspielzeit“), in der die Wertung bis auf 40 % schmilzt; danach ist der Kunde weg. Ob ihr erst den Boss erledigt (Kettenglieder, Punkte) oder gleich losfahrt, entscheidet ihr. Der Endbildschirm zeigt die Schlusswertung als eigene Zeile.

**Texte** stehen in `game/locale/texte.csv` (Spalten Schlüssel, Deutsch, Englisch). `F8` schaltet die Sprache um.
Die Töne sind Platzhalter, aus Sinuswellen im Code erzeugt (`game/src/Run/Sfx.cs`).

### Online spielen

| Weg | Host | Gast |
| :--- | :--- | :--- |
| Steam (Relay, App-ID 480) | `F9`, dann im Steam-Overlay (Shift+Tab) oder in der Steam-Freundesliste „Zum Spiel einladen“ | Spiel **vorher** starten, dann die Einladung annehmen |
| LAN / gleicher Rechner | `F10` oder Start mit `--host` | `F11` oder Start mit `--join=<IP>` |
| Trennen | `F12` | `F12` |

Steam muss laufen und eingeloggt sein. Ohne Steam meldet `F9` den Grund. App-ID 480 ist Valves Test-App „Spacewar“,
deshalb zeigt Steam „Spacewar“ als laufendes Spiel. Wer die Einladung annimmt, ohne dass unser Spiel läuft, startet sonst Spacewar. `--net-latency=100` hängt künstlich 100 ms Verzögerung an (für LAN-Tests).
Eigene App-ID: Datei `steam_appid.txt` (nur die Zahl) neben die EXE oder nach `game/` legen, oder `--steam-app-id=…`; ohne Datei gilt 480. Sobald der Partner verbunden ist, schließt der Host die Lobby für Dritte; bei Abbruch öffnet er sie wieder.

**Netz-Messung (für den echten Steam-Test, `docs/playtests/VORLAGE-STEAM-TEST.md`):** Jede Online-Sitzung schreibt pro Sekunde eine Zeile nach `netz-messung-host-….csv` bzw. `netz-messung-gast-….csv` im Benutzerordner (Windows: `%APPDATA%\Godot\app_userdata\Zwei am Steuer\`; der Pfad steht beim Start und Ende in der Konsole): Bytes und Nachrichten je Richtung, Snapshot-Größe (Mittel, Maximum), Anteil über 1.200 Byte (zerlegt), Snapshot-Verlust, Ping, Korrektur, Gegner und Projektile. Taste **N** blendet die Werte unten ein. F6 beim Host schaltet 300 Gegner zum Belastungstest.

Port ist 24680 (`--port=` ändert ihn). Der Host fährt immer zuerst. Der Gast-Bildschirm zeigt unten, wie lange die Bestätigung
seiner Eingaben dauert und wie stark korrigiert wurde.

Wie es technisch läuft: Der Host rechnet das ganze Spiel mit 60 Hz und schickt 30-mal pro Sekunde einen Snapshot (bei 50 Gegnern ca. 530 Byte).
Der Gast schickt jeden Tick seine Eingaben, die letzten vier immer mit (gegen Paketverlust). Fährt der Gast, sagt er sein Fahrzeug selbst
voraus. Kommt ein Snapshot, setzt er auf den Host-Stand zurück und spielt seine noch unbestätigten Eingaben nach. Schießt der Gast, prüft der
Host Treffer gegen die Gegnerpositionen, die der Gast gesehen hat (bis 150 ms zurück).

| Latenztest (Rundlaufzeit, ±15 % Schwankung, 2 % Verlust) | 50 ms | 100 ms | 200 ms |
| :--- | :--- | :--- | :--- |
| Abweichung Gast-Vorhersage zum Host nach dem Nachspielen | ≈ 0 m | ≈ 0 m | ≈ 0 m |
| größte Korrektur direkt nach einem Ramm-Stoß, den nur der Host kennt | 1,8 m | 2,7 m | 3,9 m |
| Netz-Smoke-Test, Ø Korrektur beim Gast (Fahrt, Kartenwahl, Teamgeist) | – | 0,10 m | 0,13 m |

### Jolt Physics

Seit Woche 3 rechnet die 3D-Physik mit **Jolt** statt der Godot-eigenen Physik (`[physics] 3d/physics_engine` in `project.godot`).
Gemessen mit `--benchmark` (300 Gegner, 20 s), je zwei Läufe:

| Cloud-Container, headless | Physik-Frame Ø | Physik-Frame max | Kampf-Tick Ø |
| :--- | :--- | :--- | :--- |
| Godot Physics | 6,8 / 6,5 ms | 35 / 33 ms | 0,40–0,44 ms |
| **Jolt** | **5,2 / 5,5 ms** | **25 / 22 ms** | 0,45 ms |

Jolt ist rund 18 % schneller und hat kleinere Ausreißer. Smoke-Test und Netz-Smoke-Test laufen mit beiden gleich.

### Leistungsrunde (10.12.2026)

`tools/leistung.sh` bzw. `tools\leistung.ps1` misst `--benchmark` (300 Gegner, 20 s) nacheinander in allen fünf Biomen, im Fenster
(unter Windows mit `--disable-vsync`, sonst misst man nur die Bildwiederholrate) und schreibt `leistung-<datum>.csv`. Neu in der
Ausgabe (`LEISTUNG …`): Teilzeiten des Ticks (Gegner zeichnen, HUD und Zustand, Main gesamt), Bildzeit Ø und p99, Zeichenaufrufe,
Objekte und Dreiecke pro Bild sowie die Szene (Nodes, Meshes, davon mit Schatten, Physikkörper). `--ohne-props` und
`--ohne-interpolation` sind Gegenproben, `--knoten` listet Nodes mit eigenem Process.

Befund: Die Sonne warf mit vier Schattenstufen bis 120 m Schatten, und 1.250 bis 2.500 Mesh-Instanzen je Biom warfen welche, auch
Kiesel und Blumen. Jede Stufe zeichnet ihre Werfer neu. Die Kamera sieht nur etwa 60 m weit. Jetzt: zwei Stufen bis 80 m, Teile unter
0,7 m ohne Schatten (`game/src/World/GraphicsSettings.cs`), dazu die Einstellung **Schatten: hoch / niedrig / aus** (niedrig: eine
Stufe bis 50 m, nur Teile ab 2,5 m; für Steam Deck und schwache Grafik).

| Cloud, lavapipe (Software), 300 Gegner | Zeichenaufrufe vorher | nachher | Dreiecke vorher | nachher |
| :--- | ---: | ---: | ---: | ---: |
| Strand | 754 | 375 | 151k | 108k |
| Campingplatz | 664 | 403 | 140k | 106k |
| Kleingarten | 711 | 398 | 628k | 397k |
| Hafen | 777 | 365 | 143k | 107k |
| Vulkan | 859 | 378 | 128k | 97k |

Auf Sebastians Rechner (Radeon RX 7900 XT, Ryzen 7 7700X, 2560×1440, ohne VSync, 10.12.2026), alt (main) → neu (PR-Stand vor dem
Abschalten flacher Bodenschatten):

| Biom | Zeichenaufrufe | FPS Ø | Bildzeit p99 | Physik-Frame Ø |
| :--- | ---: | ---: | ---: | ---: |
| Strand | 754 → 375 | 691 → 732 | 2,0 → 2,3 ms | 3,6 → 3,2 ms |
| Campingplatz | 664 → 402 | 473 → 468 | 3,8 → 3,4 ms | 3,7 → 3,6 ms |
| Kleingarten | 711 → 398 | 846 → 943 | 1,9 → 1,6 ms | 2,9 → 3,0 ms |
| Hafen | 777 → 365 | 781 → 903 | 2,1 → 1,8 ms | 3,8 → 4,1 ms |
| Vulkan | 859 → 377 | 743 → 883 | 2,1 → 1,4 ms | 3,7 → 3,3 ms |

Auf dem PC ist also reichlich Luft (Budget 16,7 ms); die Einsparung zählt vor allem fürs Steam Deck. Camping bleibt mit gut 2 ms
Bildzeit das teuerste Biom. Main gesamt liegt auf dem PC bei 1,2 ms, der Physik-Frame bei 3–4 ms. Seitdem werfen auch flache
Bodenteile (unter 0,2 m, Wege, Beete) keinen Schatten mehr: weniger Schatten-Flimmern auf Wegen, Cloud-Zeichenaufrufe Kleingarten 398 → 308.

Rechenzeit im Tick (Cloud, headless, Kleingarten): Kampf 0,9–1,2 ms, Gegner zeichnen 0,6 ms, HUD 0,3–0,4 ms, Main gesamt 2,5 ms
von 16,7 ms. Der Physik-Frame liegt in der Cloud bei 8–10 ms, auch ohne alle Props und mit nur 55 Körpern; ein leeres Projekt
braucht 0,2 ms. Die Ursache liegt also nicht in den Props, sondern in Engine-Physik oder Wagen und ist nur mit einem Profiler auf
dem PC sauber zu finden. Bildzeiten sind in der Cloud nicht aussagekräftig (Software-Rendering, 7 FPS); die echte Messung ist
`tools\leistung.ps1` auf Sebastians Rechner.

## Bot-Simulation (Aufgabe 3.16, vorgezogen am 03.12.2026)

`tools/Simulation` spielt ganze Runden ohne Godot: gleiche Kampf-, Karten-, Lieferstopp- und Boss-Logik wie im Spiel, mit Bots auf beiden Plätzen. Nicht simuliert sind Greifhaken, Dachsprung und Hindernisse.

```
dotnet run -c Release --project tools/Simulation -- --runs=16
dotnet run -c Release --project tools/Simulation -- --runs=16 --unverwundbar
```

Ergebnisse landen in `tools/Simulation/out/` (Bericht und CSV je Runde). Szenarien: beide gut, Schütze hält nur Dauerfeuer nach vorn, Schütze zielt zufällig, Schütze tut nichts, Fahrer fährt nur Kreise, Fahrer tut nichts.

Erste Messung (16 Runden je Szenario):

- Gutes Zielen zählt: Mit Ziel-Bot 1.561 Kills und Level 15,5. Mit Dauerfeuer nach vorn nur 478 Kills und Level 9,3, kaum mehr als ganz ohne Schützen (400, Level 8,7).
- Die Aufgabe des Schützen ist aber eindimensional: nächsten Zwerg anvisieren, Taste halten. Schießen kostet nichts, darum gibt es keinen Grund, je loszulassen. Die einzige echte Entscheidung ist der Mörser alle 8 s.
- Stehen bleiben ist die stärkste Taktik: Ein Fahrer, der nichts tut, überlebt am längsten (6 von 16 Runden bis zum Ende, 16.037 Kills, Level 27,7), weil Waffelräder, Feuer und Lautsprecher den anrückenden Mob am Stand zerlegen. Fahrende Bots verlieren die meiste Gesundheit beim Rammen (Zwerge überleben einen normalen Stoß und schlagen zurück).
- Die Bots sind schwächer als Menschen (ohne Unverwundbarkeit sterben sie nach etwa 5 Minuten), die Zahlen taugen also zum Vergleich der Szenarien, nicht als absolute Werte.

### Überhitzung mit aktivem Nachladen (Folge des Bot-Tests)

**Seit 19.12.2026 nur mit Karte:** Die Überhitzung ist standardmäßig aus und kommt mit der Kompromiss-Karte **Überdruck-Ventil** (+40 % Softeis-Feuerrate, ab der dritten Schicht eines Profils im Pool). Die Kühlbox kühlt dann 50 % schneller. `--mit-hitze` (Spiel und Bot-Simulation) spielt wie früher immer mit Überhitzung. Dazu die Krabbe in Minute 7 mit 1.600 statt 2.500 HP und halbem Gedränge, solange sie lebt, und der Takt der Kartenwahl (höchstens alle 22 s, Gesammeltes als Doppel-Aufwertung). Bot-Bericht: `docs/review/SCHUETZE-ENTLASTEN-2026-12-19.md`.

Bis 18.12.2026 galt:

Damit der Schütze mehr tun muss als die Taste zu halten, heizt Dauerfeuer den Softeis-Werfer auf: nach etwa 4 s (28 Schüsse) ist er überhitzt und schießt 2,5 s nicht. Wer vorher loslässt, kühlt ab. Während er überhitzt ist, läuft der Hitzebalken durch einen grünen Bereich (Ton „Ping“, HUD „JETZT FEUER DRÜCKEN!“). Ein Feuer-Druck dort kühlt sofort und gibt 4 s lang +30 % Schaden. Daneben gedrückt klemmt er und kühlt halb so schnell. Die Kühlbox kühlt jetzt 50 % schneller (statt +10 % Feuerrate). Protokoll Version 6.

Bot-Test danach (16 Runden): Dauerfeuer nach vorn bringt nichts mehr (388 Kills, Schütze untätig: 400), gutes Zielen mit Nachladen 1.394 Kills. Der Ziel-Bot lädt etwa 2,5-mal pro Minute nach, bei dichtem Mob bis 17-mal.

### Eissorten, Bestellungen und Waffelräder am Antrieb (04.12.2026)

- **Eissorten:** E, Mausrad bzw. Steuerkreuz rechts wechselt Erdbeere → Pistazie → Blaubeere. Jede Sorte hat Farbe **und Form** (seit 11.12.2026): Erdbeere Dreieck/Spitzmütze, Pistazie Quadrat/Würfel, Blaubeere Kreis/Kugel; graue Mützen liegen flach. Die Form steht auf Mütze, Softeis, Bestellblase über dem Kunden, über der Klappe des Wagens, in der Sortenwahl unten (drei Kugeln statt Textzeile) und auf der Minikarte. Ab Minute 1 tragen Zwerge farbige Mützen (Trupps einer Farbe, wechseln alle 12 s). Passende Sorte trifft doppelt, falsche halb, graue Mützen normal. Das Softeis hat die Farbe der Sorte. Solo (F2) wechselt die Sorte von selbst: wartender Kunde nahe der Schusslinie in Wurfweite zuerst, sonst die Mütze des ersten Zwergs auf der Linie. E, Mausrad oder Steuerkreuz wählen solo trotzdem von Hand, dann ruht die Automatik 4 Sekunden (GDD 12, seit 05.12.2026).
- **Bestellungen:** Ab 0:40 erscheinen Kunden 24–42 m entfernt (höchstens 2 wartend). Die Kugel über dem Kunden zeigt die Sorte, der Balken die Geduld (25 s). Richtige Sorte zugeworfen: +3 Trinkgeld, 12 XP, 8 % Tank. Falsche Sorte: −8 s Geduld. Das HUD zeigt die nächste Bestellung mit Entfernung, die Endstatistik die bedienten Kunden.
- **Waffelräder am Antrieb:** voll ab 7 m/s, im Stand nur 15 % Drehung und Schaden. Die Feuerspur der Flammenwaffel entsteht nur in Fahrt.
- **Streusel und Lautsprecher am Fahren:** Die Streuselkanone sprüht nur beim Driften, der Lautsprecher knallt beim Zünden des Drift-Turbos (9 m, 14 Schaden, 1,5 s Betäubung).
- Protokoll Version 7.

Bot-Test danach (16 Runden): Schütze mit Sorten und Kunden 1.521 Kills, 12,6 Kunden bedient; gut zielender Schütze ohne Sorten 989 Kills, 1,8 Kunden. Ein stehender Wagen überlebt keine Minute mehr.

### Retro-Look, Animation und Sounds (Phase 3: 3.1, 3.7, 3.13, 04.12.2026)

- **PS1-Look (3.1):** Intern 960 × 540 mit harten Pixeln (war schon so). Neu: Alle Greybox-Materialien laufen über `game/shaders/ps1_*.gdshader` mit Vertex-Snapping (Wackeln der Ecken), affinen Texturen und Dither-Transparenz statt Blending. Darüber liegt eine Ebene mit 15-Bit-Farbtiefe und geordnetem Dithering; das HUD bleibt scharf. **F5** schaltet den Retro-Look für den Vergleich ab.
- **Prozedurale Animation (3.7):** Der Wagen neigt sich in Kurven, nickt beim Bremsen und Beschleunigen und federt bei Landung und Rammstößen nach (`core/Vehicle/BodySpring.cs`). Zwerge hoppeln im eigenen Takt, wackeln und stauchen bei Treffern; eingefroren oder betäubt stehen sie still.
- **Retro-Sounds (3.13):** `python3 tools/sfx/sfx.py` erzeugt alle 20 Töne als WAV nach `game/assets/sfx/` (Rechteck, Dreieck, Rauschen, Bitcrusher; fester Seed). Das Spiel lädt sie automatisch, fehlende Dateien ersetzt es durch die alten Platzhalter. Neu sind ein „Plopp“ pro Softeis-Schuss und ein Rumms beim Rammen. `tools/sfx/funkfilter.sh <Datei oder Ordner> <Ziel>` macht aus Sprachaufnahmen der Chefin Funksprüche (Bandpass, Kompressor, Verzerrung, Rauschen, Klick und Squelch) als Ogg.
- Protokoll Version 8.

### Musik im Spiel (Phase 3: 3.14, 05.12.2026)

- **Musik-Spieler** in der bleibenden Hauptszene `Game` (`game/src/Audio/MusicPlayer.cs`), läuft über Neustarts weiter. Er fragt den Run jedes Bild nach dem Zustand und wählt das Stück (Regeln in `core/Audio/MusicDirector.cs`): Hauptmenü → `menu_titel`, Hof → `hof_onboarding`, Etappe 1 → Stufe 1, Etappe 2 und 3 → Stufe 2, Final-Sprint → Stufe 3, in der Lieferzone → Lieferstopp-Fassung, Boss → Boss-Stück, Ende → `ergebnis_lieferung` bzw. `ergebnis_wrack`.
- **Übergänge im Takt:** Stufen und Lieferstopp wechseln am nächsten Takt mit einem Takt Überblendung und laufen an derselben Stelle weiter, der Boss kommt am nächsten Schlag, Menü, Hof und Rundenende sofort. Kartenwahl und Pause klingen dumpf (Tiefpass bis 800 Hz, 85 % Tempo).
- **Takt-Sync für Effekte:** Fanfaren-Töne (Level-up, Teamgeist, Lieferung, Sonderkarte, Lieferstopp, perfektes Nachladen, Rundenende) fallen auf das nächste Sechzehntel, höchstens 89 ms später (bei 168 BPM). Treffer, Schüsse und Warnungen bleiben sofort. Der Zielmarker des Schützen pumpt im Takt, die Lieferzone blinkt im Takt.
- **Dateien:** `game/audio/music/<track-id>.ogg` mit den IDs aus [MUSIKLISTE.md](MUSIKLISTE.md). Fehlt ein Stück, greift die Rückfall-Kette (Stufe 3 → 2 → 1, Lieferstopp und Boss → Stufe, Hof → Menü), am Ende ein im Code erzeugter Platzhalter im Tempo und in der Tonart des Bioms (`MusicSynth`). Bis die Demo-Stücke da sind: `tools\musik-proben.ps1` kopiert die drei ACE-Step-Proben als `menu_titel`, `b1_strand_stufe1` und `boss_krabbe` (nur lokal, nicht im Repo).
- **Lautstärke:** Hauptmenü „Musik“ und „Effekte“, Enter geht im Kreis, Links/Rechts in 10er-Schritten. Gespeichert in `user://einstellungen.cfg`. Busse `Musik` und `Effekte` legt das Spiel selbst an.
- Test: `--musik-test` (Stufe 2 erst am Takt, Boss am Schlag, dumpf in der Kartenwahl, Wrack sofort, Töne auf dem Takt, Lautstärke auf dem Bus).

**Ergänzt 10.12.2026 (Rest von 3.14, dazu 3.15 und Geräusche):**

- **Gefahr-Lautstärke:** Die Musik wird bis zu 2 dB lauter, je enger es wird. Gefahr ist der höchste Wert aus Gedränge (40 Gegner im Umkreis von 18 m = voll), wenig Haltbarkeit (unter 35 %) und lebendem Boss (mindestens 60 %), Regeln in `MusicDirector.Danger`/`GainDb`. Ein Verstärker mit Limiter auf dem Musik-Bus setzt das um, gemächlich nach oben (3 dB/s). In Menü, Hof, Kartenwahl und Pause zählt die Gefahr nicht.
- **Funk-Ducking:** Solange die Chefin spricht, sinkt die Musik um 6 dB (schnell, 24 dB/s).
- **Lautsprecher im Takt:** Die Schockwelle beim Drift-Turbo wartet auf die nächste Achtel der Musik, höchstens 0,3 s (`CombatWorld.SpeakerBeatWait`, setzt der Host aus `MusicPlayer.UntilEighth`). Ohne Musik (Simulation, Tests) knallt sie sofort wie bisher. Der Gast sieht die Welle über das Netz.
- **Funksprüche der Chefin:** je 114 Aufnahmen auf Deutsch (`game/audio/voice/de/`) und Englisch (`game/audio/voice/en/`), erzeugt mit Fish Audio (Modell drama-3, Stimme „Two-Chefin“ aus Voice Design) und durch `tools/sfx/funkfilter.sh`. Das Sprechskript baut `tools/funk/skript.py` aus `texte.csv`: Sprüche mit Spieler bekommen `_p1`, `_p2` und `_x` (ohne Namen, Solo), Ketten-Lob `_10`/`_20`/`_30`/`_x`, gerissene Kette nur `_x`. Welche Datei passt, sagt `ChefRadio.VoiceIds`. Fehlt eine Aufnahme in der Spielsprache, bleibt das Platzhalter-Geplapper (eine deutsche Stimme läuft nicht unter englischem Text). Die Sprache folgt der Spielsprache (F8); für die übrigen fünf Sprachen gibt es keine Aufnahmen, dort bleibt das Geplapper. Der Kern-Test `SprechskriptInSprache_JedeAufnahmeLiegtAlsDateiVor` verlangt jede Aufnahme des Skripts in `de` und `en`. Neue Sprüche: `skript.py --fish de|en`, nur die neuen Zeilen erzeugen, durch den Funkfilter.
- **Geräusche aus dem SFX-Modell** (Stable Audio 3 Small SFX, lokal; Aufträge in `tools/sfx/ki_geraeusche.json`, Retro-Klang per `tools/sfx/ki_retro.sh`) in `game/assets/sfx/ki/`: Hupe je Wagen (`horn_<wagen>`), Kasse zur Lieferung und Pfeife zum verpassten Kunden als Schicht unter dem Retro-Ton, Blech-Crash beim Wrack, leise Umgebung je Biom (`ambience_<biom>`). Fehlt eine Datei, bleibt der Retro-Ton.

**Eiswagen-Leitmotiv in Varianten (19.12.2026, Gutachten 18.12.2026, Punkt 24):**

- Die Bimmel-Melodie steht genau einmal im Code (`core/Audio/Leitmotiv.cs`, 36 Sechzehntel) und kehrt in sechs Varianten wieder, gerechnet von `core/Audio/MotifSynth.cs` (ohne Godot, mit xUnit getestet):

| Variante | Wann | Klang |
| :--- | :--- | :--- |
| Bimmel | Eiswagen bimmelt (Hupe) | Glockenspiel, leicht verstimmt |
| Menü | Hauptmenü geht auf | leise Spieluhr eine Oktave tiefer, langsam, am Ende verzögert, in der Tonart des Menü-Titels (B-Dur) |
| Boss | ein Boss erscheint (ersetzt den Pfeifton) | Moll mit kleiner Sekunde, zwei Oktaven tiefer und langsam, übersteuert, pulsierend, durch Tiefpass gedunkelt und grob aufgelöst, über einem Bordun in zwei Oktaven mit reibender kleiner Sekunde |
| Sieg | Schicht vorbei (ersetzt den Rundenende-Ton) | Glockenspiel über weichen Terzen (Fläche eine Oktave tiefer), endet mit Lauf zur Oktave über einem gehaltenen Dur-Akkord |
| Wrack | Wagen wird zum Wrack, nach dem Blech-Crash | Spieluhr in Moll, die träge abläuft: jeder Ton 12 % langsamer und tiefer, langer Nachklang, bleibt vor dem Grundton stehen (gut 7 s) |
| Lockvogel | Bimmel-Sabotage im Duell | Bimmel schneller und schief |

- **Tonart:** Das Motiv folgt der Biom-Musik (`Leitmotiv.TonicFor`): Dur-Varianten in Moll-Bioms in der parallelen Dur-Tonart (Strand e-Moll → Bimmel in G-Dur), Boss und Wrack in Dur-Bioms in der parallelen Moll-Tonart. So passt es zu denselben Akkorden wie die Musik.
- **Eigener Spieler:** Die Varianten (außer Lockvogel) laufen auf einem eigenen Spieler, werden nicht von anderen Tönen abgeschnitten, und die Musik duckt sich solange um 6 dB wie beim Funk. Nach Sebastians erstem Anhören (19.12.) sind Menü leiser, Boss langsamer und dunkler, Sieg neu und Wrack träger. Gerechnet wird einmal je Variante und Tonart (32 kHz), danach aus dem Zwischenspeicher.
- `game/assets/sfx/chime.wav` und `s_chime` in `tools/sfx/sfx.py` sind entfallen, damit es nur eine Quelle gibt.
- **Hörproben:** `dotnet run --project tools/Leitmotiv -- --ziel=ORDNER` schreibt alle Varianten und die Bimmel und den Boss in jeder Biom-Tonart als WAV.
- Tests: Kern `LeitmotivTests`, `--musik-test` (Bimmel in der Biom-Tonart, Boss-Motiv auf eigenem Spieler), `--ende-test` (Sieg bzw. Wrack-Motiv).

### Strandpromenade (Phase 3: 3.8, 04.12.2026)

Die Arena ist jetzt in Zonen gebaut statt zufällig gestreut (`game/src/World/ArenaBuilder.cs`, Zonen in `core/World/BeachLayout.cs`):

- **Westen:** Promenade als Holzsteg mit bunten Buden, Laternen (schwer, Greifhaken-Anker), Mülleimern, Hecken dahinter und Poller-Gruppen am Übergang zum Strand.
- **Mitte:** Strand mit versetzten Schirmreihen und Liegen, Windschutz-Zäunen, Sandburgen und Fässern. Start und Testparcours (−Z) bleiben frei.
- **Osten:** nasser Sand und flaches Wasser bis zur Katapult-Kante. Im Wasser fährt der Wagen mit 80 % Tempo; Felsen stehen am und im Wasser.
- **Sonnenschirme** fliegen gerammt als Speer in Fahrtrichtung weiter und treffen alles im Umkreis von 2,6 m (45 Schaden, eigene Quelle „Prop“ in der Statistik).
- **Sonnencreme-Fässer** (weiß mit orangem Deckel) hinterlassen drei Lachen in Stoßrichtung, 30 s lang: Zwerge darin rutschen und werden langsam, der Wagen fährt darauf mit 125 % Tempo. Sonnencreme brennt wie Öl, Feuer darauf gibt einen Fettbrand.
- **Riesen-Sandburgen** (mittel) sind Trinkgeld-Truhen: +5 Trinkgeld, ein goldener und vier grüne Eiswürfel.
- Das Tempo von außen darf jetzt auch über 100 % gehen (bis 150 %), Turbo bleibt davon unberührt.

**Überarbeitung 06.12.2026 (Sebastians Testlauf: „nur bedingt als Strand erkennbar“).** Aufbau jetzt in `game/src/World/ArenaBuilder.Beach.cs`, von West nach Ost: Häuserzeile (Hotel, Eisdiele, Kiosk, Surfshop) · Promenade mit Palmen, Buden, Bänken, Laternen · Dünen mit Strandhafer · vier Bohlenwege bis ans Wasser mit Duschen · Strandkörbe und Windschutz im Westteil · Schirme mit Liegen und Handtüchern, Beachflags, Sonnensegel, Kioske, Sandspielzeug · Volleyballfeld und Strandbar im Norden · vier Schwimmmeister-Türme und die große Rettungsstation an der Wasserkante (schwer, Greifhaken-Anker) · Boote, Surfbretter · nasser Sand, Brandung (bewegt), flaches und tiefes Wasser, Bojenkette, Seebrücke. Rasterlinien sind durch Sandflecken ersetzt. Bilder aller Orte: `godot --path game -- --bilder=<ordner>` (braucht ein Fenster, in der Cloud mit `xvfb-run` und `--rendering-driver opengl3`).

**Ausdünnung 06.12.2026 (Sebastian: „zu viel los“).** Kein gleichmäßig verstreuter Kleinkram mehr. Der Sand ist in Strandlager gegliedert (`BeachLayout.CampCenters`, rund 40 Gruppen): im Westen drei bis vier Strandkörbe im Bogen hinter Windschutz, sonst zwei bis drei Schirme mit Liegen; Handtücher, Eimer und Muscheln liegen nur dort, ab und zu eine Kühlbox, ein Wasserball oder eine Sandburg. Dazwischen bleiben drei Längs-Fahrbahnen (X = −70, 20, 76), eine Querfahrbahn (Z = 10) und die Bohlenwege mit 4 m Rand frei; Beachflags markieren die Enden. Wurfteile liegen an festen Lagerplätzen (`BeachLayout.Depots`): zehn Fass-Haufen mit roter Flagge (an den Dünen-Enden der Bohlenwege, bei den Türmen, zwei mitten auf dem Strand), Kühlboxen an Strandbar und Kiosken, Sonnencreme unter den vier Sonnensegeln und an der Rettungsstation, Wasserbälle am Volleyballfeld. Kioske stehen an den Kreuzungen. Die Minikarte zeigt die Lager als dunkle Flecken und die Fass-Haufen als orange Rauten.

**Nachschub während der Runde (06.12.2026, Sebastian: „damit die Leute nicht an einer Ecke bleiben“).** Ab 0:25 fällt alle 20–32 s ein Abwurf irgendwo auf freien Sand, 35–100 m vom Wagen entfernt (`core/World/SupplyDrops.cs`): Fässer (45 %), Kühlboxen, Sonnencreme oder Wasserbälle, am Campingplatz Gasflaschen oder Kühlboxen auf freien Rasen oder eine Gasse. Die Teile fallen vom Himmel, der HUD meldet „Nachschub abgeworfen!“, die Minikarte zeigt den Ort 25 s als gelben Ring. Zusätzlich füllen sich die festen Lagerplätze langsam wieder auf: Fehlt etwas, kommt alle 45 s ein Teil zurück (`DepotRefill`). Nur der Host würfelt; der Gast bekommt Abwurf und Auffüllen als Netz-Ereignis (Protokoll Version 14). In Testskripten ist der Nachschub aus, der Smoke-Test prüft ihn gezielt (`nachschub=`).

**Minikarte (06.12.2026)** unten rechts: ganze Arena mit Zonen, der Wagen als Pfeil, Gegner rot (Sondergegner größer, Boss und Inspektor als Ring), wartende Kunden in ihrer Eissorte, die offene Lieferzone grün. Im Hof ausgeblendet (`game/src/UI/MiniMap.cs`).

### Biom 2 Campingplatz als Greybox (C-38, 05.12.2026)

- **Wählbar** im Hauptmenü („Biom: Strandpromenade / Campingplatz“; der Run baut dann die andere Arena, das Menü bleibt offen) oder mit `--biom=camping`. Online übernimmt der Gast das Biom des Hosts (Welcome trägt es, Protokoll Version 12).
- **Layout** (`core/World/CampingLayout.cs`, `game/src/World/ArenaBuilder.Camping.cs`), überarbeitet am 07.12.2026 mit den Erkenntnissen vom Strand (lieber gruppieren als mehr Deko, freie Fahrbahnen, feste Lagerplätze): Statt eines vollen 32-m-Rasters gibt es vier erkennbare Viertel mit Stellplatz-Gruppen (Halbmesser 6 m) und freiem Rasen dazwischen. Nordwest Dauercamper (Wohnwagen mit Vorzelt und Gartenzaun), Nordost Zeltwiese (Zeltkreise um Lagerfeuer, Grillplatz), Südwest Brandecke (ausgebrannte Wohnwagen als Greifhaken-Anker, Wohnmobile), Südost Familien (Wohnwagen, Kinderzelt, Planschbecken, Wäscheleine) mit Spielplatz und Waschhaus. Gassen: zwei 16 m breite Hauptstraßen durch den Start, je drei Längs- und vier Quergassen (8 m), Uferweg am See; an den Kreuzungen Laternen (Anker). Westen: Waldrand mit Tannen, Holzlagern und Waldwegen. Osten: Badesee mit Liegewiese, Steg und Tretbooten; im Wasser bremst der Wagen wie im Meer. Am Start Rezeption mit Schranke und Platzladen. Dixi-Klos stehen in Dreierreihen an festen Orten. Auf dem Rasen fährt der Wagen mit 90 % Tempo, auf Kies voll. Testparcours und Startfässer wie am Strand.
- **Wurfteile am Campingplatz** (07.12.2026): 18 feste Lagerplätze (`CampingLayout.Depots`): Gasflaschen am Gastausch des Platzladens, an den Waschhäusern und in jedem Viertel, Ölfässer an den Holzlagern, Kühlboxen an Laden, Grill und See, Wasserbälle am Spielplatz und an der Liegewiese. Sie füllen sich wie am Strand langsam wieder auf; Abwürfe fallen auf freien Rasen oder Gassen, nie in den See, den Wald oder eine Stellplatz-Gruppe. Die Minikarte zeigt Wald, See, Gassen, Gruppen, Gebäude, Dixi-Reihen und die Gas-/Fass-Lager.
- **Modelle** (07.12.2026): Wohnwagen, ausgebrannter Wohnwagen, Zelt in vier Farben, Dixi-Klo und Tanne als Blockbench-Modelle aus `tools/blockbench/camping_modelle.py` (wie die Strand-Modelle). Bilder: `--bilder=<Ordner> --biom=camping` macht zusätzlich Schrägblicke auf die Viertel.
- **Interaktiv (GDD 10.2):** Propangas-Flaschen (grau mit rotem Ventil) explodieren und zünden Flaschen und Fässer im Umkreis von 6 m kurz danach mit (Kettenreaktion). Dixi-Klos (blau) hinterlassen umgefahren eine grüne Stinkwolke (5,5 m, 8 s), in der Gegner betäubt stehen.
- **Gegnermix** (`CombatWorld.CampingSpawnPlan`): Böller-Zwerge ab 75 s und als Dreiertrupp (jeder 29. Spawn, nach Bot-Test vom 07.12.2026 seltener als vorher), Maulwürfe und Eimer-Zwerge häufiger, Möwen seltener, Spucker selten; keine Strandkrabben und Rettungsschwimmer. Minute 7 Waschbär Langfinger (siehe Zwischenbosse), Minute 14 der Grillkönig (siehe Abschlussbosse).
- **Musik:** eigener Rahmen (132 BPM, G-Dur, Track-IDs `b2_camping_*`); bis Stücke da sind, spielt der Platzhalter im Campingplatz-Tempo.
- Keine Modelle und Texturen (kommen nach der Zeitmessung aus S-09). Fahrzeug 2 ist der Müllwagen (siehe unten).
- Test: `--camping-test --biom=camping` (Arena und Kampf kennen das Biom, Gas-Kette, Stinkwolke, Fahrt durch die Gassen); mit Grafik und `--capture=<Ordner>` Bilder.

### Biom 3 Kleingartenkolonie (07.12.2026)

- **Wählbar** im Hauptmenü, sobald 8 Lieferstopps geschafft sind, oder immer mit `--biom=garten`. Online übernimmt der Gast das Biom des Hosts.
- **Layout** (`core/World/GardenLayout.cs`, `game/src/World/ArenaBuilder.Garden.cs`), nach dem Vorbild von Strand und Campingplatz: Hauptwege (gepflastert) kreuzen am Start, ein Ringweg läuft um die Kolonie, Gartenwege teilen jedes Viertel in vier Blöcke mit bis zu vier Parzellen. Nordwest **Alte Kolonie**: Hecken rundum und zwischen den Parzellen, nur jede zweite Trennhecke hat einen Durchgang (Labyrinth), kleine Lauben, Zwergengruppen. Nordost **Gemüsebeete**: offen mit Lattenzäunen, drei weiche Beete je Parzelle (78 % Tempo), Gewächshäuser, Vogelscheuchen, viele Rasensprenger. Südwest **Laubenpieper**: große Lauben (schwer, Greifhaken-Anker) mit Veranda, Zwergenparaden am Tor, Hecke zum Weg und Zäune dazwischen, Vereinsheim mit Biergarten am Start. Südost **Vereinswiese**: Festzelt (Anker), Spielplatz, Teich mit Zwergen-Ausstellung am Ufer (Wasser bremst wie am Strand). Außen **Obstwiesen** mit Apfelbäumen (Anker) und Komposthaufen. Eingangstor „KGV Frohsinn e.V.“ über dem Hauptweg.
- **Fahren:** Hecken sind mittel. Sie bremsen stark, im Drift, Turbo oder Sprung bricht ein Stück (höchstens 5 m, also wagenbreit) heraus und die Lücke bleibt bis zum Rundenende: eigene Abkürzungen. Zäune sind leicht und zersplittern immer. Rasen 92 %, Beete 78 %, Wege 100 %.
- **Interaktiv (GDD 10.2):** Gartenzwerg-Statuen (rot/blau, rund 125 Stück) zerspringen beim Überfahren in Splitter (4,5 m, 30 Schaden). Düngersäcke platzen zur gelben Ätzwolke (5 m, 7 s): Sandeimer fallen ab, Krabben- und Boss-Panzer schützen 2,5 s lang nicht, 6 Schaden je Sekunde; geworfen gibt es die Wolke am Aufschlag. Rasensprenger (5,5 m, 9 s) und Hydranten an den Ring-Einmündungen (mittel, 8 m, 14 s) sprühen eine Fontäne, die Möwen vom Himmel holt (26 Schaden/s auf Fliegendes) und Zwerge langsam macht.
- **Wurfteile:** 17 feste Lagerplätze (`GardenLayout.Depots`): Düngersäcke auf den Obstwiesen und an der Festwiese, Benzinfässer in den Ecken und am Vereinsheim, Kühlboxen an Vereinsheim, Festwiese und Spielplatz. Abwürfe: Dünger 50 %, Fässer 30 %, Kühlboxen 20 %, nie in Parzellen oder den Teich.
- **Gegnermix** (`CombatWorld.GardenSpawnPlan`): 15 % mehr Gegner gleichzeitig (Gartenzwerg-Massen), Eimer-Zwerge ab 45 s (jeder 8. Spawn), Maulwürfe ab 90 s häufig, Möwen-Schwärme ab 100 s (dafür die Fontänen), Böller-Zwerge selten, Spucker spät, Kraken selten aus dem Teich; keine Krabben, Rettungsschwimmer und Quallen. Bot-Simulation (16 Runden): Duo 6,4 min, Solo 3,7 min, auf dem Niveau des Campingplatzes (6,2 / 3,7).
- **Modelle:** 15 Blockbench-Modelle aus `tools/blockbench/garten_modelle.py` (Hecke, Zaun, zwei Lauben, zwei Zwergen-Statuen, Rasensprenger, Hydrant, Düngersack, Gewächshaus, Vogelscheuche, Komposter, Obstbaum, Vereinsheim, Festzelt).
- **Musik:** Rahmen `b3_garten_*` (140 BPM, B-Dur), bis Stücke da sind Platzhalter im Tempo. Minute 14 kommt der Zwergenkönig (siehe Abschlussbosse).
- Test: `--garten-test --biom=garten` (Arena und Kampf kennen das Biom, Hecken, Statuen, Hydranten, volle Lager, Splitter erledigen drei Zwerge, Ätzwolke, Fontäne, Fahrt über den Hauptweg); Bilder mit `--bilder=<ordner> --biom=garten`.

### Biom 5 Vulkan-Freizeitpark (07.12.2026)

- **Wählbar** im Hauptmenü, sobald 25 Lieferstopps geschafft sind, oder immer mit `--biom=vulkan`. Laut Plan kommt er mit 1.0 (7.1); gebaut ist er schon, Minute 14 kommt Vulki, das Magma-Maskottchen (siehe Abschlussbosse). Die Schlussbestellung ist hier der Finalboss „Der Kunde“ (siehe unten, 10.12.2026).
- **Layout** (`core/World/VolcanoLayout.cs`, `game/src/World/ArenaBuilder.Volcano.cs`): Hauptwege kreuzen am Eingang „Vulkania“, eine Promenade läuft im Ring, im Nordosten unterbrochen vom Vulkan (unbefahrbar, Greifhaken-Anker, glühender Krater). Drei Lava-Bäche: vom Vulkan nach Süden (Steinbrücke am Hauptweg), nach Westen (unter dem Start-Korridor im Tunnel) und ein Abzweig in den Lavasee. Nordwest Achterbahn-Land mit Gerüst (Stützen sind Anker), Südwest Kirmes mit Karussell, Riesenrad und Autoscooter-Halle, Südost Dino-Land mit Maskottchen-Bühne. Buden, Laternen, Warteschlangen-Gitter, Palmen, Lavafelsen.
- **Lava** (`CombatWorld.Volcano.cs`): 10 HP je Sekunde (nicht im Sprung, nicht auf Dämmen), die Stoßstange brennt danach 3 s. Gegner am Boden verbrennen darin (18 Schaden/s), Bosse und Möwen nicht: wer den Pulk durch den Bach zieht, räumt auf. Vulkanasche bremst auf 85 %.
- **Achterbahn-Dämme:** acht 2,5 m hohe Dämme mit Rampen über die Bäche, an jedem Ende ein Booster-Pad (`BoosterPad`), das mit Turbo und Hüpfer auf den Damm katapultiert (nur in Fahrtrichtung).
- **Interaktiv (GDD 10.2):** Magma-Fässer (Lager und verstreut, nicht werfbar) machen die Stoßstange 8 s zum Feuer-Rammbock: Rammen ×1,75, Panzer schmilzt kurz, Feuer unter dem Gegner; Flammen am Wagen, beim Gast über ein Bit im Snapshot. Sechs Riesen-Maskottchen-Piñatas (mittel, platzen im Drift/Turbo/Sprung) laden eine zufällige, nicht gesperrte Chaotische Sonderkarte in den Spezial-Slot; ist er voll, gibt es eine halbe Stufe Erfahrung.
- **Wurfteile:** 14 Lagerplätze (`VolcanoLayout.Depots`): Magma-Fässer an Vulkan und Bächen, Benzinfässer in den Ecken, Kühlboxen an Buden. Abwürfe: Magma 40 %, Fässer 40 %, Kühlboxen 20 %, nie in Lava, am Vulkan oder auf Dämmen.
- **Gegnermix** (`CombatWorld.VolcanoSpawnPlan`): 10 % mehr Gegner, Eimer-Zwerge und Böller-Zwerge früh, Spucker, Möwen, Maulwürfe in der Asche, spät Rettungsschwimmer; keine Krabben, Quallen, Kraken. Bot-Simulation (16 Runden, Bots umfahren Lava): Duo 5,7 min, Solo 4,1 min (Strand 6,5 / 5,6), also etwas schwerer als die anderen Biome.
- **Modelle:** 11 Blockbench-Modelle aus `tools/blockbench/vulkan_modelle.py` (Eingangssäule, Karussell, Riesenrad, Autoscooter, Bühne, Dino, Bude, Gitter, Lavafels, Magma-Fass, Piñata „Magmi“).
- Test: `--vulkan-test --biom=vulkan` (Arena, Kampf, Musik, Pads, Piñatas, Magma-Fass gibt Feuer-Rammbock mit Flammen, Piñata lädt Sonderkarte, Lava kostet HP und zündet, Booster-Pad katapultiert auf den Damm); Bilder mit `--bilder=<ordner> --biom=vulkan`.

### Biom 4 Seebrücke und Hafen (07.12.2026)

- **Wählbar** im Hauptmenü, sobald 15 Lieferstopps geschafft sind, oder immer mit `--biom=hafen`. Laut Plan ein Inhalts-Update im Early Access (6.7); gebaut ist es schon, freigeschaltet wird es über die Lieferstopps.
- **Layout** (`core/World/HarbourLayout.cs`, `game/src/World/ArenaBuilder.Harbour.cs`): Ab der Kaikante (x = 50) im Osten tiefes Hafenbecken mit fünf Holzstegen, in der Mitte die breite Seebrücke mit Leuchtturm-Plattform; je zwei Stege sind am Kopf verbunden (Stegrunde). Kaistraße längs der Kante. Nordwest **Containerterminal**: Stapel ein bis drei hoch (schwer, Greifhaken-Anker) in Reihen mit Gassen, zwei Ladekräne. Südwest **Fischereihafen**: inneres Becken mit Stegkreuz, Fischmarkt mit acht Ständen. Südost Hafenmeisterei am Start und **Werft** mit Booten auf Hängern. Westrand Lagerhallen. Kutter im Becken, Bojenreihe am Rand, Rettungsringe an der Kaikante.
- **Sturz ins Wasser** (`WaterRescue`, GDD 10.2): Wer neben den Steg fährt und nicht in der Luft ist, sinkt nach 0,35 s, verliert 15 % der Höchst-HP und wird mit dem Rettungsring an die letzte sichere Stelle an Land gesetzt (mindestens 4 m vom Wasser). Mit dem Dachsprung kommt man über kurze Lücken.
- **Interaktiv (GDD 10.2):** Hafenpoller (schwer) an Kai und Stegen als Greifhaken-Anker. Fischfässer platzen zum Köder (3,5 m, 10 s): Möwen aus 22 m fliegen hin, landen, fressen und können überfahren werden. Unter jedem der vier Ladekräne hängt ein Container (Lagerplatz), den der Schütze mit dem Greifhaken wirft: 5 m, 90 Schaden, Bosse und Elite zusätzlich 300 am Panzer vorbei.
- **Wurfteile:** 16 feste Lagerplätze (`HarbourLayout.Depots`): 4 Container an den Kränen, Fischfässer am Markt, an den Stegansätzen und am Fischereihafen, Ölfässer im Terminal, Eiskisten an Markt und Hafenmeisterei. Abwürfe: Fischfässer 45 %, Ölfässer 35 %, Kühlboxen 20 %, nie am Wasser oder in Stapeln.
- **Gegnermix** (`CombatWorld.HarbourSpawnPlan`): Möwen-Schwärme früh und oft (dafür die Köder), Krabben und Klammer-Kraken aus dem Becken, Quallen-Pfützen, Eimer-Zwerge, wenige Böller-Zwerge und Spucker; keine Maulwürfe (Beton) und keine Rettungsschwimmer. Bot-Simulation (16 Runden, ohne Stürze ins Wasser): Duo 7,3 min (Strand 6,5, Kleingarten 6,4).
- **Modelle:** 14 Blockbench-Modelle aus `tools/blockbench/hafen_modelle.py` (Container in vier Farben, Kran-Container, Hafenmeisterei, Fischstand, Lagerhalle, Boot auf Hänger, Leuchtturm, Kutter, Poller, Portalkran, Fischfass).
- **Musik:** Rahmen `b4_hafen_*` (150 BPM, D), Platzhalter im Tempo. Boss bleibt vorerst die Krabbe.
- Test: `--hafen-test --biom=hafen` (Arena, Kampf und Musik kennen das Biom, Stapel, Kräne, Container, Fischfässer, volle Lager, Fischfass lockt Möwen auf den Boden, Sturz ins Becken mit Rettung an Land); Bilder mit `--bilder=<ordner> --biom=hafen`.

### Müllwagen als zweiter Wagen (Greybox, 07.12.2026)

- **Wählbar** im Hauptmenü („Wagen: Eiswagen / Müllwagen“; der Run baut dann den anderen Wagen, das Menü bleibt offen) oder mit `--wagen=muell`. Online gilt der Wagen des Hosts (Welcome trägt ihn, Protokoll Version 18). Werkstatt, Karten, Trophäen und Schäden gelten für beide Wagen.
- **Fahren** (`DriveTuning.GarbageTruck`, `game/data/vehicles/muellwagen_tuning.tres`): panzerhaft und langsam. 12,5 statt 16 m/s, zäh beim Anfahren, klebt auf der Straße, kurzer kantiger Drift, Ramm-Front 3,2 m (im Drift 5 m), rammt 30 % kräftiger. 120 HP (bis 10.12.2026 150), nimmt 30 % weniger Kontaktschaden, verbraucht 10 % mehr Sprit.
- **Schussfeld nur vorn** (±60°, GDD 9): Die Dosen-Schleuder sitzt am Beifahrerfenster. Der Fahrer muss die Nase auf das Ziel drehen.
- **Mülltrennung am Förderband** (Schützen-Aufgabe, ersetzt Eissorten): Gegner, die näher als 7 m am Wagen sterben oder gerammt werden, werfen ihre Reste in den Schacht (Elite 2, Boss 5 Teile). Die Teile laufen über das Band (höchstens 6; seit 11.12.2026 am Wagen: die offene Tonne an der Beifahrerseite leuchtet mit aufgeklapptem Deckel, die Teile schweben in Form und Farbe darüber, das vorderste sinkt, bis es fällt; die HUD-Leiste ist weg) und fallen alle 1,4 s in die Tonne, deren Klappe offen ist. Die Klappe wechselt mit derselben Taste wie die Eissorte (E, Mausrad, Steuerkreuz); solo stellt sie sich auf das vorderste Teil. Tonnen: gelb (Verpackung), grün (Glas), blau (Papier). Die Zwergen-Mützen zeigen beim Müllwagen diese Farben; ohne Mütze bekommt der Rest eine zufällige Farbe. Richtig sortiert: +2 % Pressladung. Falsch: Fehlwurf, jeder zehnte ruft das Ordnungsamt. Volles Band: Reste fallen daneben. Die Mützen ändern beim Müllwagen den Schaden nicht.
- **Anwohner mit Tonne** (ersetzen die Eiskunden): wollen ihre Tonne in einer Farbe geleert haben, der Schütze trifft sie mit der passenden Klappe. Trinkgeld, Sprit, XP und Ladung wie beim Kunden.
- **Pressladung** (Sonderwaffe, Y/Q): Müllblock rollt 34 m nach vorn (nicht zum Zielpunkt), 3,6 m breit, 80 Schaden je Gegner einmal, drückt zur Seite, zerfällt am Ende (4,5 m, 40 Schaden). Lädt über Sortieren (2 %), Anwohner (8 %) und Lieferstopps (50 %); Kills laden nicht. Der Rammbock-Nachlader gibt beim Müllwagen nur 2 % je 12 Ramm-Kills (voll wäre bei diesem Wagen alle paar Sekunden).
- **Modell (seit 07.12.2026 abends):** Blockbench-Modell `fahrzeug_muellwagen.glb` plus Dosen-Schleuder `fahrzeug_muellwagen_turm.glb` (grüne Kabine, Aufbau mit oranger Bauchbinde, Räumschild, drei Tonnen an der Beifahrerseite, Rundumleuchte, Schüttung). Fehlt die Datei, baut der Code die alte Greybox.
- **Bot-Abgleich** (`tools/Simulation`, `--wagen=muell`, Bericht `out/bericht-muell.md`, je 32 Runden gegen den Eiswagen): Beide gut: 5,7 statt 7,4 min, 3.200 statt 2.400 Kills, Endpunkte etwa +20 %. Solo automatisch ähnlich (+18 %). Pressladung etwa alle 50 s. Der Müllwagen lebt vom Rammen und ist riskanter: wer nicht sortiert, verliert die Pressladung und bekommt das Ordnungsamt. Werte geschätzt, Menschen-Test steht aus.
- Test: `--muell-test --wagen=muell` (Wagen und Werte, Rammen füllt das Band, Sortieren, Pressladung); mit Grafik und `--capture=<Ordner>` Bilder.

### Rasenmäher-Traktor und Hochzeitslimousine (07.12.2026)

Damit sind die vier Wagen des Early-Access-Starts (GDD 9) spielbar. Menü „Wagen“ schaltet reihum Eiswagen → Müllwagen → Traktor → Limousine, Kommandozeile `--wagen=traktor` bzw. `--wagen=limo`. Online gilt der Wagen des Hosts (Protokoll Version 20).

**Rasenmäher-Traktor** (`DriveTuning.LawnTractor`, `traktor_tuning.tres`):
- **Fahren:** langsam (13,5 m/s), sehr wendig (Lenkrate 2,9, volle Lenkung schon ab 4 m/s), driftet weit. 90 HP, 20 % weniger Kontaktschaden (das Mähwerk schirmt ab), 15 % weniger Sprit.
- **Schussfeld rundum, kurze Reichweite:** Laubbläser auf dem Korb, Wurfweite 75 % des Eiswagens, dafür +30 % Schaden.
- **Mähwerk** (Fahrer): Kleingegner direkt vor und unter dem Traktor werden gemäht (240 Schaden/s), solange er rollt. Größere Gegner rammt er normal.
- **Grasfangkorb** (Schützen-Aufgabe, ersetzt Eissorten): Gemähtes und Gerammtes füllt den Korb (3 % je Kleingegner, Elite 15 %). Voller Korb: **Mähwerk verstopft**, bis der Schütze ihn nutzt. Seit 19.12.2026 drei Wege (Gutachten-Punkt 23):
  - **Mulch sofort:** Taste der Eissorte (E, Mausrad, Steuerkreuz) **tippen** wirft den Korb beim Loslassen als **Schnittgut-Wolke** auf den Zielpunkt (bis 16 m, Radius 3 bis 7 m je nach Füllung): Gegner geblendet 0,6 s und 2,5 s gebremst.
  - **Heuballen:** Taste **halten** (ab 0,35 s, Korb mindestens halb voll; HUD „Heuballen gepresst!“), beim Loslassen rollt der ganze Korb als Ballen in Zielrichtung (24 m, 2,2 m breit, bis 60 Schaden nach Füllung, kleiner Wolkenplatzer am Ende). Lädt die Walze wie die Wolke. Mit dem Mausrad geht nur Tippen.
  - **Lieferung:** Korb aufheben und nah (5 m) an einem wartenden Kleingärtner vorbeifahren: eine Portion (25 % Korb) mit 2 Trinkgeld und 15 % Ladung extra.
  - Solo: Die Automatik wirft Gärtnern die Wolke erst zu, wenn sie bald gehen (unter 12 s) oder der Korb fast voll ist, sonst bleibt Zeit für die Lieferung. Fast voller Korb ohne Gärtner: Heuballen in einen Pulk ab 5 Gegnern, sonst Wolke.
- **Kleingärtner** statt Eiskunden: wollen Mulch, Wolke und Lieferung bedienen sie (Softeis nicht).
- **Heuballen-Walze** (Sonderwaffe, Y/Q): rollt in Zielrichtung 38 m, 3,4 m breit, 75 Schaden, schiebt Überlebende vor sich her und zerplatzt (5 m, 30 Schaden) zu einer großen Wolke. Lädt über geleerte Körbe (voller Korb 30 %), Gärtner (8 %), Lieferstopps (50 %).

**Hochzeitslimousine** (`DriveTuning.WeddingLimo`, `limousine_tuning.tres`):
- **Fahren:** schnell (19 m/s), lenkt träge (1,65, volle Lenkung erst ab 9 m/s), wenig Haftung, langer Drift. 140 HP (schwere Karosse), 25 % weniger Kontaktschaden, rammt 30 % kräftiger (lange Motorhaube), 5 % mehr Sprit (Ausgleich 10.12.2026).
- **Schussfeld nur hinten** aus dem Schiebedach (±75°).
- **Dosenkette** (Wagen): Gegner 2,4 bis 7 m hinter dem Heck nehmen bei Tempo Schaden (bei voller Fahrt reicht ein Scheppern für einen Zwerg).
- **Gaben** (Schützen-Aufgabe, ersetzt Eissorten): Rosen, Reis, Konfetti, gleiche Taste. **Reis lässt ausrutschen** (2,5-mal länger gebremst, kippt zur Seite). Mützen zählen nicht.
- **Hochzeitsgäste** statt Eiskunden: wollen eine bestimmte Gabe. Weil nur nach hinten geworfen wird, fährt der Fahrer an ihnen vorbei.
- **Brautstrauß** (Sonderwaffe, Y/Q): fliegt nach hinten auf den Zielpunkt (bis 24 m; nach vorn gezielt landet er 14 m hinter dem Heck), alle Gegner in 9 m stürzen sich darauf, balgen sich 3,5 s und stehen still. Lädt über Gäste (18 %), Dosenketten-Kills (0,6 %), Lieferstopps (50 %).

**Modelle:** Blockbench-Modelle aus `tools/blockbench/fahrzeug_modelle.py` (Karosserie + drehbarer Aufsatz je Wagen), Quellen in `art/blockbench/fahrzeug_*.bbmodel`. Trophäen und Schäden hängen noch an den Positionen des Eiswagens.

**Bot-Abgleich** (`tools/Simulation`, `--wagen=traktor|limo`, Berichte `out/bericht-traktor.md`, `out/bericht-limo.md`, je 16 Runden; „Beide spielen gut“): Eiswagen 6,5 min, Müllwagen 5,9, Traktor 7,2, Limousine 5,5. Beim Traktor hängt fast alles am Schützen: Wer den Korb nicht leert, hält nur 4,2 min (Mähwerk verstopft). Die Limousine lebt von der Dosenkette (über 400 Kills je Runde). Lehre aus dem Abgleich: Der Traktor-Bot, der in Pulks fährt, starb nach 3 min; zum Mähen reicht es, Pulks zu streifen. Werte geschätzt, Menschen-Test steht aus.

Tests: `--traktor-test --wagen=traktor` (Werte, Mähen, Korb im HUD, Wolke getippt, Heuballen gehalten, Walze), `--limo-test --wagen=limo` (Schussfeld hinten, Dosenkette, Brautstrauß); mit Grafik und `--capture=<Ordner>` Bilder.

### Pizza-Roller und Feuerwehr-Oldtimer (08.12.2026, Plan 6.8)

Die beiden Wagen, die laut GDD 9 während des Early Access dazukommen, sind spielbar. Menü „Wagen“ schaltet reihum weiter (nur gekaufte Wagen, siehe Fuhrpark unten): … → Limousine → Pizza-Roller → Feuerwehr → Fahrschulwagen → Eiswagen, Kommandozeile `--wagen=pizza` bzw. `--wagen=feuerwehr`. Online gilt der Wagen des Hosts (Protokoll Version 22: Ofen und Wasserdruck im Snapshot, Ereignisse für Familienpizza und Löschschaum).

**Pizza-Roller mit Beiwagen** (`DriveTuning.PizzaScooter`, `pizzaroller_tuning.tres`):
- **Fahren:** schnellster Wagen (20,5 m/s), zieht kräftig an (13), lenkt flink (2,5, voll ab 6 m/s), wenig Haftung (12, „kippt leicht“), schmale Ramm-Front. 145 HP, 28 % weniger Kontaktschaden (der Beiwagen fängt Stöße ab), 25 % weniger Sprit (Ausgleich 10.12.2026).
- **Schussfeld nur rechts** aus dem Beiwagen (±85°, bis 10.12.2026 ±80°). Der Hauptschuss sind Peperoni (+25 % Schaden), Mützen zählen nicht.
- **Pizza-Ofen** (Schützen-Aufgabe, ersetzt Eissorten): backt alle 4,5 s eine Pizza, höchstens 3. Fertige Pizzen kühlen in 28 s ab, die älteste fliegt zuerst. Die Sortentaste (E, Mausrad, Steuerkreuz) wirft sie als **Frisbee** auf den Zielpunkt (24 m/s, 24 m weit). Gegner auf der Bahn fangen sie ab (45 Schaden), kalte Pizzen taugen also als Wurfgeschoss, wenn der Ofen voll ist.
- **Besteller an der Haustür** statt Eiskunden: wollen irgendeine Pizza, Peperoni bedienen nicht. **Heiß** geliefert (über 50 %) gibt es 2 Trinkgeld und 20 % Ladung extra. Solo wirft die Automatik zum Besteller, sobald er rechts in Wurfweite steht.
- **Familienpizza** (Sonderwaffe, Y/Q): riesige Pizza zur Seite (nach vorn gezielt geht sie gerade nach rechts), prallt bis zu 14-mal von Gegner zu Gegner (60 Schaden, nächster Gegner in 10 m). Lädt über Lieferungen (heiß 28 %, kalt 13 %), Lieferstopps (50 %); Kills laden nicht.

**Feuerwehr-Oldtimer** (`DriveTuning.FireEngine`, `feuerwehr_tuning.tres`):
- **Fahren:** Tempo wie der Eiswagen (16 m/s), etwas zäher beim Anfahren, **bremst fast doppelt so hart** (52 statt 30), klebt. 140 HP, 30 % weniger Kontaktschaden, **Rammbügel** (Rammschaden ×1,5), 5 % mehr Sprit (Ausgleich 10.12.2026).
- **Schussfeld ±120° um vorn:** Der Wasserwerfer steht hinter der Kabine, nach hinten versperrt die Leiter.
- **Wasserwerfer** statt Softeis: 60 % Schaden, aber 3,5-facher Rückstoß und kurz gebremst. Stärke und Schub hängen am **Wasserdruck**; ohne Druck spritzt ein Rinnsal (35 %). Die Pumpe füllt von selbst 12 % je Sekunde nach.
- **Düse wählen** (Schützen-Aufgabe, gleiche Taste, seit 19.12.2026 statt Pumpen im Takt, Gutachten-Punkt 23), HUD zeigt Druck und Düse:
  - **breit:** Fächer aus drei Strahlen (±11°), je 45 % Schaden und voller Schub, 3 % Druck je Salve (Dauerfeuer leert den Druck in gut 12 s). Zum Freiräumen.
  - **gebündelt:** ein Strahl, 35 % weiter, 160 % Schaden, 30 % Schub, löscht Lauben 1,6-mal so schnell wie früher, 2 % Druck je Strahl (hält fast endlos).
  - **Stoß:** spritzt nicht, die Pumpe lädt 1,6-mal so schnell. Ab 50 % Druck löst Feuern einen Schwall aus und verbraucht den ganzen Druck: Kegel bis 10 m (±29°), 40 Schaden × Druck, betäubt 0,5 s, schiebt weit, löscht 60 % einer Laube.
  - Solo wählt die Automatik alle 0,5 s: Laube in Reichweite gebündelt, Pulk (5 in 8 m) Stoß, sonst breit. Im Hof lassen sich die Düsen schon umschalten.
- **Brennende Gartenlauben** statt Eiskunden: brennen 40 s. Alle 7 s (solo alle 14 s) springt ein **Feuer-Zwerg** (Böller-Zwerg) heraus. Der Strahl löscht sie (etwa 12 Treffer bei vollem Druck), abgebrannt zählt wie ein verpasster Kunde.
- **Löschschaum-Flut** (Sonderwaffe, Y/Q): Kegel 15 m in Zielrichtung (±34°), 20 Schaden, schiebt kräftig weg, 4 s rutschig gebremst, löscht alle Lauben im Kegel und füllt den Druck. Lädt über gelöschte Lauben (28 %), Lieferstopps (50 %).

**Modelle:** Blockbench-Blockouts aus `tools/blockbench/fahrzeug_modelle.py` (`fahrzeug_pizzaroller`, `fahrzeug_feuerwehr`, je mit `_turm`). Roller links, Beiwagen mit Ofen und Koch rechts; Feuerwehr rot mit Messingkühler, Glocke, Holzleiter und Wasserwerfer.

**Bot-Abgleich** (`tools/Simulation`, `--wagen=pizza|feuerwehr`, Berichte `out/bericht-pizza.md`, `out/bericht-feuerwehr.md`, je 16 Runden; „Beide spielen gut“): Pizza-Roller 5,7 min, Feuerwehr 7,3 min (Eiswagen 7,4, Müllwagen 5,8, Limousine 5,5). Familienpizza etwa alle 100 s, Löschschaum alle 70 s. Lehren: Mit 75 HP, schwachem Rammen und mehr Kontaktschaden hielt der Roller nur 3,5 min, mit ±70° Schussfeld traf der Schütze zu selten. Ein Schütze, der die Lauben ignoriert, holt rund 60 Feuer-Zwerge je Runde in den Pulk. Werte geschätzt, Menschen-Test steht aus.

**Bot-Abgleich Schützen-Wahl** (19.12.2026, je 16 Runden in allen fünf Biomen, Mittel „Beide spielen gut“ / „Solo mit automatischer Sorte“, vorher → nachher): Feuerwehr 7,2 / 6,0 → 7,0 / 6,9 min, Traktor 8,4 / 7,0 → 7,7 / 7,5 min (Eiswagen zum Vergleich 7,2 / 6,8). Solo-Feuerwehr gewinnt, weil die alte Automatik nur halb so ergiebig pumpte und die Pumpe jetzt für alle gleich läuft. Der Traktor zu zweit verliert etwas von seinem Vorsprung, weil Wolke und Ballen den Korb ganz leeren. Der Bot-Schütze wechselt die Düse sehr oft (rund 500-mal je Runde) und wirft je Runde etwa 75 Wolken und 8 Ballen; Lieferungen holt fast nur Solo (gut 2 je Runde), weil der Bot-Fahrer keine Gärtner ansteuert. Ob die Wahl Menschen Spaß macht, zeigt erst der Duo-Test.

Tests: `--pizza-test --wagen=pizza` (Schussfeld rechts, Ofen im HUD, heiße Lieferung, Familienpizza), `--feuerwehr-test --wagen=feuerwehr` (Schussfeld, Druck, Düsenwechsel im HUD, Druckstoß, Laube löschen, Löschschaum); mit Grafik und `--capture=<Ordner>` Bilder.

### Fahrschulwagen und Fuhrpark (08.12.2026, Plan 6.9)

Siebter Wagen, `--wagen=fahrschule` (Protokoll Version 23). Im Menü erst nach dem Kauf in der Firmenzentrale wählbar.

**Fuhrpark** (Firmenzentrale, `core/Run/Fleet.cs`): Eiswagen von Anfang an, Müllwagen 150, Traktor 200, Limousine 250, Fahrschulwagen 350 Trinkgeld. Der Eintrag „Wagen“ auf der Schicht-Seite springt nur zwischen gekauften Wagen und nennt die gesperrten mit Preis. Gespeichert in `user://profil.cfg` (`wagen_<kurzname>=1`). `--wagen=` auf der Kommandozeile umgeht die Sperre (Tests, Bots).

**Fahrschulwagen** (`DriveTuning.DrivingSchool`, `fahrschule_tuning.tres`, Code `core/Combat/CombatWorld.DrivingSchool.cs`):

- Fahrwerte brav und präzise: 15,5 m/s, Bremse 36, Haftung 24, volle Lenkung ab 6 m/s, 95 HP, 10 % weniger Sprit.
- **Doppelpedal:** Der Schütze bremst mit seiner Drift-Taste (A/LB bzw. Leertaste/Shift) mit; der Wagen hält an, fährt aber nicht rückwärts. Solo aus.
- **Rollentausch** alle 6 statt 12 s („Der Lehrer greift ein“).
- **Fahrlehrer-Ansagen** statt Eissorten und Kunden: Der Prüfungsbogen im HUD nennt die nächste Ansage (Links, Rechts, Stopp). Der Schütze hält das Schild mit E / Mausrad / Steuerkreuz hoch (sonst verfällt sie nach 8 s); über dem Wagen erscheint dann die Tafel (←, →, STOP). Der Fahrer hat 4 s. Befolgt: 2 Trinkgeld, 10 XP, 12 % Ladung, zählt für die Kette. Stopp mit Lehrerbremse zählt nicht. Solo hält die Automatik das Schild sofort hoch.
- **Schussfeld** vorn und rechts (±120° um vorn-rechts).
- **Pylonen-Parcours** (Sondertaste Y/Q): sieben Leitkegel quer zur Wurfrichtung, halten Gegner 14 s auf; umgefahrene Kegel fliegen als Geschoss weiter.
- Modell aus `tools/blockbench/fahrschule_modell.py` (weißer Kompaktwagen, blauer Streifen, Dachschild, Kelle des Fahrlehrers).

**Bot-Abgleich** (`--wagen=fahrschule`, `out/bericht-fahrschule.md`, 16 Runden, „Beide spielen gut“; Eiswagen im selben Stand): Fahrschulwagen 7,6 min, 1.286 Kills, 6.456 Punkte, 125 Trinkgeld; Eiswagen 7,4 min, 3.196 Kills, 12.532 Punkte, 189 Trinkgeld. Der Bot befolgt jede Ansage (rund 40 je Runde) und verliert dabei Zeit zum Rammen. Ohne Ansagen als Kette lagen die Punkte bei 1.850, deshalb zählt ein Prüfungspunkt wie ein Kunde. Werte geschätzt, Menschen-Test steht aus.

Test: `--fahrschule-test --wagen=fahrschule` (Werte, Fuhrpark-Kauf, Links/Stopp befolgt, Stopp mit Lehrerbremse zählt nicht, Doppelpedal hält an, sieben Kegel, umgefahrener Kegel fliegt); mit Grafik und `--capture=<Ordner>` Bilder.

### Onboarding im Hof (Phase 3: 3.12, 04.12.2026)

Jede Runde beginnt im Innenhof von Speedy Späti (GDD 11.3), ohne Text-Tutorial. Die Uhr steht, es kommen keine Gegner. Der Softeis-Werfer schießt trotzdem schon (zum Üben; Überhitzung gibt es seit 19.12.2026 nur mit dem Überdruck-Ventil); Automatik-Waffen, Kunden und Sprit laufen erst in der Arena (seit 05.12.2026, vorher tat ein Klick im Hof nichts). Unten im Bild steht die nächste offene Aufgabe mit den Tasten; **Enter** überspringt den Hof. Den Schalter trifft man mit einem geworfenen Fass oder indem man mit einem Fass an der Stoßstange (Haken gedrückt halten) daraufzufährt.

1. **Fahrer:** durch die Pappkarton-Barriere driften (gelbe Pfeile auf dem Asphalt, Schild mit der Drift-Taste). Einfach durchrammen zählt nicht.
2. **Schütze:** ein Fass mit dem Greifhaken packen und auf den roten Schalter neben dem Tor schleudern (roter Kreis am Boden). Gehen die Fässer aus, kommt Nachschub.
3. **Beide (seit 11.12.2026):** erste Bestellung. Rechts vor dem Tor wartet ein Kunde im gelben Kreis („Erste Bestellung!“) und will eine andere Sorte als die eingestellte: Fahrer in Wurfweite, Schütze wechselt die Sorte (E · Mausrad · Steuerkreuz) und trifft. Solo stellt sich die Sorte selbst ein, „Solo entspannt“ bedient ganz allein. Der Kunde wartet ewig und bringt nichts in die Wertung. Nur Eiswagen, Müllwagen und Limousine; Pizza, Feuerwehr, Traktor und Fahrschule haben drei Aufgaben.
4. **Beide:** wenn die Lampen davor grün sind, erscheint „Zusammen hupen!“. Beide drücken die Hupe innerhalb von 0,6 s (solo reicht eine).

Das Tor fährt hoch, wer hindurchfährt, steht am Start der Strandpromenade und die 15 Minuten laufen. Der Hof liegt außerhalb der Arena (`game/src/World/CourtyardBuilder.cs`), die Regeln stehen in `core/Run/Courtyard.cs` und laufen online mit (Protokoll Version 9). `--ohne-hof` startet direkt in der Arena.

**Einstieg über drei Schichten (11.12.2026, geändert 18.12.):** Runde 1 eines Profils ohne Tagesaufträge, Funk-Aufträge der Chefin, Kompromiss- und Sonderkarten (die Bimmel ist seit 18.12. schon dabei); Runde 2 bringt Tagesaufträge und Funk-Aufträge, Runde 3 die Karten. Banner nach dem Hof. Erfahrene (Schlusslieferung geschafft oder höhere Schicht) haben immer alles. Online gilt seit 18.12. die Stufe aus dem Profil des Hosts: Sie geht im Welcome und im Rundenablauf an den Gast (Protokoll 31), der Gast sieht dasselbe Banner. Zombiemeister und Duell haben alles. `--einstieg=N` erzwingt Stufe N, Test `--einstieg-test --einstieg=1` (prüft auch „Solo entspannt“), online `spieltests.sh netz-einstieg`.

**Solo entspannt (11.12.2026):** Standard für Einzelspieler. Du fährst nur (RT Gas, LT Bremse, A/LB Drift bzw. WASD, Leertaste), der Wagen zielt, feuert, wechselt Sorten und bedient Kunden selbst. RB · rechte Maustaste: Greifhaken, gezielt mit rechtem Stick bzw. Maus. Y · Q: Sonderwaffe (zündet auch selbst). Umschalten unter „Schicht fahren“ → „Solo-Steuerung“ (im Profil gespeichert); „Doppelsteuerung“ ist die alte Belegung mit Auto-Gas.

**Einsteiger-Tipps nach dem Hof (10.12.2026):** In der Arena erklärt je ein kurzer Tipp (Kasten oben mittig, 9 s) jede Mechanik in dem
Moment, in dem sie zum ersten Mal auftaucht: Rollen (gleich nach dem Tor, solo eigener Text), die Schützen-Aufgabe des Wagens (mit dem
ersten Kunden, spätestens nach 55 s; je Wagen eigener Text), Kette, bunte Mützen (Eiswagen zu zweit), Kartenwahl (zu zweit), Lieferstopp,
Sonderwaffe, schwerer Schaden, Tank, Greifhaken (ab 75 s), Bimmel (ab 90 s mit wartender Kundschaft), Boss, Schlusskunde und Rollentausch.
Höchstens einer gleichzeitig, 10 s Pause dazwischen; Kartenwahl, Lieferstopp, Boss und Schlusskunde kommen sofort. Jeder Tipp kommt einmal
je Profil (`tipps_gesehen`), der Wagen-Tipp einmal je Wagen. Einstellungen: **Einsteiger-Tipps an/aus**, Einschalten zeigt alle noch
einmal. Nicht im Zombiemeister; Testskripte nur mit `--tipps`. Code: `core/Run/ShiftHints.cs`, `game/src/Boot/Main.Hints.cs`, Texte
`HINT_*`. Test: `--tipps-test`.

**Eine große Meldung in der Mitte (19.12.2026, ChatGPT-Gutachten Punkt 6):** Banner und Einsteiger-Tipp teilen sich die Bildmitte, es
steht immer nur eins. Jede Meldung hat einen Rang: System (Pause, Neustart, Verbindung, Einstellungen) > Gefahr (Boss, Schlussbestellung,
Überstunden, Tausch-Anfrage, Rollenkarte) > Bestellung (Kunde, Lieferstopp, Schicht, Hof) > Hinweis (Stufe, Karte, Requisiten) > Tipp
(erster Auftritt eines Gegners, Einstieg). Gleicher oder höherer Rang ersetzt sofort, niedrigerer wartet (je Rang die neueste, höchstens
3 s, Tipps 8 s). Eine verdrängte Bestellung oder Gefahr mit mehr als 1 s Rest stellt sich wieder an. Der Einsteiger-Tipp-Kasten ist
ausgeblendet und hält seine Zeit an, solange ein Banner steht. Farbe von Schrift und Rand zeigt den Rang (Gefahr rot, Bestellung gold,
Tipp hellblau). Steht der Boss-Balken tiefer (Förderband), rückt das Banner darunter. Code: `core/Run/CenterMessages.cs`,
`PrototypeHud.Flash(text, sekunden, rang)`.

**Dachsprung für Zuschauer (19.12.2026, Gutachten Punkt 20):** Bei Anfrage, im Sprung und 1,6 s nach der Landung stehen über dem Wagen
zwei Marken in Spielerfarbe (S1 rot, S2 blau) mit Lenkrad bzw. Fadenkreuz; wer fragt, pulsiert. Im Sprung fliegen sie im Bogen
aneinander vorbei, das Symbol wechselt in der Mitte (`game/src/Vehicle/RoleMarkers.cs`). Nach der Landung zeigt die Rollenkarte 1,8 s
„Spieler 2 fährt / Spieler 1 schießt“ in Spielerfarben mit den Tasten der neuen Aufgabe je Gerät (online „Du fährst jetzt“, Tasten nur
fürs eigene Gerät). Die Tausch-Anfrage verschwindet mit der Bestätigung. „Solo entspannt“ heißt auch in der Sitzzeile so.

### Trinkgeld-Kette und Treffer-Gefühl (06.12.2026)

- **Kette** oben rechts unter der Eiskugel: Zahl mit Multiplikator, darunter der rosa Schmelzbalken. Kunden (bzw. die Schützen-Aufgabe des Wagens), Lieferstopps und Bosse verlängern sie. Drift-Turbos und Greifhaken-Würfe geben nur Punkte und kühlen eine laufende Kette 1,5 s nach; das Fenster ist dafür 20 s statt 10 s lang und schrumpft bis 10 s (seit 11.12.2026). Der erste Tagesauftrag ist immer ein Lieferauftrag. Treffer am Wagen lassen sie schneller schmelzen. Ab Kette 5 gibt es beim Reißen ein Banner.
- **Tagesaufträge der Chefin:** drei pro Runde, sagt die Chefin nach dem Hof an; Liste mit Fortschritt rechts unter der Wertung.
- **Endbildschirm:** Rang S bis D, Punkte, Sterne, beste Kette und der Platz in der Bestenliste (Solo und Duo getrennt, je Biom, `user://bestenliste.txt`; seit 08.12.2026, siehe unten).
- **Treffer-Gefühl:** Gegner platzen in Splitter, Kamerawackeln und Gamepad-Rütteln bei Ramm-Serien, Schaden, Explosionen und Bossen. Stärke in `Main.Feel.cs` und `KoopCameraRig` (Shake-Gruppe).

### Wagen als Unikat (07.12.2026)

- **Trophäen** wachsen während der Runde sichtbar an den Wagen, mit Banner „Neu am Wagen: …“: Gartenzwerg als Kühlerfigur (1.000 Gegner überfahren), Riesenwaffel aufs Dach (Kette 20), Krabbe an der Stoßstange (Boss besiegt), Trinkgeldglas auf der Theke (14 Kunden), Flammen-Aufkleber (20 Drift-Turbos), Möwenfeder-Wimpel (8 Greifhaken-Würfe). Jeder Tagesauftrag klebt einen goldenen Stern aufs Kabinendach. Seit 11.12.2026 sitzen Trophäen, Sterne und Schäden auf jedem Wagen an der passenden Stelle (`TruckDressing.FitToKind`, Maße aus den Blockbench-Modellen).
- **Schäden:** Dellen unter 70 % HP, Rauch aus der Motorhaube unter 45 %, lose Stoßstange mit Funken unter 20 %. Reparatur am Lieferstopp nimmt sie zurück.
- Der Endbildschirm zeigt die Zeile „Am Wagen: …“. Code: `ShiftScore.Trophies` (Kern, läuft online mit), `game/src/Vehicle/TruckDressing.cs` (Anzeige).
- Bilder: `xvfb-run godot --path game --rendering-driver opengl3 -- --wagen-bilder=ordner --ohne-hof` (Wagen neu, geschmückt, beschädigt, Schlusskunde).

### Bimmel und Chefin (07.12.2026, Spielgefühl Maßnahme 5)

- **Bimmel (H bzw. X):** Die Hupe spielt die Eiswagen-Melodie, eine hellblaue Welle zeigt den Umkreis (50 m). Wartende Kunden darin bekommen Geduld zurück und laufen zum Wagen, Noten über dem Kopf markieren Bimmel-Kunden (+1 Trinkgeld, +50 Punkte × Kette). Fehlt Kundschaft, kommt gleich ein Kunde in die Nähe. Gegner im Umkreis werden 6 s lang 25 % schneller. Danach 20 s Pause; die Zeile über dem Funk zeigt „Bimmel bereit“, „Bimmel spielt“ oder die Sekunden bis bereit. Im Hof und während der Kartenwahl bimmelt nichts; die Doppel-Hupe für Sonderkarten bleibt gleich.
- **Chefin:** kommentiert Kette, Tagesaufträge, Trophäen, Bosse, Bimmel, verlorene Kunden und den Schlusskunden, plaudert bei Funkstille. Bei der Anfahrt auf Lieferstopp oder Schlusskunde (40 m), in der Zone und während einer Bosswarnung schweigt sie und hält neue Aufträge zurück (11.12.2026). Textfarbe nach Stimmung (grün-gelb Lob, rot Ärger), dazu ein Platzhalter-Geplapper statt Stimme.
- Endbildschirm: Zeile „Bimmel: N× geläutet · M Bimmel-Kunden“.
- Bilder: `xvfb-run godot --path game --rendering-driver opengl3 -- --bimmel-bilder=ordner --ohne-hof`.
- Bot-Simulation ohne Bimmel zum Vergleich: `dotnet run -c Release -- --runs=24 --ohne-bimmel`.

### Firmenzentrale, erste Stufe (07.12.2026, Plan 5.5)

- Am Rundenende zeigt der Endbildschirm „Trinkgeld der Runde +X · Konto Y“; das Trinkgeld bleibt über Runden erhalten (`user://profil.cfg`, Abschnitt `firmenzentrale`). Testläufe (`--smoke-test` usw.) schreiben nichts.
- Hauptmenü → „Firmenzentrale“: Kopfzeile mit Konto, Runden zu zweit/solo, Lieferstopps, Schlussbestellungen, Trophäen-Vitrine. Darunter die Werkstatt: Stoßstange (+10 HP), Motor (−10 % Sprit), Kühltruhe (Kette +1 s), Magnet (+20 % Sammelradius), je 3 Stufen für 50/120/250 Trinkgeld. Enter/A kauft, Esc/B zurück. Den Müllwagen gibt es geschenkt, sobald der erste Schlusskunde beliefert ist (11.12.2026).
- Code: `core/Run/Workshop.cs` (`MetaProfile`, Tests `WorkshopTests`), `game/src/Boot/Main.Meta.cs`, `game/src/Run/ProfileStore.cs`. Bot-Simulation: `--werkstatt=N` setzt alle Verbesserungen auf Stufe N, der Bericht zeigt Trinkgeld je Runde.
- Zweite Stufe: Firmenzentrale → „Kartenpool“ listet alle Karten außer Evolutionen, gesperrte oben. Enter/A schaltet eine gesperrte Karte für 80 Trinkgeld frei, nimmt eine freie Karte heraus (Sperrliste, höchstens 3) oder legt sie zurück. Testläufe ziehen immer aus dem vollen Pool.
- Biom-Eintrag im Hauptmenü wechselt nur zwischen offenen Biomen; der Campingplatz öffnet nach 3 Lieferstopps. `--biom=camping` auf der Kommandozeile geht immer.
- „Duo-Statistik als Bild speichern“ zeichnet die Karte (`game/src/UI/DuoCard.cs`) und öffnet den Ordner `user://bilder/`. Ohne Fenster (headless) meldet der Eintrag, dass es nicht ging. Gezählt wird nur in Runden zu zweit: Fahrzeit je Spieler, Wracks (gemeinsam gezählt; wer am Steuer saß, steht nur noch im Profil), Rollentausche. Code `core/Run/HeadOffice.cs`, Tests `HeadOfficeTests`. Bot-Simulation: `--startpool` spielt ohne die gesperrten Karten.

### Quallen-Pfütze und Klammer-Krake (07.12.2026, GDD 10.1)

- **Quallen-Pfütze** (ab 2:00 am Strand, als Paar): kriecht flach in die Fahrspur, nicht rammbar. Überfahren lässt sie platzen: 3 HP, 2,5 s glitschige Lenkung, Glibberlache für 12 s (rutscht auch, bremst Zwerge). Im Dachsprung fliegt man drüber. Der Bot-Fahrer umfährt sie.
- **Klammer-Krake** (ab 4:00 am Strand, ab 2:30 am Campingplatz und dort öfter): springt aus 8 m auf den Wagen und saugt sich fest. Jede Krake nimmt 18 % Höchsttempo (bis 50 %), 2 HP je Sekunde. Abschütteln: 0,7 s am Stück driften, Dachsprung oder Turbo. Der Greifhaken nimmt sie ab, das Softeis trifft sie am Wagen. Rückmeldung „Abgeschüttelt!“.
- Fahrmodell: `ArcadeDriveModel.ExternalGripMultiplier` (Glibber), Tempo über `ExternalSpeedMultiplier` (Kraken). Netz: Protokoll 18 (Rutschen als Bit im Snapshot; Kraken am Wagen liest der Gast aus der Gegnerliste).
- Bot-Simulation (16 Runden, gegen main vom 07.12.): Strand Duo 6,4–7,1 statt 7,1 min, Solo automatisch 6,7 statt 6,3 min; Camping Duo 7,4–8,0 statt 7,8 min. Je Runde 4 bis 7 Quallen überfahren (11 bis 16 s rutschend). Kraken erwischen den Bot selten (gute Bot-Schützen treffen sie vorher, der Bot-Fahrer driftet ständig), Kraken-Werte nach dem Menschen-Test justieren.

### Rennmodus „Großer Preis“ (07.12.2026, GDD 12.2)

Hauptmenü → „Rennen“. Hoch/Runter wählt die Zeile (Modus, Besetzung, Strecke, Wagen, Wagen 2, Start), Links/Rechts ändert sie, Enter/A startet, Esc/B geht zurück. 3 Runden, 6 Wagen. Abkürzungen beginnen an Lücken in der Bande mit grün-weißem Pfeilschild (Gasse: rot, nur Roller und Mäher).

- **Besetzung (30.12.2026):** allein; zu zweit in einem Wagen (Spieler 1 fährt mit Stick, Trigger, Drift A, Hupe X; Spieler 2 zielt mit Stick oder Maus, schießt mit RT bzw. Linksklick, wirft Karten mit RB bzw. E, nach hinten mit Rechtsklick, Sonderwaffe Y/Q); zu zweit in zwei Wagen am geteilten Bildschirm (braucht zwei Eingabegeräte); online in einem oder zwei Wagen (Steam, sonst LAN; der Gast tritt wie im Koop über „Online zu zweit“ bei). Allein und in zwei Wagen: W/S/A/D, Drift Leertaste, Karte E oder Linksklick (Rechtsklick wirft nach hinten), Sonderwaffe Q, Hupe H; am Gamepad Karte RB.
- **Modus:** Einzelrennen oder Großer Preis (alle sechs Strecken, Punkte 10/8/6/4/2/1). Trinkgeld und Bestzeiten siehe GDD 12.2.
- Esc/Start pausiert (online läuft das Rennen weiter). Gas genau beim „LOS!“ gibt den Kaltstart-Turbo.
- **Netz (Protokoll 36):** Der Host rechnet das Rennen, der Gast rechnet seinen eigenen Wagen voraus und gleicht jeden Zustand mit den noch unbestätigten Eingaben ab (`RaceMain.Net.cs`, `core/Race/RaceSimulation.Net.cs`). Im Test mit 80 ms Verzögerung liegt der mittlere Fehler bei 4 cm.
- **Aufbau der Godot-Seite:** `RaceMain` (Ablauf, `.Events`, `.Net`, `.Testing`, `.Texte`), `RaceView` (Kamera, Anzeige und Geräte je Wagen), `RaceHud`, `RaceSelect`, `RaceResults`, `RaceTrackView` (Strecke; Muster und Horizont in `.Surface`).

**Höhe und Streckendinge (10.12.):** Alle Strecken haben Hügel, Kuppen, Rampen (Sprung), Brücken und Tunnel. In der Luft lenkt man nur wenig; Drift in der Luft macht einen Trick, nach der Landung gibt es einen kurzen Trick-Turbo. Bergauf bremst, bergab schiebt. Dazu je Biom: Flummis/Hüpfburgen/Torten (stoßen seitlich weg), Geysire (blubbern kurz vorher, werfen hoch), Schwenkarme (Kran, Schranke, Sprenger; drehen den Wagen weg) und die Zugbrücke im Hafen (öffnet im Takt; wer zu langsam ist, landet im Wasser und wird hinter der Brücke abgesetzt). Der Freizeitpark ist eine Acht: die Strecke kreuzt sich selbst auf einer Brücke. Logik in `core/Race/RaceTrack.Height.cs` und `RaceSimulation.Air.cs`, Tests `RaceHeightTests`.

Testläufe: `godot --headless --path game -- --renn-test` fährt ein ganzes Rennen mit Autopilot (optional `--wagen=0..5`, `--strecke=Camping|Allotment|Harbour|ThemePark|WeddingAvenue`, `--zu-zweit` für zwei in einem Wagen, `--zwei-wagen`, `--grosser-preis` für zwei Rennen hintereinander), `-- --renn-bilder=ordner` speichert Bilder von Auswahl, Rennen, Streckendingen, Übersicht, Pause und Ergebnis (braucht ein Fenster, nimmt dieselben Schalter). Spieltests: `renn`, `renn-koop`, `renn-split`, `netz-renn`, `netz-renn-koop`. Logik und Werte: `core/Race/` (Strecken in `RaceTracks.Biomes.cs`, Abkürzungen in `TrackShortcut.cs`), Tests `RaceTests`, `RaceTrackTests`.

### Zombiemeister (07.12.2026, GDD 12.1)

Hauptmenü → „Zombiemeister“. Gerät 1 fährt mit der Solo-Doppelsteuerung (Sorte automatisch), Gerät 2 ist der Meister; der Run startet ohne Hof direkt in der Arena. Der Meister hat ein Budget (Start 40, +1,5/s, wächst um 0,004/s je Sekunde Rundenzeit, höchstens 260) und kauft: Zwergentrupp 18, Eimer-Zwerge 26 (ab 1:00), Möwenschwarm 30 (ab 1:30), Ölfleck 16, Gartenschlauch-Sperre 24 (ab 2:00), Böller-Trupp 34, Strandkrabben 38 (ab 2:30), Elite-Zwerge 40 (ab 3:00), Ordnungsamt 60 (ab 4:00), Boss 220 (ab 6:00, der zweite ab 12:00). Er setzt alles 12–34 m vom Wagen entfernt. Bedienung des Meisters: Maus zeigt bzw. linker Stick schiebt den Zeiger, Linksklick/RT kauft, E/Mausrad/Steuerkreuz blättert vor, Tab/B zurück, Q/Y wechselt die Mützenfarbe der Trupps. Der normale Gegnerstrom läuft mit 35 %, der Boss kommt nur, wenn der Meister ihn kauft. Ölfleck: Wagen rutscht (Haftung 30 %, brennt wie Öl). Gartenschlauch: sechs Wasserflächen quer zur Fahrt, Wagen nur halb so schnell. Nach der Runde tauscht Start die Seiten; nach Runde 2 gewinnt, wer als Fahrer länger durchhielt (beide durch: Schicht-Punkte). Mit nur einem Gerät spielt ein Computer-Meister. **Seit 30.12.2026:** Katalogleiste unten mit Symbolen, Preisen und Zeiten; Anpeitschen 32 (ab 2:00, alle Gegner 6 s lang 40 % schneller, danach 25 s Pause); je HP Schaden am Wagen 0,5 Budget. Online sieht der Meister die Arena von oben, am gemeinsamen Bildschirm bleibt sein Zeiger im Bild. **Online:** im Menü unter Zombiemeister „Online über Steam hosten“ oder „Im LAN hosten“ (F9/F10 gehen weiterhin); der Gast tritt bei und übernimmt den Modus aus dem Welcome. Runde 1 fährt der Host und der Gast ist Meister, Runde 2 (Neustart) umgekehrt. Der Host rechnet alles, der Gast sieht Zeiger, Budget und Auswahl aus dem Snapshot. Test: `netz-zm` (zwei Prozesse). Musik: eigene Stücke `zm_meister_planung` (Stufe 1–2) und `zm_meister_angriff` (Stufe 3, Boss), Rückfall auf die Biom-Musik, solange sie fehlen.

Test: `godot --headless --path game -- --zombiemeister-test` (Kauf, Zeiger, Ölfleck, Wrack, Seitentausch; mit Fenster `--capture=ordner`). Logik: `core/Run/ZombieMaster.cs`, `core/Combat/CombatWorld.Master.cs`, Tests `ZombieMasterTests`.

### Duell 1:1 und 2:2 (07.12.2026, GDD 12.1)

Hauptmenü → „Duell“. Auswahl mit Hoch/Runter und Links/Rechts: Format 1:1 oder 2:2, Gegner Mensch oder Computer, Wagen je Team (alle sieben, Links/Rechts blättert). Arena ist ein Strandparkplatz (124 × 124 m) mit Strandkörben als Hindernissen. 1:1: Gerät 1 = Team Rosa, Gerät 2 = Team Blau, jeder mit Solo-Steuerung (Gamepad: Auto-Gas, LT bremst, RT feuert, LB Drift). 2:2: Geräte 1/2 fahren und schießen für Team Rosa, 3/4 für Team Blau; fehlende Plätze übernimmt der Computer (mit zwei Geräten also Koop-Paar gegen Computer-Team). Wrack gewinnt sofort, sonst nach 4 Minuten die Punkte: Zwerg 1, Kunde mit richtiger Sorte 10, Lieferzone 40 (6 s allein drin; stehen beide drin, ist sie blockiert), Rammstoß 3, je 2 HP Schaden am Gegner 1, geklauter Sprit 5. Sabotage: Ölspur (Q/Y, alle 10 s, Gegner rutscht), Lockvogel-Bimmel (H/X, alle 18 s, Zwerge im Umkreis von 24 m laufen 8 s zum Gegner), Greifhaken (Rechtsklick/RB, auf den Gegner gezielt klaut er 20 % Sprit, sonst holt er einen Kanister). Leerer Tank = halbes Tempo. **Sonderwaffe (10.12.2026):** jeder Wagen hat seine aus der Schicht (F/B), sie lädt über die eigenen Punkte (130 = voll, Start 40 %): Eiskugel friert ein, Pressladung und Heuballen rollen und stoßen weg, Familienpizza prallt ab und räumt Zwerge, Löschschaum schiebt und lässt rutschen, Brautstrauß lockt die Zwerge zum Gegner und bremst ihn, Leitkegel hinter dem Wagen bremsen. Wagen-HP im Duell gleicht `DuelSimulation.DuelHpAdjust` aus (Bot-Siegquoten 43–57 %, Bericht `docs/review/BOT-TESTS-2026-12-10.md`). Musik: `duell_lobby`, `duell_kampf`, `duell_schlussminute`, `duell_sieg` (Rückfall Strand). **Online (10.12.2026):** Die Gegner-Zeile auf „online“ stellen; der Gastgeber wählt Format und beide Wagen und wartet (die Wahl steht dann fest), der Gast tritt über „Online“ im Hauptmenü bei (Team Blau). Im 1:1 steuert an jedem Rechner einer seinen Wagen allein. Im 2:2 sitzt an jedem Rechner ein Team: Gerät 1 fährt, Gerät 2 schießt; fehlt das zweite Gerät, schießt dort der Computer (mit automatischem Sortenwechsel). Der Gast schickt Fahrer und Schütze als ein Paket, der Gastgeber rechnet, der Gast bekommt 30 Zustände pro Sekunde; Pause gibt es online nicht, Esc verlässt die Sitzung. Protokoll 28 (Format im Zusatzwert des Welcome). Tests: `bash tools/spieltests.sh netz-duell netz-duell-2v2`.

Tests: `--duell-test` (Bot gegen Bot, ganzes Duell; mit `--texte` danach alle Ansichten in sieben Sprachen), `--duell-test --zwei-gegen-zwei --wagen=limo --wagen-b=fahrschule`, Bilder `--duell-bilder=ordner` (Fenster). Bot-Simulation: `dotnet run -c Release -- --modus=duell --runs=24` in `tools/Simulation` (Bericht `out/bericht-duell.md`). Logik: `core/Duel/`, Tests `DuelTests`.

### Rückmeldungen aus der Testrunde (07.12.2026)

- **Mutanten-Möwe als Feind erkennbar:** rot getönt statt strandweiß, 35 % größer, roter Zielkreis am Boden unter jeder fliegenden Möwe (im Sturzflug größer und kräftiger, Modell blinkt rot), schrilles Kreischen beim Herabstoßen (`gull_screech.wav`). Code `CombatRenderer.RenderGullMarks`, Ton in `Main.Feel`.
- **Heil-Extras:** Werkzeugkasten als Abwurf (weiß-grün blinkend, +20 % HP). Chance je Kill 0,3 %, zähe Gegner 15 %, unter 35 % HP viermal so oft, aber höchstens einer pro Minute (bei wenig HP alle 30 s); jeder Boss lässt einen fallen. Bot-Simulation (16 Runden): „Beide spielen gut“ hält 7,4 statt 6,2 min, 2 von 16 überleben statt 0. Neue Sonderkarte **Pannendienst** (beide hupen: sofort +50 % HP, 2 s unverwundbar). Code `CombatWorld.RepairKitChance`, `SpecialSlot` (`SpecialEffect.PitCrew`), Protokoll 21.
- **Gegner-Codex** (Firmenzentrale → Gegner-Codex, auch in der Pause): alle 13 Gegner mit drehender Modellvorschau. Unbekannte sind ein Schattenriss mit „???“; der erste Auftritt im Spiel trägt sie ein (Profil `codex_gesehen`). Bekannte zeigen Gegenmittel, Werte und Biome.
- **Einsatz-Briefing:** Nach „Einzelspieler“ bzw. „Zu zweit“ kommt vor dem Hof das Briefing: kurzer Auftrag des Bioms, alle Gegner des Bioms in Auftrittsreihenfolge („ab 1:30“, Boss, Inspektor nach verpasstem Stopp), neue mit „NEU“, Vorschau und Gegenmittel je Gegner. „Schicht starten!“ beginnt. Daten aus den Spawn-Plänen (`core/Combat/Bestiary.cs`), damit Briefing und Spiel übereinstimmen.
- **Menü gegliedert:** Hauptseite nur noch Schicht fahren, Weitere Spielmodi, Firmenzentrale, Einstellungen, Beenden. Darunter: Schicht fahren (Einzelspieler, zu zweit, online, Wagen, Biom, seit 10.12. auch Schicht), Spielmodi (Rennen, Zombiemeister, Duell), Einstellungen (Sprache, Retro-Look, Musik, Effekte, Steuerung). Zurück (Esc/B) führt immer auf den Eintrag, von dem man kam.
- **Hilfe:** `F1` öffnet die Pause auf der Seite Steuerung (je Rolle ein Eintrag: Fahrer, Schütze, beide, Spiel). Esc/Start öffnet jetzt ein Pausenmenü (Weiterspielen, Steuerung, Gegner-Codex, Neustart, Hauptmenü). Die Kamera liegt dafür auf `C` statt `F1`. Unten im Bild steht nur noch der Hinweis auf Pause und Hilfe.

Tests: `--menue-test` (alle Seiten, Codex, Briefing, Hilfe, Pause), Bilder `--menue-bilder=ordner` (Fenster). Kern: `CodexAndRepairTests`.

### Finalboss „Der Kunde“ (10.12.2026, Plan 7.2, GDD 10.3)

- **Wo:** nur im Vulkan-Freizeitpark, als Schlussbestellung. Ab 14:00 ruft der Kunde wie gewohnt (Pfeil, Zone); sobald der Wagen die Zone erreicht, schlägt der Kunde 16 m dahinter auf. Ankommen reicht, Halten entfällt. Die Runde endet, wenn er satt ist (HP = Hunger, 12.000), mit dem Wrack oder nach 240 s Geduld („nicht ausgeliefert“). Gewertet wird die Ankunftszeit, die Nachspielzeit läuft im Kampf nicht weiter; satt gibt es 30 + 50 Trinkgeld. Vulki kann zur selben Zeit noch leben, die Boss-Leiste zeigt dann den Kunden.
- **Verfolgung (12 s):** rennt dem Wagen hinterher (9,5 m/s, als König 11,4) und grapscht mit Zielkreis vor sich (18 Schaden, Dachsprung weicht aus). Er will eine Sorte (Kugel über dem Kopf, Notiz in der Boss-Leiste, wechselt alle 9 s, als König 6 s): beim Eiswagen zählt die Wunschsorte doppelt, die falsche halb. Greifhaken = Schnürsenkel zusammengebunden, er stolpert 3 s (doppelter Schaden, rammbar).
- **Reklamation (8 s):** bleibt stehen, Arme verschränkt (Schaden ×0,25), wirft Retouren (Reihen von Zielkreisen quer zur Fahrt) und schickt einen Beschwerde-Trupp aus vier Spuckern (König: sechs, dazu ein Wutanfall mit Schockwelle). Bimmel (Eiswagen) oder Hupe (andere Wagen, 12 s Pause) in 50 m, oder ein Treffer mit der Sonderwaffe, beenden die Reklamation: Er schlingt 4,5 s mit offenem Mund (Schaden ×2).
- **Code:** `core/Combat/CombatWorld.Customer.cs`, `RunDirector` (FinalPhase.Boss, `CustomerBoss`, `SatisfyCustomer`), `game/src/Boot/Main.Customer.cs`, Darstellung in `CombatRenderer.Bosses.cs` (Arme, Unterkiefer, Krone als König, Wunschkugel). Modell `tools/blockbench/boss_modelle.py` (`boss_kunde*`). Protokoll 26 (seit Zombiemeister/Duell online 27).
- **Tests:** `CustomerBossTests` (Kern), Spieltest `ende-finalboss` (`--ende-test --ende-kunde --biom=vulkan`), `--boss-test` zeigt ihn als sechsten Boss. Bot-Simulation mit `--biom=vulkan --unverwundbar` meldet Kampfdauer, Schmollen, Schlingen; `--ohne-finalboss` zum Vergleich.
- **Bot-Werte (12 Läufe, unverwundbar):** Duo Ø 39 s (11–99 s), Solo mit Auto-Sorte Ø 85 s, Schütze ohne Sorten Ø 93 s, Solo mit Handwahl Ø 130 s (3 von 12 nicht satt). Ohne Unverwundbarkeit erreicht kein Bot Minute 14 im Vulkan. Werte geschätzt, mit Menschen justieren.

### Replay-Taste und Streamer-Modus (08.12.2026, Plan 5.8)

- **Replay-Taste:** `R` oder die Teilen-/Aufnahme-Taste am Gamepad (Xbox Series „Teilen“, PS5 Mikrofon, Switch Pro Aufnahme) speichert die letzten 15 Sekunden als zwei Clips: `…_hoch` (9:16, der Ausschnitt folgt dem Wagen ruhig) und `…_quer` (16:9 wie im Spiel). Ordner: `Videos/Zwei am Steuer`, sonst `user://clips`. Oben rechts steht, wenn er fertig ist. Mit FFmpeg (im PATH, neben der EXE oder per Umgebungsvariable `ZAS_FFMPEG`) werden es MP4 in 1080 × 1920 und 1920 × 1080, sonst AVI-Dateien (Motion-JPEG mit Ton, 608 × 1080 und 960 × 540; VLC und DaVinci Resolve lesen sie). Aufgenommen wird das Fensterbild mit HUD (intern 960 × 540), 30 Bilder je Sekunde, JPEG auf einem eigenen Thread, Ton vom Master-Bus; in Menüs und der Pause steht die Aufnahme. Läuft in allen Modi (Kampagne, Rennen, Duell, Hof). Einstellungen → „Replay-Taste: an/aus“.
- **Streamer-Modus:** Einstellungen → „Streamer-Modus: an/aus“. Blendet IP-Adressen (auch mit Port, IPv6) und die Steam-Namen von Mitspielern in Status, Banner und Netzanzeige aus. Schreibt einmal je Sekunde `zeit.txt`, `abschnitt.txt`, `kette.txt`, `punkte.txt` nach `user://stream/` (in OBS: Text-Quelle, „Aus Datei lesen“). Kein Konto, keine Verbindung nach außen. Twitch-Voting fehlt bewusst (braucht ein Twitch-Konto).
- **Grenzen:** Im Hochformat-Clip sind die HUD-Texte am Rand abgeschnitten. Auf schwachen Rechnern kostet das Auslesen des Bilds etwas Bildrate; dann die Replay-Taste ausschalten.

Tests: `--replay-test` (künstliche Bilder und Ton, Taste R, beide Clips, AVI-Maße, Streamer-Modus, OBS-Datei), Beispiel-Clip mit echter Aufnahme `--replay-clip=ordner` (Fenster, in der Cloud `xvfb-run … --rendering-driver opengl3`). Kern: `ClipTests`.

### Sieben Sprachen, Schriften und Überlauf-Check (08.12.2026, Plan 5.9 und 5.10)

- **Sprachen:** Deutsch, Englisch und als KI-Entwurf Spanisch, Portugiesisch (Brasilien), Russisch, Japanisch, Chinesisch (vereinfacht). `Einstellungen → Sprache` bzw. `F8` schaltet der Reihe nach durch; beim ersten Start gilt die Systemsprache, sonst Englisch (`--lang=ja` erzwingt). Fehlt ein Text in einer Entwurfssprache, erscheint der englische.
- **Entwürfe** stehen in `game/locale/entwurf.csv`, getrennt von `texte.csv`. Spalte `_quelle` merkt sich den deutschen Text, aus dem übersetzt wurde (Fingerabdruck); ändert sich der, gilt die Übersetzung als veraltet. `_geprueft` nennt die Sprachen, die ein Muttersprachler abgenommen hat (Plan 5.11). Pflege mit `python3 tools/entwurf.py status | offen | einspielen | geprueft <sprache>`; `status` zählt auch die Wörter für die Prüfung (Stand 08.12.: rund 4.200 deutsche Wörter, also gut 20.000 für fünf Sprachen).
- **Schriften:** Noto Sans (Latein, Kyrillisch) und eine Teilmenge von Noto Sans CJK mit genau den Zeichen der Texte plus Kana (646 KB). Eine Datei reicht für Chinesisch und Japanisch, die japanischen Zeichenformen wählt Godot über die Sprache. Leicht fett gestellt (`assets/schriften/schrift.tres`), damit es wie die bisherige Standardschrift aussieht. Nach neuen Übersetzungen `tools/schriften.sh` bzw. `.ps1` laufen lassen.
- **Überlauf-Check `--texte-test`** (8 s, in `tools/spieltests`): öffnet je Sprache jede Menüseite und das HUD und prüft jeden sichtbaren Text (nicht abgeschnitten, nicht aus dem Bild, jedes Zeichen hat eine Schrift); dazu Platzproben für jede Karte der Kartenwahl, jeden Funkspruch und die langen Banner. Er fand gleich zu Beginn Fehler, die es auch auf Deutsch gab: Werkstatt- und Kartenpool-Einträge waren abgeschnitten, der Biom-Eintrag brauchte 1.800 px. Menüeinträge brechen jetzt um, der Biom-Eintrag nennt nur noch das nächste gesperrte Biom.
- **Rennen und Duell (10.12.2026):** `--renn-test --texte` und `--duell-test --texte` prüfen nach dem Testlauf jede Ansicht in allen Sprachen und machen Platzproben für Banner, Karten und Wagenwahl (`ModeTextSweep`). Sonderzeichen aus dem Code (▶ ✓ Pfeile) schneidet `tools/schriften.py` jetzt mit in die Schrift. Gerätenamen und Aufzählungen kommen aus `texte.csv` bzw. `Loc.List`.

### Schwierigkeitsstufen „Schichten“ (10.12.2026, Plan 7.3)

Hauptmenü → „Schicht fahren …“ → „Schicht: …“ schaltet mit Enter durch die offenen Stufen; rechts stehen alle Regeln der gewählten Stufe, die Zulage und wie die nächste öffnet. Jede Stufe behält die Regeln darunter (Code: `core/Run/Shifts.cs`, `game/src/Boot/Main.Difficulty.cs`, Nacht: `game/src/World/NightShade.cs`):

| Stufe | Name | neue Regel | Zulage |
|---|---|---|---|
| 0 | Frühschicht | keine (normales Spiel) | – |
| 1 | Spätschicht | 25 % mehr Gegner, Erfahrung je Gegner ×0,8 (zusammen gleich viel) | +15 % |
| 2 | Nachtschicht | dunkel, Scheinwerfer und Thekenlampe, heller Kreis um den Wagen; Minikarte zeigt Gegner (außer Bossen) nur bis 15 m | +30 % |
| 3 | Doppelschicht | Gegner und Bosse +30 % Lebenspunkte | +45 % |
| 4 | Wochenendschicht | Kunden warten 16 statt 25 s | +60 % |
| 5 | Feiertagsschicht | Wagen nimmt 25 % mehr Schaden, Lieferstopps reparieren 12,5 statt 25 % | +75 % |

- Freischalten: Schlussbestellung auf der höchsten offenen Stufe öffnet die nächste (Solo oder zu zweit, jedes Biom, höchstens eine Stufe pro Runde). Gespeichert in `user://profil.cfg` (`schicht_geschafft`, `schicht_wahl`).
- Zulage: Trinkgeld der Runde × (1 + 0,15 × Stufe), aufgerundet; der Endbildschirm nennt sie und eine neu geöffnete Schicht. Briefing und Ansage beim Verlassen des Hofs nennen die Schicht.
- Online gilt die Schicht des Gastgebers (Welcome, Protokoll Version 25). Zombiemeister und Demo laufen immer als Frühschicht (die Demo zeigt den Eintrag nicht), Rennen und Duell kennen keine Schichten.
- Bestenliste: Einträge merken sich die Schicht (Spalte 12 im Textformat, 13. Wert der Steam-Details); alte Einträge gelten als Frühschicht.

#### Schichtereignisse (19.12.2026, ChatGPT-Gutachten Punkt 27)

Ab der Spätschicht passiert in jeder Runde etwas, das Weg oder Aufgabe ändert, nicht nur Zahlen: Spät und Nacht ein Ereignis, Doppel und Wochenende zwei, Feiertag drei (nie dasselbe zweimal). Welche und wann, legt der Seed fest (gleich auf Host und Gast); die Startzeiten liegen um 1:35, 4:30, 8:20 und 12:15 (±15 s, vor den Lieferstopps und weg von den Bossen). Es läuft höchstens eins zugleich, das nächste wartet. Briefing („Heute auf dem Plan“ mit Uhrzeit) und Schicht-Erklärtext nennen sie, die Chefin funkt beim Start, über den Tagesaufträgen steht die Restzeit, beim Ende kommt ein Banner, der Endbildschirm zählt „x von y gut ausgegangen“. Code: `core/Run/ShiftEvents.cs`, `core/Combat/CombatWorld.ShiftEvents.cs`, `game/src/Boot/Main.ShiftEvents.cs`.

| Ereignis | Was passiert | Werte |
|---|---|---|
| Baustelle | Sieben rot-weiße Baken (Warnleuchten blinken, auf der Minikarte orange) quer auf dem Weg zum offenen Lieferstopp bzw. Schlusskunden, sonst voraus. Darin fährt der Wagen 30 % Tempo. Zieht nach 30 s um, insgesamt 90 s. | 28–40 m voraus, 24 m breit |
| VIP-Kunde | Großer Kunde mit goldenem Schild „VIP ×3“ (goldener Ring auf der Minikarte) will drei Gänge in wechselnden Sorten. Jeder Gang zählt als Kunde (Kette, Trinkgeld) und gibt 12 s Geduld zurück; der letzte bringt +20 Trinkgeld. Geht er leer aus, zählt er als verpasster Kunde. | Geduld 40 s (Wochenende ×0,65) |
| Feierabendwelle | 40 s lang kommen Kunden alle 2,5–4 s einzeln, bis zu vier warten gleichzeitig, Geduld höchstens 18 s, +2 Trinkgeld je Kunde. | |
| Kühlungsdefekt | Die Kette schmilzt doppelt so schnell, der Softeis-Werfer kühlt nur mit 60 %. 25–40 m entfernt liegt ein Werkzeugkasten; jeder aufgesammelte Werkzeugkasten repariert sofort. Sonst vorbei nach 60 s. | |

Fahrschulwagen (keine Kunden): nur Baustelle und Kühlungsdefekt. Zombiemeister, Demo, Rennen und Duell: keine Ereignisse (dort gibt es keine Schicht). Online: Protokoll 32 (laufendes Ereignis und VIP-Gänge im Snapshot). Test: `--schicht-test --schicht=5` löst eine Baustelle aus; Bot-Vergleich mit `--ohne-ereignisse`.

Nicht gebaut: **Abschleppauftrag** mit Anhänger (aus dem Gutachten). Braucht ein zweites Physik-Gelenk im Jolt-Fahrzeug und ein Gefühl fürs Fahren, das sich nur am echten Spiel prüfen lässt; Kandidat für später.
- Testen: `--schicht=N` überschreibt die Wahl (auch ohne Freischaltung), `--schicht-test --schicht=5`. Bilder der Nacht: `xvfb-run godot --path game --rendering-driver opengl3 -- --schicht-test --schicht=5 --capture=ordner`.

Bot-Messung (48 Runden je Stufe, Werkstatt Stufe 3, Strand, Eiswagen; die Nacht merken Bots nicht, sie läuft wie die Spätschicht), Überlebenszeit und Trinkgeld je Runde mit Zulage:

| Stufe | zu zweit (gut) | Solo (Sorte automatisch) | Trinkgeld zu zweit / solo |
|---|---|---|---|
| 0 Früh | 9,0 min, 11/48 durch | 7,9 min, 5/48 | 236 / 202 |
| 1 Spät | 7,9 min, 5/48 | 6,9 min, 2/48 | 238 / 204 |
| 2 Nacht | wie Spät | wie Spät | 269 / 231 |
| 3 Doppel | 6,9 min, 3/48 | 5,8 min, 0/48 | 254 / 206 |
| 4 Wochenende | 6,6 min, 3/48 | 6,0 min, 0/48 | 262 / 233 |
| 5 Feiertag | 5,5 min, 1/48 | 4,6 min, 0/48 | 239 / 193 |

Ohne den Erfahrungs-Ausgleich hielten die Bots in der Spätschicht länger durch als in der Frühschicht (8,8 gegen 8,0 min), weil mehr Gegner schneller hochleveln. Die Wochenendschicht trifft vor allem das Trinkgeld aus Kunden, kaum die Überlebenszeit. Werte geschätzt, nach dem Menschen-Test nachstellen.

### Steam-Vorarbeit: Fotomodus, Build-Varianten, Demo-Ende (10.12.2026, Plan 3.23, 4.1, 4.10)

- **Fotomodus:** **P** friert das Spiel ein, blendet HUD, Kartenwahl und Zielmarke aus und gibt eine eigene Kamera. Pfeile, U/O, J/L, I/K und rechte Maustaste fliegen; 1–6 oder V wählt eine Kamerafahrt (frei, Kreisfahrt, Verfolger, Kran, Vorbeiflug, von oben); T lässt das Spiel weiterlaufen; Z Zeitlupe; F speichert ein Foto in 1920 × 1080 (`user://bilder/`); F1 Tastenhilfe; P/Esc zurück. Nur ohne Online-Partner. Alles Weitere: [steam/TRAILER.md](steam/TRAILER.md).
- **Build-Varianten:** Export-Presets „Windows/Linux Demo“ (Feature-Tag `demo`) und „Windows/Linux Friend's Pass“ (`friendspass`); zum Ausprobieren ohne Export `--variante=demo` bzw. `--variante=friendspass`. Die Demo fährt nur Strand und Eiswagen, das Menü zeigt keine weiteren Modi, keinen Wagen- und Biom-Wechsel und keinen Fuhrpark; Fortschritt geht ins selbe Profil wie die Vollversion. Der Friend's Pass zeigt nur „Online → beitreten“ und speichert nichts. Beide haben im Hauptmenü „Vollversion auf die Wunschliste“.
- **Demo-Ende:** Unter dem Endbericht stehen Wunschlisten-Hinweis und Tasten: Enter/X öffnet die Store-Seite (Steam-Overlay, sonst Browser; ohne App-ID nur ein Hinweis), B/LB speichert die Duo-Karte. Die Tasten zählen erst 1,5 s nach dem Ende.
- Tests: `--foto-test`, `--varianten-test` (mit `--variante=demo`, `--variante=friendspass` oder ohne), Kern: `ReleaseTests`. Screenshot-Serie: `--foto-bilder=ordner` (Fenster nötig).

### HUD und Karten gestaltet (10.12.2026)

- **Wagen-Tafel oben links** statt der Textzeilen: Herz mit Lebensbalken (ein Strich je 10 HP, Grün → Gelb → Rot, das Herz pocht unter 25 %), Kanister mit Tankbalken (blinkt bei „knapp“ und „RESERVE!“), Stern mit Stufe und XP-Balken, darunter Erledigt, Gegner auf dem Feld und Tempo, Dachsprung. Drift und Turbo erscheinen als goldene Marke daneben. Unter der Tafel: wer fährt (Lenkrad, Spielerfarbe) und wer schießt (Fadenkreuz), dann die genommenen Karten als Mini-Karten mit Symbol und Stufe.
- **Tafeln mit Symbolen** für Uhr, Etappe, Bestellung, Sonderwaffe (Symbol je Wagen), Trinkgeld-Kette (Münze), Schicht-Wertung (Pokal), Tagesaufträge, Bimmel (Glocke), Funk der Chefin (Funkgerät), Sondertext und Banner. Boss-Balken als Tafel mit Totenkopf.
- **Karten:** Rahmen und Kopfband in der Farbe der Kartenart (Kompromiss mit Warnstreifen, Sonderkarte mit Glitzer), Pixel-Symbol je Karte, Name und Text verkleinern sich bei langen Übersetzungen statt abgeschnitten zu werden, Stufen als Kästchen (das nächste umrandet). Spieler-Marken P1/P2 als farbige Pillen, gewählte Karte hebt sich, gestrichene Karte grau mit VETO-Stempel, Zeitbalken unter dem Titel.
- Technik-Zeile (Projektile, FPS, Rechenzeit, Kamerawinkel) nur noch in Entwickler-Builds.
- Code: `game/src/UI/HudStyle.cs` (Tafeln, Balken), `PixelIcons.cs` (Symbole als Zeichenraster, Vorschau `python3 tools/ui/pixel_icons.py bogen.png`), `VehicleGauges.cs`, `CardLook.cs` (CardFace). Bilder: `xvfb-run godot --path game --rendering-driver opengl3 -- --hud-bilder=ordner`.

### Greif-Poller, Strand-Start und Garten-Wahrzeichen (19.12.2026, Gutachten 18.12., Punkte 21, 25, 26)

- **Greif-Poller:** je Biom drei gelb-schwarz geringelte Poller mit Ring und gelbem Bodenkreis an Kurven und Einmündungen (`core/World/HookPosts.cs`, Bau `game/src/World/ArenaBuilder.HookPosts.cs`). Schwer, also Greifhaken-Anker; im Kreis von 2,6 m entsteht kein anderes Prop und kein Abwurf. Minikarte: gelbe Punkte.
- **Strand-Start:** Nach dem Hof beginnt die Runde am Strand an der Wasserkante (`BeachLayout.ArenaStart`, 117/28) statt mitten im Sand: Meer rechts, Strandkiosk, Schirme und Liegen links, Rettungsstation voraus. Die anderen Biome starten weiter in der Mitte (`Biomes.ArenaStart`). Tests, die den Hof überspringen, starten wie bisher bei 0/0.
- **Garten-Wahrzeichen:** drei Parzellen an den Kreuzungen der Gartenwege (`GardenLayout.LandmarkParcels`): Riesenzwerg in der Alten Kolonie (7-facher Gartenzwerg, über alle Hecken sichtbar, Anker), Gartenparty bei den Laubenpiepern (Pavillons, Lichterkette, Luftballons, Grill mit Gasflaschen) und verwilderter Rasen bei den Gemüsebeeten (hohes Gras, Wildblumen, Badewanne, schiefe Laube). Bau `game/src/World/ArenaBuilder.GardenLandmarks.cs`, auf der Minikarte farbig.
- Bilder: `--bilder=ORDNER` zeigt jetzt auch die Greif-Poller (`greifpoller_1..3`) und im Garten die drei Wahrzeichen.

## Starten

Godot 4.7.2 .NET öffnen → `game/project.godot` → einmal **Build** → **F5**. Die Arena wird beim Start aus Code
gebaut (`ArenaBuilder`, fester Seed), deshalb ist sie im Editor leer. Hauptszene ist `scenes/Game.tscn`; sie hängt den Run (`scenes/Main.tscn`) darunter und tauscht ihn beim Neustart aus. Beim Start erscheint das Hauptmenü.

**Eiswagen-Modell (05.12.2026):** Statt der Greybox fährt der Blockbench-Blockout (`game/assets/modelle/fahrzeug_eiswagen.glb`, Tüte als eigener Turm in `fahrzeug_eiswagen_tuete.glb`). Fehlen die Dateien, baut `VehicleController` wieder die Greybox.

## Geräte

| Angeschlossen | Spieler 1 | Spieler 2 |
| :--- | :--- | :--- |
| zwei Gamepads | Gamepad 1 | Gamepad 2 |
| ein Gamepad | Gamepad | Maus + Tastatur |
| kein Gamepad | Solo-Doppelsteuerung auf Maus + Tastatur | – |

Spieler 1 fährt zuerst. `F4` tauscht, welches Gerät Spieler 1 ist. `F2` schaltet die Solo-Doppelsteuerung (GDD 12) an und aus. Beide Einstellungen bleiben über einen Neustart erhalten. Wird ein Gamepad an- oder abgesteckt, pausiert das Spiel und zeigt die neue Zuordnung; Esc oder Start setzt fort. Tasten eines Gamepads, das keinem Spieler zugeordnet ist, wirken nicht.

## Steuerung

| | Gamepad | Maus + Tastatur |
| :--- | :--- | :--- |
| Lenken | linker Stick | A / D |
| Gas / Bremse (Fahrer) | RT / LT | W / S |
| Drift (Fahrer) | A oder LB halten und lenken | Leertaste oder Shift |
| Zielen (Schütze) | rechter Stick | Maus |
| Feuern (Softeis) / Greifhaken (Schütze) | RT / LT | linke / rechte Maustaste |
| Tausch anfragen / bestätigen | B | Tab |
| Hupe: Bimmel (lockt Kunden und Gegner), zu zweit gleichzeitig zündet sie die Sonderkarte | X | H |
| Eiskugel bzw. Sahne-Mörser (Schütze) | Y | Q |
| Kartenwahl: Karte / wählen / Veto | Stick links-rechts / A / Y | A, D / Leertaste / Q |

Solo mit Gamepad: Auto-Gas, LT bremst, LB driftet, rechter Stick zielt, RB Greifhaken, die Eissorte wechselt von selbst (Steuerkreuz wählt von Hand).

Waffelrad und Streuselkanone feuern automatisch.

Sonstige Tasten: `R` oder Teilen-/Aufnahme-Taste am Pad speichert die letzten 15 Sekunden als Clip; `F6` Stresstest mit 300 Gegnern und `F7` eine Minute vorspulen (wie `F3`/`F4` nur im Debug-Build oder mit Startparameter `--testtasten`), `F8` Deutsch/Englisch, `F9`–`F12` online (siehe oben), `F1` Hilfe (Steuerung), `C` Kamera schräg/steil, `F3` Fahrwerte aus der `.tres` neu laden (im Editor ändern, speichern,
im laufenden Spiel F3 drücken), Rücktaste oder Select: Neustart, im laufenden Run erst nach zweitem Druck innerhalb von 3 s (aus der Pause und nach Rundenende sofort); Esc oder Start: Pausenmenü mit Steuerung und Codex (nur lokal; online gibt es keine Pause, dort zeigt F1 die Steuerung im Banner; nach Rundenende startet Start neu). In der Pause führt M oder Y zurück ins Hauptmenü.

**Lesbarkeit im Kampf (11.12.2026, Gutachten-Punkte 10, 12, 13, 16, 22, 24):** Boss-Schwäche steht am Boss: pochendes Fadenkreuz, wo er gerade verwundbar ist (Krabbe am Rücken, Möwenkönig am Boden, Grillkönig mit offenem Deckel, Zwergenkönig ohne Garde, Krake aufgetaucht, Vulki erkaltet, Kunde beim Schlingen oder Stolpern), Schild bei Panzer, Schneeflocke bei Vulkis Glut, Bimmel beim schmollenden Kunden. Boss-Hinweise sind einzeilig. Die Chefin nennt die Tagesaufträge nicht mehr, sie stehen nur rechts. **Pings:** Steuerkreuz links „Hier lang“, unten „Achtung“, oben „Tanken“ (Tastatur 1, 2, 3): Symbol und Wort in der Spielerfarbe über dem Wagen, Marke mit Ring am Ziel (Schütze: Zielpunkt, Fahrer: 22 m voraus, „Tanken“: nächster Kanister) und auf der Minikarte, 4 s lang, 0,6 s Sperre je Spieler. Online schickt der Host jeden Ping als Ereignis (Protokoll 29). Hauptmenü im HUD-Stil: Tafel-Knöpfe mit Pixel-Symbolen, „Schicht fahren“ groß, „Weitere Spielmodi“ klein darunter. Bilder: `--lesbar-bilder=ordner` (mit `--wagen=limo` oder `--wagen=muell`).

**Hauptmenü (C-06, 05.12.2026):** Beim Start (lokal) erscheint ein kleines Menü vor dem Hof. Die erste Seite wählt die Spielart: Einzelspieler (Solo-Doppelsteuerung), zu zweit an einem Rechner, online zu zweit (zweite Seite: über Steam hosten, im LAN hosten oder beitreten, zurück). Dazu Sprache, Retro-Look, Beenden. Weitere Spielarten wie der Zombiemeister (GDD 12.1) kommen als eigene Einträge auf die erste Seite. Bedienung mit Maus, Pfeiltasten, Enter und Esc oder Steuerkreuz/Stick, A und B. Ein Neustart zeigt das Menü nicht wieder und lädt die Szene nicht mehr neu (die Hauptszene `Game` tauscht nur den Run aus); Solo, Geräte-Tausch, Sprache und Retro-Look bleiben über den Neustart erhalten. Tests, Benchmark und `--ohne-hof` überspringen das Menü.

## Was beim Anspielen (1.6) wichtig ist

Am besten zu zweit, 30–60 Minuten. Rückmeldung als Liste („zu träge“, „zu rutschig“ …), gern mit Zahlen aus der `.tres`.

1. **Geradeaus und Kurven:** Fühlt sich der Eiswagen „ausgewogen, etwas träge“ an? Werte: `MaxSpeed`, `Acceleration`, `TurnRate`, `Grip`.
2. **Drift:** Bricht das Heck kontrolliert aus, lässt sich der Drift mit Gegenlenken halten? Werte: `DriftGrip`, `MaxDriftAngle`, `DriftTurnMultiplier`, `DriftDrag`.
3. **Drift-Turbo:** Ist 1,5 s Driften gut erreichbar, fühlt sich der 2-s-Schub wie eine Belohnung an? Werte: `DriftChargeTime`, `TurboSpeedMultiplier`.
4. **Rammen:** Fliegen die Puppen befriedigend weg, im Drift breiter? Werte: `RamWidth`, `RamWidthDrifting`, `RamKnockback`.
5. **Kollision:** Zäune, Schirme, Mülleimer zersplittern; blaue Buden und Hecken bremsen, außer im Drift/Turbo; gelbe Poller und graue Felsen lassen dich abgleiten.
6. **Katapult:** In die orangen Rampen am Rand fahren. Schleudert es angenehm zurück, oder ist es zu wild?
7. **Kamera:** Abstand, Look-Ahead, C schräg/steil. Was ist angenehmer? Werte im Inspektor am `CameraRig`.
8. **Dachsprung:** Einer drückt Tausch, der andere bestätigt innerhalb von 1,5 s. Ist das Timing gut, ist der Rollentausch verständlich?
9. **Zwei Gamepads:** Stört ein Gerät das andere? Zielt der Schütze mit dem rechten Stick sauber?

## Rückmeldungen

**03.12.2026, erstes Anspielen (Sebastian):** Der Eiswagen war zu flott und direkt, und der Turbo war kaum zu sehen. Puppen und Kamera passen.
Geändert: `MaxSpeed` 18 → 16, `Acceleration` 14 → 9, `TurnRate` 2,6 → 2,0, `FullTurnSpeed` 6 → 8, `Grip` 30 → 18,
`TurboSpeedMultiplier` 1,45 → 1,7, `TurboAccelerationMultiplier` 2,5 → 4. Sichtbar ist der Turbo jetzt so:
Funken an den Hinterrädern beim Driften (orange, blau sobald geladen), eine flackernde Flamme hinten und ein
FOV-Kick der Kamera (+10°, `TurboFovKick`).

**03.12.2026, Woche 3 angespielt (Sebastian):** Jolt fühlt sich gleich an (erwartet, das Fahrmodell ist eigenes Arcade-Modell). Überfahren war viel zu leicht
im Vergleich zum Schießen, und Karten kamen zu schnell. Geändert:
- Rammen trifft denselben Gegner nur noch alle 0,5 s (vorher jeden Tick). Schaden 1,5 × Tempo − 6 statt 6 + 1,6 × Tempo: bei Normaltempo 18 (Kleingegner hat 20 HP),
  erst Drift oder Turbo erledigt mit einem Stoß. Wer den Stoß überlebt, macht Kontaktschaden (Elite 10, Inspektor 18).
- Softeis 7 → 10 Schaden (zwei Treffer pro Kleingegner).
- XP pro Level 10 + 8 × (L − 1) → 15 + 12 × (L − 1) + (L − 1)²: 15, 28, 43, 60, 79 … Gold-XP 25 → 12.
- Gerammte Gegner, die sterben, fliegen im Bogen weg und drehen sich (nur Optik, `CombatRenderer`).

**06.12.2026, Testlauf mit den neuen Gegnern (Sebastian):** Umgebung zu wenig strandig, Wurf zu kurz und zu schnell (beim Tor kaum ein Fass auf den Schalter), Fass blieb zu schnell an der Stoßstange, Karten zu spät, Minikarte gewünscht. Geändert:
- Greifhaken neu (siehe oben): Packen und Werfen getrennt, bis zu drei Stück am Dach, Wurf landet auf dem Zielpunkt, Kleben erst nach 1,5 s Halten. Neue Wurfteile Kühlbox und Wasserball, Sonnencreme ist werfbar.
- Strand neu aufgebaut, Minikarte.
- Balancing (Bot-Simulation, `tools/Simulation/out/bericht.md`): XP pro Level 10 + 8 × (L − 1) + 0,75 × (L − 1)²: 10, 18, 27, 37, 48 … (vorher 15, 28, 43, 60, 79). Gegner-Ziel 20 + 0,6 pro Sekunde, höchstens 240 (vorher 25 + 1,2/s bis 300; der Stresstest bleibt bei 300). Gerammte Gegner, die überleben, geben nur noch halben Kontaktschaden zurück. Kontaktschaden Zwerg 3 → 2,5, Elite 10 → 8, Strandkrabbe 5 → 4, Möwe 4 → 3, Boss-Krabbe 15 → 10. Böller-Zwerge ab 2:30 statt 2:00, Schaden am Wagen 6 → 4. Lieferstopp 15 statt 20 s halten. Ergebnis der Bots (ohne Greifhaken, Dachsprung, Rampen): Duo 7,2 statt 4,2 min, Solo mit automatischer Sorte 6,2 statt 3,5 min. Die Bots starben vorher vor allem an Böller-Zwergen, Rammen gegen Elite und Krabben und am Lieferstopp, später an der Boss-Krabbe.

## Automatischer Test

Alle Headless-Spieltests auf einmal: `bash tools/spieltests.sh` (Windows: `powershell -ExecutionPolicy Bypass -File tools\spieltests.ps1`), einzelne mit Namen (`smoke`, `hof`, `hof-ramme`, `ende`, `ende-wrack`, `ende-kunde`, `menue`, `musik`, `camping`, `gamepad`, `netz`, `netz-abbruch`), gegen einen exportierten Build mit `--exe <Pfad>`. Logs landen in `spieltest-logs/`. Die Skripte liegen in `game/src/Testing/` (seit 05.12.2026 nicht mehr in `Main`) und werden nur mit dem Build-Schalter `Testskripte` mitgebaut (Standard an; `Testskripte=false` lässt sie weg).

`godot --headless --path game -- --smoke-test` fährt ein Skript ab: Gas durch einen Zaun, Drift mit Turbo,
Dachsprung mit Bestätigung durch Spieler 2 (Rollentausch), Katapult-Zone, Rückfahrt durch eine Puppengruppe,
Kartenwahl mit Teamgeist, Handgranate, Lieferstopp mit Rollentausch und die DE/EN-Texte.
`--ende-test` spult mit F7 bis zum Rundenende (Kunde ist weg nach der Nachspielzeit) und prüft, dass der Endbildschirm stehen bleibt (`--ende-wrack`: Wagen im Final-Sprint zerlegt, `--ende-kunde`: Wagen beim Schlusskunden, liefert aus). `--gamepad-test` spielt mit zwei virtuellen Gamepads (Gas, Schuss, Tausch, Pause, fremdes Pad, Neustart-Rückfrage, Abstecken und Anstecken mit Pause).

`--hof-test` spielt das Onboarding durch (Drift, Fasswurf auf den Schalter, Doppel-Hupe, durchs Tor). Mit `--hof-ramme` fährt der Test das Fass an der Stoßstange auf den Schalter, statt es zu werfen.
`--net-smoke-host --host` und `--net-smoke-guest --join=127.0.0.1` (zwei Prozesse) testen Host und Gast über ENet; die CI macht das mit 100 ms Latenz. Mit `--net-drop=300` auf beiden Seiten kappt der Gast bei Tick 300 die Verbindung und muss zurückfinden.

**Wiederverbinden (C-15):** Reißt die Verbindung ab, steht die Runde beim Host still („Mitspieler getrennt – warte noch … s“), und der Gast versucht 60 Sekunden lang, sich neu zu verbinden (ENet: gleiche Adresse; Steam: gleiche Lobby, die dafür wieder offen ist). Startet der Gast das Spiel ganz neu, kommt er über die Steam-Einladung bzw. `--join` zurück; der Host nimmt ihn ohne Neustart der Runde auf. Wer absichtlich beendet (F12, Spiel schließen), schickt `Bye`, dann wartet die Gegenseite nicht. Bekannte Lücke: Ein komplett neu gestarteter Gast sieht Props, die in seiner Abwesenheit zerbrochen sind, noch stehen.
Mit Grafik und `--capture=<Ordner>` speichert er Bildschirmfotos. Die Logik ohne Engine testet `dotnet test tests/ZweiAmSteuer.Core.Tests`.

### Bestenliste und Auto-Gas (08.12.2026, Plan 5.7)

- **Bestenliste:** Firmenzentrale → „Bestenliste“. Zehn Tafeln: Solo und Duo, je Biom (Biome sind verschieden schwer). Links stehen die Tafeln mit Bestwert, rechts die zehn Plätze der gewählten: Punkte, Rang, Wagen, Dauer, Lieferstopps, beste Kette, Datum, ★ für ausgelieferte Schlussbestellung. Beim Öffnen steht der Fokus auf der Tafel zu Biom und Spielart. Der Endbildschirm nennt den Platz („Neuer Rekord!“ bei Platz 1). Datei `user://bestenliste.txt`; die alte `bestenliste.cfg` (nur Punkte) wird beim ersten Start übernommen und beim Strand einsortiert. Zombiemeister-Runden und Runden ohne Punkte zählen nicht, Testläufe schreiben nichts. Steam-Anschluss: [BESTENLISTE.md](BESTENLISTE.md).
- **Auto-Gas solo (Gamepad):** Der linke Trigger hat jetzt zwei Zonen. Bis etwa ein Drittel Weg nimmt er nur Gas weg (stufenlos, ohne zu bremsen), für enge Kurven und Kundenzonen. Tiefer bremst er bis zur Vollbremsung, im Stand fährt der Wagen rückwärts. Vorher bremste jede Berührung sofort. Gilt auch im Duell (dort bremste der Trigger vorher schon bei leichtem Druck, während das Gas weiterlief).

### Grafik und Gegnerverhalten (09.12.2026)

- **Umgebung und Licht:** Böden mit Pixelmustern aus `spatial_welt_boden.gdshader` (Sand, Gras, Planken, Pflaster,
  Asphalt, Kies, Basalt, Wasser und Lava bewegt); je Biom Himmel, Sonne, Nebel (`BiomeLook`); Umland hinter dem Rand.
- **Requisiten:** Strand-Teile und 24 Füllobjekte der anderen Biome als Blockbench-Modelle
  (`tools/blockbench/strand_requisiten.py`, `fueller_requisiten.py`), Deko ohne Kollision über `ArenaBuilder.Decor`.
- **Lebendigkeit:** Wiegen im Wind, schaukelnde Boote, Rauch und Funken (`Ambience`).
- **Treffer-Gefühl (Prüfbericht):** Federn getrennt (Neigen 2,5 Hz / z 0,65, Stauchen 7 Hz / z 0,35), getaktetes
  Aufblitzen, beim Gast gleich lang wie beim Host. Hit-Stop nur an einem Rechner (Solo, Couch): zäher Gegner 6 Ticks
  (höchstens alle 1,5 s), Boss wütend 12, Boss besiegt oder Wrack 20; online bleibt die Zeit gleichmäßig.
  Unverwundbarkeit als Geister-Überzug. Möwe, Klammer-Krake (0,35 s) und Spucker (0,3 s) kündigen Angriffe an und
  stehen dabei still; der Angriff selbst ist so lang wie vorher.
- **Flow-Field** (`core/Combat/FlowField.cs`): Laufende Gegner (Zwerge, Krabben, Spucker, Rettungsschwimmer, Kraken)
  gehen um mittlere und schwere Props herum (Hecken, Buden, Wohnwagen, Container, Gebäude). Raster 1,5 m, 60 m um das
  Ziel, alle 0,25 s neu; auf freier Strecke Luftlinie. Zerbricht ein Prop, ist der Weg frei. Flieger, Quallen,
  Maulwürfe und Bosse laufen wie bisher.
- **Pixeltexturen:** `python3 tools/blockbench/pixeltexturen.py --eiswagen` schreibt alle Wagen, Gegner und Bosse
  mit Atlas neu, danach `godot --headless --path game --import`.
