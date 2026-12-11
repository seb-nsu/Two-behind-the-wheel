# Prüfpaket für externe KI-Gutachter

Mit diesem Paket bewerten externe KI-Modelle (z. B. ChatGPT, Gemini, Claude) **das Spiel**, nicht den Code: Idee, Konzept, Mechanik, Umsetzungsstand, Spielgefühl, Optik, Zielgruppe, Markt und Early-Access-Tauglichkeit. Quellcode liegt bewusst nicht bei.

## Inhalt

| Datei | Zweck |
| :--- | :--- |
| `00-PROMPT.md` | Rolle und Regeln für den Gutachter, als erste Nachricht einfügen |
| `01-SPIEL.md` | das Spiel kompakt: Pitch, Rollen, Ablauf, Karten, Wagen, Biome, Gegner, Modi, Meta, Geschäftsmodell, Konkurrenz |
| `02-STAND.md` | was gebaut ist, was ungetestet ist, eigene Kritik, offene Entscheidungen |
| `03-BEWERTUNGSBOGEN.md` | 18 Bereiche mit Noten, 10 gezielte Fragen, Vergleichstabelle |
| `04-BILDER.md` | Beschreibung der 25 Screenshots |
| `PRUEFPAKET-KOMPLETT.md` | (nur im ZIP) alle Texte in einer Datei, für Modelle mit wenigen Uploads |
| `bilder/` | (nur im ZIP) die Screenshots |

Die Bilder liegen nicht im Repo, sondern im Projekt-Transfer-Ordner. `bash tools/pruefpaket.sh [TRANSFER-ORDNER] [ZIEL.zip]` baut das ZIP neu.

## So geht es

1. ZIP entpacken.
2. Neues Gespräch im KI-Modell öffnen, den Text aus `00-PROMPT.md` (ab der Linie) einfügen.
3. Hochladen: entweder `01` bis `04` einzeln oder nur `PRUEFPAKET-KOMPLETT.md`, dazu die Bilder (bei Upload-Grenzen zuerst 01, 02, 05–11, 21, 23).
4. Bei sehr langen Antworten das Modell bitten, Teil für Teil zu antworten (A, B, C, D).
5. Die Tabellen aus Teil D mehrerer Modelle nebeneinanderlegen. Wo sich Gutachten einig sind, ist es ernst zu nehmen; Einzelmeinungen sind Hinweise.

## Grenzen

- Kein Modell kann das Spielgefühl testen. Das Gutachten ersetzt keinen Test mit fremden Duos.
- Marktwissen der Modelle endet an ihrem Wissensdatum; Zahlen zu Konkurrenten nachprüfen.
- Vor einer neuen Runde `01-SPIEL.md` und `02-STAND.md` auf den aktuellen Stand bringen (Quelle: `docs/GDD.md`, `docs/UMSETZUNGSPLAN.md`, README).
