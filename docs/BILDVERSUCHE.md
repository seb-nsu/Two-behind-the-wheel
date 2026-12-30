# Bildversuche und Bildbewertung

**Stand:** 30. Dezember 2026. Abschnitt 5 zeigt die fünf Grafikpunkte, die Sebastian am 30.12.2026 freigegeben hat; die Abschnitte
2 und 3 beschreiben den Stand davor. **Entschieden von Sebastian am 29.12.2026:** Glow und die stärkeren Explosionen sind fest
eingebaut (`game/src/World/LightEffects.cs`). Lichtnetz und Tonwertkurve sind wieder ausgebaut. Neu ist die Einstellung
**Weniger Blitze**: Große Explosionen kommen dann ohne den hellen Kern.

Vergleichsbilder von Turbo und Explosion neu erzeugen: `godot --path game -- --effekt-bilder=ORDNER`, dazu `--biom=hafen` oder
`--schicht=3`.

## 1. Ergebnis

Zeit der Grafikkarte bei 960×540 im Hafen am Wasser, 300 Gegner. „Prozessor-Grafik“ ist die eingebaute AMD-Grafik desselben
Rechners und steht hier für schwache Geräte. Ein Steam Deck wurde nicht gemessen.

| Versuch | Radeon RX 7900 XT | Prozessor-Grafik | Urteil |
| --- | --- | --- | --- |
| `glow` | 0,02 ms | rund 0,9 ms | **eingebaut:** Turbo und Scheinwerfer werden klarer, sonst leuchtet nichts |
| `wucht` | nicht gemessen | 0,02 ms (mit und ohne: 6,18 und 6,16 ms) | **eingebaut:** Eine Explosion war bisher nur ein Ring |
| `kaustik` | 0,10 ms | nicht messbar | ausgebaut: passt nur mit 8 Pixeln je Meter, das Wasser wird unruhiger und der See grüner |
| `tonwert` (Filmic) | 0,04 ms | nicht messbar | ausgebaut: Farben werden etwas matter, der Look lebt von kräftigen Farben |

Schwankung zwischen zwei gleichen Läufen: 0,005 ms (RX 7900 XT) und rund 0,2 ms (Prozessor-Grafik).

**Schon vorher verworfen:** Regenringe (verbiegen nur die Spiegelung, aus der Spielkamera bleibt eine glatte, leere
Fläche) und die Tonwertkurve AgX (graut die Palette aus). **Nicht versucht**, weil sie sich mit dem PS1-Look beißen: Normal
Maps, SSAO, weiche Schatten.

![Glow](bildversuche/glow.jpg)
![Wucht](bildversuche/wucht.jpg)
![Wasser](bildversuche/wasser.jpg)
![Tonwertkurve](bildversuche/tonwert.jpg)

Der helle Kern dauert 0,13 s und kommt nur bei Radien ab 2,5 m. Viele Explosionen kurz nacheinander können Menschen mit
Lichtempfindlichkeit stören (Annahme), dafür gibt es **Weniger Blitze** (Einstellungen, Standard aus).

## 2. Große Effekte: Ankündigung, Einschlag, Nachwirkung

Geprüft am Code und an Bildern. Maßstab: bei Gefahr mindestens 0,3 s Ankündigung, der Einschlag ist die hellste und
größte Form mit Ton, danach Spuren.

| Effekt | Ankündigung | Einschlag | Nachwirkung |
| --- | --- | --- | --- |
| Bossangriffe mit Zielkreis | gut: 0,7 bis 1,8 s, Kreis wird kräftiger | Ring, Wackeln. **Ohne eigenen Ton** bei Gasflasche, auftauchender Krake, Stampfer und Wutanfall. Bei Dornen, Magma, Netz, Fisch, Schreck und Guano gibt es gar keinen Einschlag-Effekt | gut, wo eine Fläche liegen bleibt, sonst keine |
| Explosionen (Böller-Zwerg, Gasflasche) | Böller-Zwerg läuft auf den Wagen zu; Bossangriff mit Kreis | Ring, dazu jetzt ein heller Kern. **Kein eigener Ton** | jetzt Rauch und ein dunkler Fleck, vorher keine |
| Boss besiegt | nicht nötig | gut: Anhalten, starkes Wackeln, Ton | nicht im Detail geprüft |
| Boss wird wütend | nicht nötig | kurzes Anhalten | gut: rötlicher, etwas größer |

Ursache des fehlenden Tons: `SpawnBlast` in `game/src/Boot/Main.cs` spielt für `BlastKind.Explosion`, `Speaker`,
`Shatter` und `Foam` keinen. Annahme: ein Versehen, denn Mörser und Fettbrand haben einen. Behoben am 30.12.2026.

## 3. Bildbewertung dreier Szenen

0 = Platzhalter, 1 = einfach, 2 = gut und eigenständig, 3 = Vorzeigestück. Bestanden, wenn nichts unter 2 liegt und kein
Durchfaller zutrifft. Bilder aus dem laufenden Spiel (Spieltests), bewertet von Claude, also eine Einschätzung.

### Meute am Strand

![Meute](bildversuche/szene-meute.jpg)

| Kategorie | Zahl | Begründung |
| --- | --- | --- |
| Stil | 2 | Eiswagen, Zwerge und Pixelboden gehören sichtbar zusammen |
| Hauptfigur | 3 | roter Wagen mit Eiskugel ist auch im Gedränge sofort zu finden |
| Gegner und Hindernisse | 2 | Elite ist deutlich größer, die Meute liest sich als Masse |
| Belohnung und Bedienbares | 2 | Fadenkreuz und Drops heben sich ab |
| Umgebung | 1 | große leere Sandfläche, kaum Größenbezug in der Mitte der Arena |
| Material und Textur | 2 | ein Raster, Windrippel und Kiesel wiederholen sich passend |
| Licht und Bild | 2 | klare Sonne, gute Schatten |
| Effekte und Bewegung | 1 | weggerammte Gegner fliegen als glatte graue Kapseln davon |
| Oberfläche | 2 | lesbar; die abgeschnittene Tastenzeile unten gibt es nur im Entwicklungs-Build |
| Leistung | 2 | 0,29 ms, auf der Prozessor-Grafik 6,4 ms, 397 Zeichenaufrufe |

**Nicht bestanden.** Durchfaller: Die Kapseln wirken wie Platzhalter.

### Abschlussboss Grillkönig

![Boss](bildversuche/szene-boss.jpg)

| Kategorie | Zahl | Begründung |
| --- | --- | --- |
| Stil | 3 | ein wütender Grill als Boss trägt das Thema |
| Hauptfigur | 3 | Wagen klar im Mittelpunkt |
| Gegner und Hindernisse | 2 | Zustand „Deckel offen“ ist an Form und Marke erkennbar |
| Belohnung und Bedienbares | 2 | Hinweis sagt, was zu tun ist |
| Umgebung | 1 | leerer Sand rund um den Kampf |
| Material und Textur | 2 | Boss im gleichen Pixelraster |
| Licht und Bild | 2 | Glut leuchtet von innen |
| Effekte und Bewegung | 2 | Glutfläche zeigt die Gefahr, der Einschlag ist schwach (Abschnitt 2) |
| Oberfläche | 1 | Lebensbalken und Meldung liegen über dem Boss |
| Leistung | 2 | gleiche Arena wie oben, der Boss selbst wurde nicht einzeln gemessen |

**Nicht bestanden.** Durchfaller: Die Oberfläche verdeckt das Geschehen. Der Test hält den Boss für das Bild vor dem Wagen
fest; im Spiel steht er oft, aber nicht immer dort.

### Nachtschicht im Vulkan-Freizeitpark

![Nacht](bildversuche/szene-nacht.jpg)

| Kategorie | Zahl | Begründung |
| --- | --- | --- |
| Stil | 2 | Stimmung kippt deutlich, der Look bleibt |
| Hauptfigur | 3 | der Lichtkegel führt den Blick zum Wagen |
| Gegner und Hindernisse | 2 | im Licht gut, am Rand absichtlich nur als Schemen |
| Belohnung und Bedienbares | 1 | Fadenkreuz und Drops versinken außerhalb des Kegels |
| Umgebung | 1 | vom Freizeitpark ist nichts zu sehen, die Szene könnte überall sein |
| Material und Textur | 2 | Boden im Kegel lebt |
| Licht und Bild | 2 | klare Lichtrichtung, starker Kontrast |
| Effekte und Bewegung | 1 | wieder graue Kapseln, Scheinwerfer ohne sichtbare Lichtquelle |
| Oberfläche | 2 | bleibt hell und lesbar |
| Leistung | 2 | Tagfassung 0,30 ms und 5,2 ms; die Nacht wurde nicht einzeln gemessen |

**Nicht bestanden.** Durchfaller: Die Dunkelheit verdeckt die Gestaltung des Parks.

### Vorschläge zu allem unter 2 (umgesetzt am 30.12.2026, siehe Abschnitt 5)

1. Weggerammte Gegner als ihr eigenes Modell fliegen lassen statt als Kapsel. Wirkt in zwei Szenen, kleiner Eingriff.
2. Lebensbalken des Bosses schmaler und ganz nach oben, die Meldung unter die Bildmitte.
3. Strandmitte mit flachen Dingen füllen, die nicht bremsen: Handtücher, Spuren, Sandburgen.
4. Nachts eigene Lichter je Biom, zum Beispiel Lampions, Lava und Buden.
5. Fadenkreuz und Drops nachts über der Abdunklung zeichnen.
6. Erledigt am 29.12.2026: Glow gibt den Scheinwerfern eine sichtbare Lichtquelle. Die Bilder oben zeigen den Stand davor.

## 4. Leistung je Biom

`bash tools/leistung.sh --sekunden=6`, 29.12.2026, noch ohne Glow und stärkere Explosionen, 300 Gegner. Alle liegen unter den 12 ms, die die Basis
als Startwert für das schwächste Zielgerät nennt, und unter 500 Zeichenaufrufen.

| Biom | RX 7900 XT | Prozessor-Grafik | Zeichenaufrufe | Dreiecke |
| --- | --- | --- | --- | --- |
| Strand | 0,29 ms | 6,4 ms | 397 | 114.000 |
| Campingplatz | 0,30 ms | 4,7 ms | 476 | 106.000 |
| Kleingarten | 0,31 ms | 7,9 ms | 441 | 383.000 |
| Hafen | 0,31 ms | 6,7 ms | 445 | 108.000 |
| Vulkan | 0,30 ms | 5,2 ms | 441 | 95.000 |

Teuerster Posten sind die Schatten: im Hafen 0,15 ms und 1,5 ms.
**Offen:** Auf der Prozessor-Grafik lag die ganze Bildzeit am Strand (14 ms), im Hafen (19 ms) und im Kleingarten (55 ms) weit
über der Zeit der Grafikkarte. Der Grund ist nicht geklärt (Annahme: Das Bild muss zum Monitor an der anderen Karte kopiert
werden). Auf einem echten schwachen Gerät nachmessen.

## 5. Fünf Grafikpunkte (30.12.2026)

Links vorher, rechts nachher. Bilder neu erzeugen: `godot --path game -- --szenen-bilder=ORDNER`, dazu `--biom=vulkan` oder
`--schicht=3`.

1. **Weggerammte Gegner** fliegen als ihr eigenes Modell mit Mütze oder Eimer statt als Kapsel. Gegner am Haken sowie Zwerge und
   Kunden im Duell haben ebenfalls echte Figuren (`PersonFigure.cs`).
2. **Boss-Anzeige:** schmalerer Balken direkt unter der Uhr, der Hinweis steht im Balken, die Meldung unter der Bildmitte. Steht der
   Boss ganz oben im Bild, verdeckt der Balken ihn noch zum Teil.
3. **Einschläge:** Explosion, Stampfer, Gasflasche und Schaum haben einen Ton. Kot, Fisch, Dornen, Magma, Netz und Schreck haben
   Effekt und Ton. Drei neue Töne: `shockwave`, `shatter`, `splash`.
4. **Lichtinseln bei Nacht** (`ArenaBuilder.Lights.cs`, `NightShade.cs`): Lava, Buden, Laternen und Lagerfeuer leuchten, höchstens acht
   gleichzeitig und ohne Schatten. Fadenkreuz und Beute liegen über der Dunkelheit.
5. **Strandmitte** (`ArenaBuilder.SandLife.cs`): Farbflächen, Reifen- und Fußspuren, Handtücher, Zeichnungen im Sand und kleine
   Windlichter. Nichts davon bremst.

![Rammen](bildversuche/grafik5-rammen.jpg)
![Boss](bildversuche/grafik5-boss.jpg)
![Nacht](bildversuche/grafik5-nacht.jpg)
![Strandmitte](bildversuche/grafik5-strandmitte.jpg)

Leistung vorher und nachher, 300 Gegner, je ein Lauf von 4 Sekunden:

| Szene | RX 7900 XT | Prozessor-Grafik | Zeichenaufrufe |
| --- | --- | --- | --- |
| Strand, Tag | 0,33 → 0,33 ms | 5,7 → 6,0 ms | 389 → 393 |
| Vulkan, Nacht | 0,36 → 0,37 ms | 7,1 → 7,2 ms | 360 → 361 |

Das Zeichnen der Gegner kostet den Prozessor am Strand 0,41 → 0,43 ms (Mittel aus zwei Läufen). Alles bleibt unter 12 ms und
500 Zeichenaufrufen. Die Töne wurden nicht angehört, nur erzeugt und im Spieltest abgespielt.
