# 02 · Umsetzungsstand (11. Dezember 2026)

## Wie das Spiel entsteht

- **Ein Entwickler**, Deutsch als Arbeitssprache, Spieltexte Deutsch und Englisch.
- **Engine:** Godot 4.7 mit C#. Online-Koop über Steam-P2P und LAN, Host-Prinzip.
- **Stark KI-gestützt:** Programmierung mit einem KI-Coding-Assistenten, 3D-Modelle als Voxel-Rohformen per Skript in Blockbench (Feinschliff von Hand offen), Musik lokal mit einem KI-Musikmodell (ACE-Step), Geräusche mit einem KI-Audiomodell, Funkstimme der Chefin per KI-Sprachsynthese. Auf Steam wird das offengelegt.
- **Zeitraum:** Konzept 29.11.2026, erster spielbarer Prototyp Anfang Dezember 2026. Der gesamte Inhalt unten ist in etwa zwei Wochen entstanden.
- **Balancing:** alle Zahlen stammen aus einer Bot-Simulation (Bots fahren und schießen viele Runden), nicht aus Tests mit Menschen.

## Was spielbar ist

| Bereich | Stand |
| :--- | :--- |
| Kern-Koop (Fahrer und Schütze) | spielbar online (Steam, LAN) und an einem PC; Rollentausch, Greifhaken, Kartenwahl mit Kapitän und Veto, Lieferstopps, Kette, Tagesaufträge, Bimmel, Final-Sprint, Rang |
| Solo-Doppelsteuerung | spielbar, mit automatischer Eissorte und Auto-Gas |
| Wagen | alle sieben spielbar mit eigener Schützen-Aufgabe und Sonderwaffe; Modelle als Voxel-Rohformen |
| Biome | alle fünf spielbar, je mit eigenem Abschlussboss; Finalboss „Der Kunde“ im Vulkan |
| Gegner | alle zehn Typen plus Bosse |
| Zusatzmodi | Zombiemeister, Duell 1:1 und 2:2 (auch online), Rennen mit sechs Strecken |
| Meta | Firmenzentrale mit Konto, Fuhrpark, Werkstatt, Kartenpool, sechs Schichten, Duo-Statistik, lokale Bestenliste |
| Onboarding | spielerischer Hof plus Einsteiger-Tipps beim ersten Auftauchen jeder Mechanik |
| HUD | grafisch gestaltet (Wagen-Tafel, Pixel-Symbole, Kartenwahl); Renn- und Duell-HUD noch alt |
| Ton | Musik je Biom und Phase, Funksprüche der Chefin (DE und EN), Retro- und KI-Geräusche |
| Sprachen | Deutsch und Englisch; fünf weitere als ungeprüfter Entwurf |
| Steam-Vorarbeit | Store-Texte als Entwurf, Demo- und Friend's-Pass-Variante, Fotomodus, Replay-Taste, Streamer-Modus, Presseseite. Kein Steam-Partnerkonto, keine Store-Seite |

## Was noch niemand getestet hat

- **Kein Test mit fremden Menschen.** Gespielt hat bisher nur der Entwickler selbst, vor allem solo. Geplant sind Tests mit fünf fremden Duos und ein geschlossener Early-Access-Test.
- **Kein Steam-Deck-Test, kein Online-Test über große Entfernung.**
- **Keine Wunschlisten, keine Store-Seite, keine Clips veröffentlicht.**

## Eigene Kritik des Entwicklers und was daraus wurde

Nach dem ersten eigenen Anspielen (6.12.) fand der Entwickler das Spiel „nicht schlecht, aber es fehlt das Besondere“, „wirkt wie schnell per KI zusammengezimmert“, „ideenlos“. Die Diagnose damals:

1. Viele bekannte Genre-Systeme, aber keine Signatur, kein Moment, den man nach der Runde erzählt.
2. Der Eiswagen war kein Charakter, fast jede Rückmeldung ein Text-Banner.
3. Treffer fühlten sich nach nichts an.
4. Die Runde hatte keinen Bogen und kein Ziel.
5. Können blieb unsichtbar (keine Kette, keine Wertung).
6. Solo fehlt die Hälfte, im Duo spielen beide oft nebeneinander her.

**Reaktion:** Signatur „Lieferdienst mit Ketten“ gewählt (Trinkgeld-Kette, Tagesaufträge, Rang, Final-Sprint zum Schlusskunden), Treffer-Gefühl (Splitter, Töne, Kamerawackeln), sichtbare Schäden und Trophäen am Wagen, Bimmel als Spielelement, Chefin mit Charakter und Stimme. Ob das reicht, ist ungeprüft. **Das ist eine der wichtigsten Fragen an dich.**

## Ursprünglich geplanter Early-Access-Umfang und heutiger Stand

- Ursprünglich geplant: EA mit Biomen 1–3 und vier Wagen; Hafen, Pizza-Roller und Feuerwehr während des EA; Vulkan, Finalboss und Schwierigkeitsstufen erst mit 1.0; Zusatzmodi frühestens nach dem EA-Start.
- Inzwischen ist alles davon gebaut. Entschieden ist nur: Der Hafen ist beim EA-Start dabei. Offen ist, wie viel vom Rest zum Start gehört und was zurückgehalten wird, damit der EA Updates hat.
- Der Entwickler startet den EA ohne festes Datum, wenn er das Spiel für fertig, ausgereift und gut hält. Messlatte: kein grundsätzlicher Kritikpunkt im geschlossenen Test, Duos wollen weiterspielen.

## Offene Entscheidungen (deine Meinung ist erwünscht)

1. EA-Umfang: alles Gebaute zum Start oder bewusst weniger?
2. Gehören Rennen, Zombiemeister und Duell zum EA-Start, später oder gar nicht?
3. Solo: Reicht die Doppelsteuerung, oder braucht es einen einfacheren Solo-Weg (nur fahren, Waffen automatisch)?
4. Preis 7,99 $ und Friend's Pass als Hauptweg: passend?
5. Eigenvertrieb oder Publisher?
6. Chefin-Stimme: KI-Stimme (heute) oder echte Sprecherin?
7. Eiswagen-Setting: trägt es, oder wäre ein anderes Setting (Fahrschule, Umzug, Rentner im Wohnmobil) stärker?
8. Kurze Kampagnenrunden von 15 Minuten: richtige Länge?
