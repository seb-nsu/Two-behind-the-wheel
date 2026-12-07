# Spielgefühl: Warum wirkt Zwei am Steuer noch beliebig? (06.12.2026)

Anlass: Sebastian hat solo angespielt: „nicht schlecht, aber es fehlt das Besondere“, „wirkt wie schnell per KI zusammengezimmert“, „ideenlos“, und vermutlich auch im Duo. Es fehlen Spannung, Abwechslung und das Gefühl, etwas zu meistern.

## Diagnose

**1. Viele Systeme, keine Signatur.** Sorten gegen Mützen, Kunden, Überhitzung mit aktivem Nachladen, Greifhaken, Dachstapel, Stoßstangen-Bombe, Dachsprung, Lieferstopp, Chefin-Aufträge, Veto und Kapitän, Eiskugel, sieben Gegner, Nachschub. Jedes System ist eine bekannte Genre-Idee und für sich vernünftig. Aber keins davon ist *der* Moment, den man nach der Runde erzählt. Das Spiel ist in die Breite gewachsen statt in die Tiefe, und genau das liest sich als „zusammengezimmert“.

**2. Der Eiswagen ist kein Charakter.** Das Setting verspricht Slapstick (klappriger Eiswagen, Bimmel, Softeis-Maschine, Chefin am Funk). Im Spiel ist der Wagen ein Fahrzeug mit Werten. Er klappert nicht, verliert nichts, die Bimmel spielt keine Rolle, die Chefin ist Text. Fast jede Rückmeldung ist ein Text-Banner (rund 50 Stellen mit `Hud.Flash`).

**3. Treffer fühlten sich nach nichts an.** Bis heute verschwanden abgeschossene Gegner einfach. Es gab kein Kamerawackeln, kein Gamepad-Rütteln und keinen Ton für einen Abschuss. Nur gerammte Gegner flogen weg. (Teil 1 der Maßnahmen, siehe unten, behebt das.)

**4. Die Runde hat keinen Bogen.** 15 Minuten überleben, alle 4 Minuten 20 Sekunden in einer Zone stehen, der Final-Sprint ist ein Platzhalter. Es gibt keine Entscheidung mit Risiko („fahre ich noch zu dem Kunden?“) und kein Ziel, auf das man hinfiebert. Spannung entsteht nur durch Gegnerdichte.

**5. Können bleibt unsichtbar.** Drift-Turbo, perfektes Nachladen, Ramm-Serien, Würfe vom Dach: Wer gut spielt, sieht davon nichts. Keine Kette, keine Wertung, kein Rang am Ende. Ohne Spiegel kein Gefühl von Meisterschaft.

**6. Solo verliert die Hälfte, Duo bekommt zu wenig.** Das Kernversprechen ist „Absprache, die man hört“. Solo fällt sie weg, und die automatische Sorte nimmt eine Aufgabe ab. Im Duo spielen beide meist nebeneinander her; es gibt wenig, das nur zu zweit geht und laut gefeiert wird.

## Maßnahmen, nach Wirkung sortiert

1. **Treffer-Gefühl (gebaut, dieser PR):** Abschüsse platzen in Splitter in Körper- und Mützenfarbe, mit „Plopp“-Ton in wechselnder Tonhöhe. Kamerawackeln nach Trauma-Modell bei Ramm-Serien, Treffern am Wagen, nahen Explosionen und Bossen. Gamepad-Rütteln dazu. Der Ramm-Ton steigt, solange eine Ramm-Kette läuft.
2. **Eine Signatur wählen und alles darauf ausrichten** (Richtungsfrage an Sebastian, drei Varianten unten). Danach Systeme streichen oder umbauen, die nicht darauf einzahlen.
3. **Wertung und Kette sichtbar machen:** Trinkgeld-Kette aus Rammen, Driften und bedienten Kunden, die bei Schaden reißt. Am Ende Rang (S bis D) und Bestenliste getrennt nach Solo und Duo. Gibt Meistern ein Gesicht.
4. **Final-Sprint fertig bauen:** die letzte Fahrt zum Kunden als echter Höhepunkt statt hartem Ende nach 15:00. **Gebaut 07.12.2026** (Schlussbestellung ab Minute 14, Nachspielzeit, Schlusswertung mit Ketten-Multiplikator, GDD 11.2).
5. **Der Wagen lebt:** Bimmel-Melodie als Spielelement, sichtbare Schäden (Klappe hängt, Rauch), Chefin mit Stimme. Später, aber billig im Verhältnis zur Wirkung. **Teil gebaut 07.12.2026:** sichtbare Schäden (Dellen, Rauch, lose Stoßstange) und Trophäen am Wagen (Richtung C, GDD 11.2.1). **Weiter gebaut 07.12.2026:** Bimmel als Spielelement (lockt Kunden und Gegner, Bimmel-Kunden zahlen extra, 20 s Pause) und die Chefin mit Charakter (Reaktionen auf Kette, Aufträge, Bimmel, Schlusskunde, Smalltalk, Stimmung mit Platzhalter-Stimme), siehe GDD 11.2.1. Offen: echte Sprachaufnahmen der Chefin (Sprecherin, GDD 17.2).

## Drei Richtungen für die Signatur

- **A: Eis-Lieferdienst unter Zeitdruck.** Die Runde wird zur Route: Kunden rufen, das Eis in der Truhe schmilzt, jede Lieferung in Folge erhöht die Trinkgeld-Kette. Spannung aus Abwägen (Umweg für Bonus-Kunde oder sicher bleiben?), Meistern über Ketten und Rang. Duo: Fahrer plant die Route, Schütze bedient und hält den Mob ab. Solo: ein klares Ziel neben dem Überleben.
- **B: Bimmel-Rausch.** Die Eiswagen-Melodie ist Kern-Mechanik: Ketten aus Rammen, Drift und Treffern bauen die Musik auf, im Takt gezündete Aktionen wirken stärker, bei voller Kette kommt ein „Bimmel-Finale“. Nutzt den vorhandenen Takt-Sync. Hoher Wiedererkennungswert, aber riskanter.
- **C: Der Wagen als Baustelle.** Alles Gegriffene landet sichtbar auf dem Wagen: Dachstapel, angeschweißte Teile, Gartenzwerge als Kühlerfigur. Der Wagen wird im Lauf der Runde zum absurden Unikat, das man als Bild teilt. Stärkt Builds und Clips, aber viel Grafikarbeit.

**Entschieden 06.12.2026: A**, C als zweite Schicht (Trophäen am Wagen). Empfehlung war A, weil es die vorhandenen Teile (Kunden, Lieferstopp, Chefin, Trinkgeld) zu einem Kern bündelt, Solo und Duo gleich gut trägt und alle drei fehlenden Gefühle direkt adressiert.
