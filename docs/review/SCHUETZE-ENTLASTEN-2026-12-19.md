# Schütze entlasten: Punkte 10, 14 und 17 des zweiten ChatGPT-Gutachtens (19.12.2026)

Auftrag: Sebastian hat die Punkte aus der [Auswertung vom 18.12.](../pruefpaket/auswertung/chatgpt-2026-12-18.md) freigegeben (PR 74). Dieser Bericht deckt drei davon ab, jeweils per Bot-Simulation gemessen (`tools/Simulation`, Eiswagen, Frühschicht, je 32 Runden). Punkt 11 (Sortenfaktor) baut ein anderer Thread.

## Was gebaut ist

| # | Befund | Umsetzung |
| :-: | :--- | :--- |
| 10 | Schütze überladen, Überhitzung ist erster Streichkandidat | Überhitzung ist **standardmäßig aus**. Sie kommt nur mit der neuen Kompromiss-Karte **Überdruck-Ventil**: +40 % Softeis-Feuerrate, dafür überhitzt der Werfer bei Dauerfeuer, aktives Nachladen wie bisher (+30 % Schaden für 4 s). Als Kompromiss-Karte erscheint sie erst ab der dritten Schicht eines Profils. Die Kühlbox kühlt nur noch mit dem Ventil schneller (Text angepasst). `--mit-hitze` spielt wie früher (Spiel und Simulation), `--ohne-hitze` entfällt. |
| 14 | Bots scheitern gehäuft um Minute 7 an der Krabbe | Krabbe in Minute 7 mit **1.600 statt 2.500 HP**. Solange sie lebt, kommt nur **halb so viel Gedränge** nach (`CombatWorld.CrabStageCrowd`). Ursache laut Messung: Das normale Gedränge erreicht um Minute 6 seine Obergrenze, die Krabbe schiebt den Wagen dann hinein. Direkter Boss-Schaden war nur ein Zehntel, Gedränge und Rammen ohne Schwung der Rest. Die Krabbe des Zombiemeisters bleibt bei 2.500 HP. |
| 17 | Kartenwahl alle ~19 s unterbricht zu oft | **Takt** (`core/Cards/DraftPacer.cs`): höchstens eine Wahl alle 22 s Spielzeit, die erste sofort. Was dazwischen kommt (Level-up, Lieferstopp, Funk-Auftrag), wird gesammelt; liegen zwei bereit, ist es eine **Doppel-Aufwertung**, die gewählte Karte zählt zweimal (goldene Zeile in der Kartenwahl, online über ein freies Bit im Draft-Zustand, kein neues Protokoll). Sonderkarten und Karten ohne zwei freie Stufen zählen einmal, der Rest wartet auf die nächste Wahl. |

## Warum der Takt statt einer steileren XP-Kurve

Die Auswertung schlug vor, die XP-Kurve so zu legen, dass es 25–30 s werden. Gemessen (mit der Krabben-Änderung):

| Variante | Duo übersteht | Duo Zeit | Solo übersteht | Solo Zeit | Wahl alle |
| :--- | :-: | :-: | :-: | :-: | :-: |
| XP-Kurve wie heute, ohne Takt | 16/32 | 10,8 min | 5/32 | 8,2 min | 23 s |
| XP-Kurve steiler (1,6 statt 0,75 im Quadrat) | 5/32 | 8,2 min | 0/32 | 5,9 min | 25 s / 22 s |
| XP-Kurve steiler (2,0) | 5/32 | 8,1 min | 1/32 | 5,8 min | 26 s / 23 s |
| **Takt 22 s mit Doppel-Aufwertung** | 12/32 | 9,7 min | 5/32 | 7,6 min | **29 s** |

Eine steilere Kurve nimmt dem Wagen Aufwertungen weg und trifft das Ziel trotzdem kaum, weil die Runden kürzer werden. Der Takt erreicht 29 s und lässt die Gesamtzahl der Aufwertungen fast gleich. Sebastians Wunsch vom 06.12. („Karten früh erreichbar“) bleibt: Die ersten Stufen kommen so schnell wie bisher, nur gebündelt.

## Ergebnis gegen main (f6cde11)

Je 32 Runden, Frühschicht, Eiswagen.

| Biom | Szenario | übersteht main → neu | Zeit main → neu | Wracks zwischen 6:30 und 8:30 | Kartenwahl alle |
| :--- | :--- | :-: | :-: | :-: | :-: |
| Strand | Beide spielen gut | 5 → 12 | 8,0 → 9,7 min | 14 → 9 | ~20 s → 29 s |
| Strand | Solo, automatische Sorte | 0 → 5 | 6,6 → 7,6 min | 22 → 12 | ~22 s → 29 s |
| Camping | Beide spielen gut | 2 → 15 | 7,9 → 10,3 min | 17 → 9 | → 29 s |
| Camping | Solo, automatische Sorte | 1 → 4 | 6,4 → 7,3 min | 13 → 14 | → 29 s |

Anteile der drei Änderungen (Strand, Duo): Überhitzung aus allein 6/32 und 8,6 min (Bots laden perfekt nach und spüren die Last nicht, darum fast kein Unterschied); dazu die Krabbe 16/32 und 10,8 min; dazu der Takt 12/32 und 9,7 min.

## Einschränkungen

- Bots sind kein Menschenbefund. Ob die Überhitzung dem Schützen fehlt oder ihn entlastet, zeigt erst der Duo-Test (`--mit-hitze` für den A/B-Vergleich).
- Der Rest-Häufung um Minute 7 im Solo liegt am normalen Gedränge, nicht an der Krabbe. Das Gedränge selbst ist unverändert.
- Höhere Schichten und die anderen Wagen profitieren ebenfalls (die Krabbe gilt überall). Die Schicht-Bot-Matrix ist nicht neu gerechnet.

## Neue Berichtsteile der Simulation

`bericht.md` zeigt jetzt „Kartenwahl“ (Wahlen je Runde, davon Level-up, Median-Abstand) und „Wracks“ (Anzahl, davon um Minute 7, davon mit lebender Krabbe, Schaden je Quelle). `--wie-vorher` schaltet auch den Takt ab.
