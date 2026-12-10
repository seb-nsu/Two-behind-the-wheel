# Wagen-Ausgleich per Bot-Tests (10.12.2026)

Auftrag: Limousine, Pizza-Roller und Feuerwehr lagen im Koop 1,5 bis 2 min unter dem Eiswagen (Bericht
`BOT-TESTS-2026-12-10.md`). Sebastian hat den Ausgleich per Bot-Tests freigegeben, statt auf Menschen zu warten. Ziel:
alle Wagen nah beieinander, ohne dass sie ihren Charakter verlieren. Der Hafen ist fest beim EA-Start und zählt mit.

Werkzeug: `tools/Simulation` (im Repo gebaut, `-o bin/sim`), je Feld 16 Runden „Beide spielen gut“ und „Solo mit
automatischer Sorte“, 7 Wagen × 5 Biome, dazu Schicht 3 (Doppelschicht) und 5 (Feiertag) mit Werkstatt 3.
Bot-Zahlen sind Vergleichswerte zwischen Wagen, keine Spielerfahrung. Unterschiede unter etwa 0,3 min sind Rauschen.

## Ergebnis (Mittel über alle fünf Biome, Minuten)

| Wagen | Duo vorher | Duo nachher | Solo vorher | Solo nachher |
|---|---|---|---|---|
| Eiswagen | 7,2 | 7,2 | 6,8 | 6,8 |
| Müllwagen | 8,6 | 8,8 | 7,4 | 7,3 |
| Traktor | 8,5 | 8,5 | 7,3 | 7,3 |
| **Limousine** | 5,4 | **7,6** | 5,0 | **6,5** |
| **Pizza-Roller** | 5,6 | **7,0** | 4,9 | **6,3** |
| **Feuerwehr** | 5,4 | **7,3** | 3,9 | **6,3** |
| Fahrschulwagen | 7,2 | 7,2 | 6,9 | 6,9 |

Höhere Schichten (Duo / Solo):

| Wagen | Schicht 3 vorher | Schicht 3 nachher | Schicht 5 nachher |
|---|---|---|---|
| Eiswagen | 5,9 / 5,4 | 5,9 / 5,4 | 5,3 / 4,7 |
| Müllwagen | **5,1 / 4,4** | 6,1 / 4,8 | 4,4 / 3,8 (vorher 3,8 / 3,3) |
| Traktor | 8,0 / 6,7 | 8,0 / 6,7 | 7,0 / 6,3 |
| Limousine | – | 6,8 / 5,9 | 6,0 / 5,2 |
| Pizza-Roller | – | 6,0 / 5,3 | 5,5 / 5,2 |
| Feuerwehr | – | 5,9 / 5,0 | 5,0 / 4,1 |
| Fahrschulwagen | 6,5 / 6,4 | 6,5 / 6,4 | 6,4 / 5,9 |

Matrix je Biom (Schicht 0, Duo (überlebt von 16) / Solo):

| Wagen | Strand | Camping | Garten | Hafen | Vulkan |
|---|---|---|---|---|---|
| Eiswagen | 7,5 (1) / 7,0 | 7,0 (0) / 7,5 | 7,3 (0) / 7,7 | 7,5 (0) / 6,9 | 6,7 (0) / 5,2 |
| Müllwagen | 9,5 (3) / 6,6 | 9,8 (6) / 8,3 | 9,1 (5) / 7,9 | 8,4 (2) / 8,1 | 7,2 (0) / 5,6 |
| Traktor | 8,7 (3) / 7,8 | 9,4 (5) / 7,1 | 9,2 (6) / 7,3 | 8,4 (3) / 7,4 | 6,8 (1) / 6,7 |
| Limousine | 8,8 (1) / 7,0 | 8,2 (1) / 6,7 | 6,9 (0) / 6,7 | 8,1 (3) / 7,3 | 5,8 (0) / 4,8 |
| Pizza-Roller | 6,9 (0) / 7,0 | 7,4 (1) / 6,8 | 7,8 (0) / 6,4 | 7,0 (1) / 6,3 | 5,7 (0) / 5,0 |
| Feuerwehr | 8,0 (1) / 6,5 | 7,3 (1) / 6,7 | 8,5 (2) / 7,9 | 6,9 (0) / 5,8 | 5,6 (0) / 4,6 |
| Fahrschulwagen | 8,4 (2) / 7,5 | 7,1 (1) / 6,7 | 7,0 (0) / 6,8 | 7,4 (1) / 7,8 | 6,2 (0) / 5,8 |

## Was wirkt und was nicht (Empfindlichkeit, Strand/Garten/Vulkan)

Jede Stellschraube einzeln gegen den alten Stand, Duo / Solo in Minuten:

| Änderung | Limousine | Pizza-Roller | Feuerwehr |
|---|---|---|---|
| +30 HP | +0,4 / +0,5 | +0,5 / +0,5 | +1,0 / +0,4 |
| Kontaktschaden ×0,8 | +0,9 / +0,8 | +0,6 / +0,5 | +1,7 / +0,8 |
| Rammschaden ×1,5 | – | – | +0,9 / +0,7 |
| Schussschaden ×1,25 | +0,1 / 0 | −0,5 / −0,5 | +0,4 / +0,1 |
| Feuerrate ×1,25 | 0 / +0,5 | −0,6 / −0,3 | +0,6 / +0,1 |
| Erfahrung ×1,3 | +0,1 / +0,1 | −0,3 / −0,2 | +0,3 / +0,3 |
| Tempo ×1,1 | −0,2 / −0,2 | +0,2 / 0 | −0,4 / −0,1 |
| Dosenkette 28 statt 16 Schaden | 0 / 0 | | |
| Ofen 3 statt 4,5 s, Pizza 70 statt 45 Schaden | | −0,5 / 0 und −0,3 / 0 | |
| Wasserschub 11 statt 7, Automatik pumpt mehr | | | +0,4 / 0 und 0 / 0 |

Befund: Die drei Wagen sterben nicht, weil sie zu wenig Schaden machen, sondern weil sie zu viel einstecken. Mehr
Angriff hilft kaum. Panzer, HP und kräftiges Rammen wirken. Beim Feuerwehr-Solo kam ein zweiter Grund dazu: Allein
löscht man halb so viele Lauben (7 statt 15 je Runde), und die übrigen spucken alle 7 s einen Feuer-Zwerg aus
(gut 50 je Runde). Der Schaden „sonst“ lag beim Feuerwehrwagen doppelt so hoch wie beim Eiswagen.

## Änderungen

| Wagen | vorher | nachher | Charakter |
|---|---|---|---|
| Limousine | 120 HP, Kontakt ×1,0, Rammen ×1,0 | 140 HP, Kontakt ×0,75, Rammen ×1,3 | schwere Panzerlimousine mit langer Motorhaube; Schussfeld bleibt ±75° nur hinten |
| Pizza-Roller | 110 HP, Kontakt ×0,9, Schussfeld ±80° | 145 HP, Kontakt ×0,72, Schussfeld ±85° | der Beiwagen fängt Stöße ab; wirft weiter nur rechts, vorn und links bleiben zu |
| Feuerwehr | Kontakt ×0,85, Rammen ×1,0 | Kontakt ×0,7, Rammen ×1,5 (Rammbügel) | schweres Blech und Rammbügel; Wasserwerfer schiebt weiter statt zu treffen |
| Feuerwehr solo | Feuer-Zwerg alle 7 s | alle 14 s (`SoloFireGnomeInterval`) | wie Auto-Sorte und Auto-Pumpe eine Solo-Hilfe, zu zweit unverändert |
| Müllwagen | 150 HP, Rammen ×1,0 | 120 HP, Rammen ×1,3 | breite Ramm-Front; brach vorher ab Schicht 3 (Gegner-HP ×1,3) ein |

Zurückgenommen: ein breiteres Schussfeld für die Limousine (±105°) und den Pizza-Roller (±100°). Es half wenig und
hätte „nur hinten“ und „nur rechts“ aufgeweicht (die Kern-Tests schützen das).

Duell: Die Wagenwerte gelten auch dort, deshalb ist `DuelSimulation.DuelHpAdjust` nachgezogen (Müllwagen 50,
Limousine −15, Pizza-Roller −130, Feuerwehr −85). Siege jetzt 44–55 % über alle 49 Paarungen (vorher 43–57 %),
Bericht `tools/Simulation/out/bericht-duell.md`.

Zombiemeister (Strand, 16 Runden, Computer-Meister): Limousine 8,9 min (vorher 6,7), Pizza-Roller 8,6 (7,0),
Feuerwehr 8,0 (6,5), Eiswagen 8,1, Müllwagen 9,6 (10,7), Traktor 10,3, Fahrschulwagen 7,8.

## Offen

- **Traktor in hohen Schichten:** In Schicht 5 hält er 7,0 min, der Eiswagen 5,3. Zähe Gegner treffen ihn kaum, weil
  er über Mähwerk und Korb arbeitet. Kein Eingriff, solange nur Bots spielen; beim Menschen-Test beobachten.
- **Müllwagen in Schicht 5** liegt mit 4,4 min weiter unter dem Eiswagen (5,3), aber nicht mehr 1,5 min.
- **Solo liegt bei Limo, Pizza und Feuerwehr 0,3–0,5 min unter dem Eiswagen.** Das ist im Rauschen der Bot-Läufe.
- Die Bots spielen Ofen-Hitze, Wasserdruck und Brautstrauß schlechter als Menschen. Wer diese Mechaniken gut spielt,
  hält mit den drei Wagen wahrscheinlich etwas länger als die Bots.
