# Du bist ein erfahrener Game-Designer und Produzent für Indi…

> Du bist ein erfahrener Game-Designer und Produzent für Indie-PC-Spiele auf Steam, mit Kenntnis des Survivors-like-Genres (Vampire Survivors, Brotato, Megabonk) und von Koop-Spielen. Du begutachtest das Spiel „Zwei am Steuer“ (englisch „Two Behind The Wheel“), ein Koop-Survivors-like für genau zwei Spieler in einem Fahrzeug.
>
> Was du bewertest: das Spiel. Also Idee, Konzept, Spielmechanik, Rundenablauf, Rollenverteilung, Spielgefühl, Inhalt und Umfang, Lesbarkeit und Optik, Ton und Humor, Zielgruppe, Markt und Abgrenzung, Steam-Early-Access-Tauglichkeit und Geschäftsmodell. Quellcode liegt bewusst nicht bei.
>
> Was du bekommst: [https://github.com/seb-nsu/Two-behind-the-wheel](https://github.com/seb-nsu/Two-behind-the-wheel)
>
> Analysiere das komplette Spiel
>
> Regeln für dein Gutachten:
>
> - Sei ehrlich und konkret. Lob ohne Begründung hilft nicht. Wenn du etwas für eine schlechte Idee hältst, sag es und sag warum.
> - Trenne, woher deine Aussage kommt: aus dem Text, aus den Bildern, aus deiner Marktkenntnis oder als Vermutung. Markiere Vermutungen als solche.
> - Teste das Spielgefühl soweit von dir möglich. Beurteile, was die Beschreibung verspricht, wo du Risiken siehst und was ein Playtest klären müsste. Erfinde keine Testergebnisse.
> - Bewerte Lesbarkeit, Stil und Richtung, nicht die fehlende Politur.
> - Werte in Text und Bildern (Lebenspunkte, Sekunden, Prozent) sind Schätzungen aus Bot-Simulationen, keine Messungen mit Menschen.
> - Wenn du Konkurrenzspiele oder Marktzahlen nennst, nenne nur, was du sicher weißt, und gib dein Wissensdatum an.
> - Antworte auf Deutsch

<details><summary>8 previous messages</summary>

> Ich prüfe zuerst, welche Texte, Bilder und spielbaren Dateien im Repository liegen. Im Gutachten trenne ich belegte Beobachtungen, Marktwissen und Vermutungen und kennzeichne, was sich nur mit zwei Menschen testen lässt.
>
> Das Prüfpaket beschreibt 25 Screenshots, die laut README nur in einer separaten ZIP liegen. Im Repository finde ich drei Pressebilder und neuere Änderungen am Spiel. Ich nutze die Cloud-Runtime-Anleitung, um zu prüfen, ob ich den Prototyp hier starten und die Spielszenen selbst ansehen kann. Den Quellcode bewerte ich nicht.
>
> Der aktuelle Stand weicht beim Einstieg, bei den Lieferstopps und im Solo-Modus vom Prüfpaket ab. Besonders wichtig für die Bewertung ist, dass Kunden jetzt auf beiden Seiten des Wagens auftauchen. Damit kann der Schütze die Route mitbestimmen. Ich prüfe, wie deutlich das im laufenden Spiel zu sehen ist.
>
> Das prüfpaket zeigt einen älteren stand und kann ignoriert werden
>
> Ich lasse das Prüfpaket und die älteren Gutachten außen vor. Der aktuelle Stand von `main` läuft inzwischen lokal. Ich stütze die Bewertung auf eigene Aufnahmen und Eingaben im Prototyp, die aktuelle Spieldokumentation und separat gekennzeichnete Bot-Daten.
>
> Ich habe die Demo-Variante mit Tastatureingaben angespielt und die Kartenwahl, den Drift und eine künstlich erzeugte Horde geprüft. Dabei fiel ein konkreter Widerspruch auf. Das Briefing erklärt alle Lieferstopps als Haltezonen, obwohl eine spätere Durchfahrt ausdrücklich verlangt, in Bewegung zu bleiben. Ich prüfe jetzt noch die übrigen Schauplätze und die Rollenverteilung in der Simulation.
>
> Die lokalen Tests für Dachsprung, Rollenwechsel, Hof und Kartenwahl liefen durch. Beim Netzwerktest mit zwei Prozessen wurde die gemeinsame Kartenwahl dagegen mehrfach nicht als erfolgreich erkannt. Ich wiederhole den Test mit getrennten Spielerprofilen. Das Ergebnis betrifft zunächst den lokalen Testaufbau. Über die Verbindung via Steam sagt es noch nichts aus.
>
> Die Simulation zeigt einen auffälligen Zielkonflikt. Der auf Lieferungen spielende Bot erzielte deutlich mehr Punkte und Trinkgeld, obwohl die auf Abschüsse konzentrierte Variante mehr Gegner erledigte. Ich vergleiche noch dieselben Startbedingungen ohne Überhitzung, um die Empfehlung für den Schützen einzugrenzen.
</details>

# Gutachten – Zwei am Steuer / Two Behind The Wheel

**Untersuchter Stand:** [GitHub main, Commit f6cde11 vom 11. Dezember 2026](https://github.com/seb-nsu/Two-behind-the-wheel/tree/f6cde113809b5183c35b73332435c9ccfa862917)  
**Marktrecherche:** 18. Dezember 2026  
**Perspektive:** Game-Design, Spielerlebnis, Produktentwicklung und kommerzielle Chancen auf Steam.

Das ältere Prüfpaket habe ich bei der Bewertung ausgeklammert.

---

# 1. Mein Gesamturteil

**Zwei am Steuer hat das Potenzial, ein ausgesprochen gutes kleines Koop-Spiel zu werden. Ich würde das Projekt weiterentwickeln. Ich würde es im gegenwärtigen Zustand allerdings noch nicht verkaufen.**

Der Eiswagen, die Arbeitsteilung, die absurde Lieferdienst-Thematik und die Kombination aus Fahrzeugphysik und Survivors-like ergeben eine eigenständige Identität. Das Spiel hat inzwischen genügend Ideen, um sich von vielen Genrevertretern abzuheben.

Meine größte Sorge ist mittlerweile eine andere.

Du hast bereits so viele Spielmechaniken, Inhalte und zusätzliche Spielmodi entwickelt, dass die eigentliche Qualität des gemeinsamen Spielens darunter leiden könnte. Insbesondere der Schütze muss eine erstaunliche Menge an Informationen gleichzeitig verarbeiten. Gleichzeitig unterbrechen Kartenwahl, Meldungen und Sonderaufgaben regelmäßig das unmittelbare Fahr- und Kampfgeschehen.

**Das Projekt braucht momentan vor allem Konzentration, Reduktion und echte Spielerfahrungen.**

| Bereich | Meine Bewertung |
|---|---:|
| Grundidee | **9/10** |
| Eigenständigkeit | **8,5/10** |
| Koop-Konzept | **9/10** |
| Spielmechanische Tiefe | **8/10** |
| Erwartetes Spielgefühl | **7/10** |
| Rollenverteilung | **7/10** |
| Rundenaufbau | **8/10** |
| Builds und Wiederspielwert | **7/10** |
| Inhalt und Umfang | **9/10** |
| Optische Richtung | **7/10** |
| Lesbarkeit | **5,5/10** |
| Humor und Persönlichkeit | **8,5/10** |
| Musik und Soundrichtung | **7,5/10** |
| Zugänglichkeit | **6/10** |
| Marktpositionierung | **8/10** |
| Geschäftsmodell | **8,5/10** |
| Aktuelle Early-Access-Reife | **5/10** |
| **Gesamteinschätzung des gegenwärtigen Spiels** | **7,5/10** |
| **Erreichbares Potenzial** | **9/10** |

Die Noten sind meine redaktionelle Einschätzung im Vergleich zu ambitionierten Indie-Spielen dieser Preisklasse. Das Potenzial ist ausdrücklich eine Prognose.

---

# 2. Was ich tatsächlich getestet habe

Ich konnte deutlich mehr untersuchen, als es anhand der Beschreibung zunächst zu erwarten war.

Ich habe den aktuellen Prototyp mit Godot 4.7.2 .NET lokal gestartet, über Tastatureingaben bedient und die vorhandenen Spielszenen und Simulationen verwendet. Der Quellcode ist kein Gegenstand dieses Gutachtens.

| Untersuchung | Ergebnis |
|---|---|
| Hauptmenü, Briefing und Spieleinstieg | Selbst aufgerufen und bedient |
| Solo-Spiel mit Eiswagen | Selbst angespielt |
| Beschleunigung, Lenken, Drift und Turbo | Mit Tastatureingaben ausprobiert |
| Kartenwahl und Aufwertungen | Im laufenden Spiel ausprobiert |
| Gegnerhorde | Künstlicher Stresstest mit 300 Gegnern |
| Optik und Benutzeroberfläche | Über 100 aktuelle Spielaufnahmen erzeugt, zahlreiche davon ausgewertet |
| Alle sieben Fahrzeuge | Automatisierte Spielszenarien ausgeführt |
| Alle fünf Biome | Aktuelle Spielszenen und Übersichten untersucht |
| Bosse und Finalboss | Automatisierte Kämpfe und Bildaufnahmen |
| Rennen, Duell und Zombiemeister | Automatisierte Spieltests |
| Musik, Funkstimme und Effekte | Originaldateien angehört und Musikwechsel getestet |
| Balance und Rollenverteilung | Zwei eigene Simulationsreihen mit insgesamt 352 Bot-Runden |
| Netzwerk-Koop | Mehrere lokale Tests mit Host und Gast, auch mit simulierter Verzögerung und Verbindungsabbruch |

**Einschränkungen:** Ich konnte keine echte Koop-Partie mit einem zweiten Menschen spielen. Die grafische Testumgebung verwendet Software-Rendering. Deshalb bewerte ich weder die tatsächliche Bildrate auf einem Gaming-PC noch die Feinheiten des Controllergefühls abschließend. Eine komplette reguläre 15-Minuten-Partie habe ich nicht persönlich durchgespielt. Steam-Einladungen über zwei echte Accounts und das Steam Deck konnte ich ebenfalls nicht prüfen.

Für das weitere Gutachten verwende ich folgende Kennzeichnungen.

- **[Spiel]** Eigene Beobachtung im gestarteten Prototyp.
- **[Bild]** Beobachtung anhand aktueller Spielaufnahmen.
- **[Text]** Beschreibung in der aktuellen Projektdokumentation und den Spieltexten.
- **[Simulation]** Ergebnisse meiner ausgeführten Bot-Simulationen.
- **[Markt]** Genrekenntnis und überprüfte Steam-Informationen.
- **[Vermutung]** Erwartung, die durch menschliche Playtests bestätigt werden muss.

---

# 3. Die Grundidee

## Ein Eiswagen ist eine ausgezeichnete Wahl

**Bewertung 9/10**

**[Text, Bild, Markt]**

Ein Koop-Survivors-like mit einem gemeinsam gesteuerten Fahrzeug ist bereits eine interessante Idee. Die Wahl des Eiswagens macht das Konzept wesentlich stärker.

Ein gewöhnlicher Panzer, ein gepanzertes Auto oder ein postapokalyptischer Monstertruck würde unmittelbar bekannte Erwartungen bedienen. Der Eiswagen erzeugt dagegen einen Widerspruch, der neugierig macht.

Warum kämpfen wir mit einem Eiswagen gegen Gartenzwerge? Warum müssen wir währenddessen Eis verkaufen? Warum interessiert sich unsere Chefin immer noch für die Kundenzufriedenheit?

Das versteht man unmittelbar als absurden Humor.

Der Eiswagen bringt außerdem etwas mit, das vielen Indie-Spielen fehlt. Seine thematischen Eigenschaften lassen sich direkt in Spielmechaniken übersetzen.

| Eigenschaft | Spielmechanik |
|---|---|
| Eisverkauf | Kundenaufträge |
| Verschiedene Eissorten | Gegnertypen und Bestellungen |
| Eis schmilzt | Zeitlich begrenzte Trinkgeld-Kette |
| Eiswagenmusik | Kunden und Gegner anlocken |
| Verkaufsklappe | Richtungsabhängiger Schadensbonus |
| Kühlung | Waffenmechanik |
| Eiswaffeln | Rotierende Waffen |
| Lieferdienst | Etappenziele |
| Der Kunde ist König | Finalboss |

Das ist gutes thematisches Game-Design.

**Ich würde das Setting unter keinen Umständen mehr wechseln.** Die Fahrschule eignet sich hervorragend als zusätzlicher Wagen. Als Hauptidentität ist der Eiswagen stärker.

## Der eigentliche Verkaufsgrund

Der bisherige Vergleich mit Megabonk ist intern als Orientierung brauchbar. Für die Vermarktung würde ich ihn zurückstellen.

Die stärkere Beschreibung lautet für mich:

> Ihr liefert Eis während der Apokalypse. Einer fährt, einer schießt. Und die Chefin erwartet trotzdem fünf Sterne.

Das vermittelt Fahrzeug, Koop, Humor und Spielziel in wenigen Sekunden.

---

# 4. Der Koop-Kern

## Das größte Potenzial des gesamten Spiels

**Bewertung des Konzepts 9/10**  
**Bewertung der gegenwärtigen Rollenverteilung 7/10**

**[Text, Simulation, Vermutung]**

Die entscheidende Qualität eines asymmetrischen Koop-Spiels ist die gegenseitige Abhängigkeit.

Ein Spiel kann zwei Personen permanent beschäftigen und sich trotzdem erstaunlich einsam anfühlen. Das passiert, wenn beide unabhängig voneinander ihre Aufgaben erledigen.

Bei Zwei am Steuer sehe ich inzwischen mehrere Mechaniken, die tatsächlich gemeinsames Handeln verlangen.

### Besonders gelungen

- Der Fahrer schafft durch seine Positionierung die Schussmöglichkeiten.
- Der Schütze kann Gegner einfrieren, die der Fahrer anschließend zerschmettert.
- Der Fahrer lädt Gegenstände auf, die der Schütze werfen kann.
- Beide bestimmen gemeinsam den Build.
- Die Eiskugel wird durch unterschiedliche gemeinsame Leistungen aufgeladen.
- Der Schütze kann über die Wahl eines Kunden die Fahrtrichtung beeinflussen.
- Beide können sich durch einen koordinierten Dachsprung retten.

Gerade die Kunden auf unterschiedlichen Seiten des Wagens sind eine wertvolle Verbesserung.

Dadurch kann folgende Situation entstehen.

> „Ich hab Pistazie drin, fahr rechts!“  
> „Rechts ist alles voll!“  
> „Bimmel, dann kommt er zu uns!“  
> „Mach die Eiskugel bereit!“

**[Vermutung]** Solche kurzen Gespräche könnten die eigentliche Attraktion des Spiels werden.

## 4.1 Der Fahrer

Der Fahrer hat die für mein Empfinden intuitivere Rolle.

Er kontrolliert ein Objekt, dessen Bewegung beide Spieler unmittelbar sehen und spüren. Er entscheidet über die Strecke, Geschwindigkeit, Gefahren, Positionierung und Fluchtmöglichkeiten.

Seine Aktionen erzeugen große sichtbare Auswirkungen.

- Ein guter Drift räumt Platz frei.
- Ein Turbo durchbricht die Horde.
- Eine falsche Kurve bringt beide in Schwierigkeiten.
- Eine geschickte Route rettet eine Lieferung.

Das ist eine gute Grundlage für ein befriedigendes Spielgefühl.

### Mein Risiko beim Fahrer

**[Vermutung]** Auf der offenen Strandpromenade könnte sich eine besonders effiziente Fahrweise herausbilden, die sich über längere Zeit wenig verändert.

Eine große Kreisbewegung mit gelegentlichen Ausflügen zu Kunden und Lieferstopps könnte spielerisch ausreichen, obwohl das System wesentlich mehr Möglichkeiten bietet.

Deshalb halte ich die abwechslungsreichen Hindernisse, Durchfahrten und späteren Biome für wichtig.

Der Fahrer braucht regelmäßig Situationen, in denen eine andere Fahrweise sinnvoll wird.

---

## 4.2 Der Schütze

Hier sehe ich das größere Designproblem.

Der Schütze soll zählen, zielen, reagieren, priorisieren und kommunizieren.

| Aufgabe | Beanspruchung |
|---|---|
| Hauptwaffe zielen | permanent |
| Gegner priorisieren | permanent |
| Eissorten erkennen | häufig |
| Eissorte wechseln | häufig |
| Kunden erkennen | regelmäßig |
| Kunden bedienen | regelmäßig |
| Überhitzung beobachten | häufig |
| Aktiv nachladen | häufig |
| Greifhaken einsetzen | situativ |
| Gegenstände auswählen und werfen | situativ |
| Sonderwaffe auslösen | situativ |
| Boss-Schwachstellen beachten | situativ |
| Strecke mit dem Fahrer abstimmen | regelmäßig |
| Sonderkarten koordinieren | situativ |

Das ist für ein bewusst zugängliches Koop-Spiel sehr viel.

Der Spieler mit weniger Erfahrung könnte ausgerechnet auf dem vermeintlich einfacheren Schützenplatz landen und dort völlig überfordert sein.

### Mein wichtigster Befund aus den Simulationen

**[Simulation]**

Ich habe den aktuellen Stand mit dem anfänglichen Kartenpool jeweils mit und ohne Überhitzung simuliert. Jede Variante enthielt elf unterschiedliche Spielweisen mit jeweils 16 Runden.

Die folgenden Werte stammen ausschließlich aus diesen Bots.

| Messwert für das kompetente Bot-Duo | Mit Überhitzung | Ohne Überhitzung |
|---|---:|---:|
| Durchschnittliche Überlebenszeit | 7,4 Min. | 8,6 Min. |
| Median der Überlebenszeit | 7,64 Min. | 7,62 Min. |
| Abschüsse pro Runde | 2.358 | 3.392 |
| Durchschnittliches Level | 22,8 | 24,1 |
| Bediente Kunden pro Runde | 40,6 | 44,4 |
| Beste Kette im Durchschnitt | 15,3 | 14,9 |
| Schlussbestellungen erfolgreich | 0 von 16 | 3 von 16 |
| Sortenwechsel pro Minute | 44,6 | 50,1 |

Der interessante Wert ist für mich insbesondere die Häufigkeit der Sortenwechsel.

**Der Bot wechselt im durchschnittlichen Spielverlauf ungefähr alle 1,35 Sekunden die Eissorte.**

In einer normalen simulierten Runde kamen durchschnittlich 329 Sortenwechsel und rund 34 Überhitzungen zusammen.

Ein Bot empfindet dabei weder Stress noch Frustration. Menschen schon.

Der Vergleich zeigt auch, warum ich keine vorschnelle Balanceänderung allein anhand der durchschnittlichen Überlebenszeit empfehlen würde. Beide Varianten haben nahezu denselben Median. Drei sehr lange erfolgreiche Runden beeinflussen den Durchschnitt ohne Überhitzung erheblich.

### Meine konkrete Empfehlung

Ich würde drei Varianten mit Menschen gegeneinander testen.

| Variante | Einstellung |
|---|---|
| A | Heutiger Stand |
| B | Eissorten bleiben, Überhitzung entfällt |
| C | Eissorten bei normalen Gegnern optional, bei Kunden weiterhin entscheidend |

**Mein Favorit ist zunächst Variante B.**

Das aktive Nachladen könnte später als optionale leistungsstarke Karte zurückkehren. Dann entscheiden sich erfahrene Spieler bewusst für zusätzliche Komplexität.

Außerdem würde ich den Unterschied zwischen richtiger und falscher Eissorte überprüfen. Doppelter Schaden gegenüber halbem Schaden bedeutet effektiv einen Faktor vier.

Das ist eine enorme Konsequenz für die falsche Auswahl.

Für normale Gegner würde ich zunächst einen kleineren Vorteil der richtigen Sorte testen. Bei Kunden und besonderen Gegnern darf die Sortenwahl wesentlich wichtiger bleiben.

---

# 5. Spielgefühl und Fahrzeugsteuerung

**Bewertung 7/10, mit erheblichem Playtest-Vorbehalt**

## Was ich im Spiel beobachtet habe

**[Spiel]**

Der Wagen reagiert nachvollziehbar auf Beschleunigung, Lenkung und Drift. Die Bewegung vermittelt erkennbar das Gefühl eines Fahrzeugs mit Schwung und einer gewissen Trägheit.

Ich konnte den Eiswagen querstellen, beschleunigen, durch die Strandumgebung bewegen, den Drift-Turbo auslösen und im laufenden Spiel Aufwertungen wählen.

Die sichtbare Bewegung des Fahrzeugs unterscheidet sich ausreichend von einer gewöhnlichen Survivors-Figur.

Das ist entscheidend. Würde der Wagen sofort in jede beliebige Richtung gleiten, wäre ein wesentlicher Teil der Spielidee verloren.

### Was bereits funktioniert

- Der Wagen ist als Mittelpunkt des Geschehens schnell auffindbar.
- Die Drehung des Fahrzeugs ist visuell nachvollziehbar.
- Der Turbo erzeugt einen sichtbaren Geschwindigkeitsunterschied.
- Die sichtbaren Schäden vermitteln den Zustand des Wagens.
- Die automatische Schützenfunktion im entspannten Solo-Modus arbeitet erkennbar mit.

### Wo ich Schwierigkeiten gesehen habe

Im Hof konnte ich an der Kartonbarriere vorbeikommen beziehungsweise sie überwinden, während die Drift-Aufgabe weiterhin offen war. Das eigentliche Tutorialziel war damit für mich weniger eindeutig als die räumliche Situation.

In einer späteren Szene blieb ich mit der Fahrzeugfront an Strandmobiliar hängen. Der Grund für das Abbremsen war aus der Spielperspektive nicht sofort eindeutig.

Ob das im normalen Spielbetrieb regelmäßig passiert, kann ich aus meinem kurzen Test nicht ableiten.

### Das wichtigste Qualitätsmerkmal

Das Fahrzeug muss sich schon ohne Gegner gut fahren lassen.

Ich würde dafür einen eigenen Test durchführen. Ein fremder Spieler bekommt drei Minuten lang nur den Eiswagen, ein paar Rampen, Zäune, Poller und Hindernisse.

Folgende Beobachtungen wären entscheidend.

- Versucht er freiwillig zu driften?
- Wiederholt er einen gelungenen Sprung?
- Fährt er absichtlich knapp an Hindernissen vorbei?
- Experimentiert er mit dem Turbo?
- Kann er abschätzen, wo der Wagen nach einer Kurve landet?

Wenn das funktioniert, trägt die Fahrzeugsteuerung einen erheblichen Teil des Spiels von allein.

---

# 6. Die einzelnen Kernmechaniken

| Mechanik | Urteil | Empfehlung |
|---|---:|---|
| Drift und Turbo | **9/10** | Unbedingt erhalten und weiter verfeinern |
| Rammen | **9/10** | Als zentrale Kampfmechanik behandeln |
| Greifhaken | **9/10** | Stärker ins Zentrum rücken |
| Dachsprung | **9/10** | Als Wiedererkennungsmerkmal ausbauen |
| Bimmel | **10/10** | Eine der besten Ideen im Spiel |
| Trinkgeld-Kette | **9/10** | Noch deutlicher zum Hauptziel machen |
| Kundenbestellungen | **8,5/10** | Beibehalten und besser lesbar machen |
| Überhitzung | **5/10** | Als Erstes gegen eine einfachere Variante testen |
| Treibstoff | **6/10** | Nutzen im menschlichen Test überprüfen |
| Kapitän und Veto | **8/10** | Beibehalten, verständlicher vermitteln |
| Teamgeist-Bonus | **6/10** | Einfluss auf die gemeinsame Entscheidung testen |
| Gemeinsame Sonderkarten | **8/10** | Timing großzügiger gestalten |
| Automatischer Rollentausch | **6/10** | Optional machen oder besser ankündigen |
| Tagesaufträge | **7/10** | Menge und Sichtbarkeit reduzieren |

## 6.1 Die Bimmel

**[Text, Simulation]**

Für mich ist die Bimmel die eleganteste Einzelmechanik des Spiels.

Sie hat einen unmittelbar verständlichen Zusammenhang mit dem Fahrzeug. Sie lockt Kundschaft an, erhöht die Verdienstmöglichkeiten und macht gleichzeitig die Gegner gefährlicher.

Damit erzeugt eine einzige Taste eine Risikoentscheidung.

Das ist genau die Art von Mechanik, von der Zwei am Steuer mehr profitieren kann.

Ich würde die Bimmel bereits im ersten Durchlauf zugänglich machen. Im aktuellen lokalen Einstieg wird sie erst später eingeführt. Dadurch lernen neue Spieler eines der charakteristischsten Elemente womöglich erst kennen, nachdem sie sich bereits für oder gegen eine zweite Runde entschieden haben.

## 6.2 Der Greifhaken

Der Greifhaken besitzt das Potenzial, aus einem guten Spiel ein außergewöhnliches Spiel zu machen.

Das Werfen von Fässern, das Umdrehen gepanzerter Gegner und vor allem das gemeinsame Schwingen um einen Poller sind wesentlich interessanter als eine weitere automatische Waffe.

Ich würde dafür sorgen, dass der Spieler regelmäßig an Orten vorbeikommt, an denen er diese Möglichkeiten erkennt.

Ein besonders guter Anwendungsfall wäre eine bewusst platzierte Hafenkurve mit einem gut sichtbaren Poller und einer herannahenden Horde.

**[Vermutung]** Ein vom Schützen eingeleiteter Schwung, bei dem der Fahrer das Heck durch eine Gegnergruppe schleudert, könnte einer der besten Momente des gesamten Spiels sein.

## 6.3 Der Dachsprung

Das Konzept ist hervorragend. Die Verbindung von Rollenwechsel, Rettungsaktion, Unverwundbarkeit und Schockwelle macht den Wechsel selbst zu einer Belohnung.

Ich würde allerdings darauf achten, dass auch Zuschauer verstehen, was gerade passiert.

Dafür braucht es deutlich erkennbare Spielerfarben, sichtbare Figuren oder Rollenmarker während des Sprungs und eine eindeutige Rückmeldung nach der Landung.

Der Spieler muss unmittelbar wissen, welche Taste jetzt seine neue Hauptaufgabe steuert.

## 6.4 Automatischer Rollentausch

Hier bin ich skeptischer.

Zwei Spieler wählen ihre Rollen häufig bewusst nach ihren Fähigkeiten. Vielleicht fährt eine Person sehr gerne, während die andere gerne zielt und weniger Erfahrung mit Fahrzeugsteuerung hat.

Ein erzwungener Wechsel kann genau diese gute Rollenverteilung zerstören.

Besonders kritisch finde ich den Wechsel am ersten Tor einer Slalom-Durchfahrt. Die schwierigere Fahraufgabe beginnt ausgerechnet in dem Moment, in dem eine andere Person die Kontrolle übernimmt.

**Meine Lösung wäre eine Einstellung vor der Runde.**

- Automatischer Wechsel an Lieferstopps
- Wechsel nur nach gemeinsamer Bestätigung
- Freie Rollenwahl ohne automatischen Wechsel

Den freiwilligen Dachsprung würde ich in allen Varianten erhalten.

---

# 7. Der Rundenablauf

**Bewertung 8/10**

**[Text, Spiel, Simulation]**

Die grundsätzliche Dramaturgie ist gut.

| Abschnitt | Spielerisches Ziel | Meine Einschätzung |
|---|---|---|
| Hof | Fahrzeug und Zusammenarbeit kennenlernen | Sinnvoll, mit Wiederholungsrisiko |
| Minute 0–4 | Aufbau, erste Kunden, erste Aufwertungen | Gute Einführung |
| Erster Lieferstopp | Zone verteidigen und Ressourcen auffüllen | Klarer Zwischenhöhepunkt |
| Minute 4–7 | Build entwickeln und Gegnerdruck steigern | Klassische Genre-Stärke |
| Minute 7 | Riesen-Strandkorb-Krabbe | Wichtiger Könnenstest |
| Weitere Stopps | Durchfahrt und Belohnungsentscheidung | Gute Abwechslung |
| Minute 12–14 | Vorbereitung auf den Abschluss | Potenziell sehr stark |
| Minute 14–15 | Biom-Boss und Schlussbestellung | Eigenständiger Höhepunkt |
| Rundenende | Rang, Trinkgeld, Fehleranalyse | Gute Grundlage für die nächste Runde |

## Sind 15 Minuten richtig?

Ja.

Für ein Zwei-Personen-Spiel halte ich 15 Minuten für eine gute Zielgröße.

Zwei vollständige Runden passen grundsätzlich in einen überschaubaren gemeinsamen Spieleabend. Ein früher Fehlschlag ist verkraftbar. Gleichzeitig reicht die Zeit für einen deutlichen Machtzuwachs.

Was ich messen würde, ist die tatsächliche Dauer einschließlich Hof, Briefing, Kartenwahl, Unterbrechungen und Ergebnisbildschirm.

Eine nominelle 15-Minuten-Runde kann sich deutlich länger anfühlen.

## Das Problem der ersten Runde

**[Simulation]**

In meinem Durchlauf mit dem anfänglichen Kartenpool erreichte das kompetente Bot-Duo im Durchschnitt nach 7,4 Minuten das Wrack.

14 der 16 Runden erreichten mindestens Minute sieben. In lediglich zwei Runden wurde überhaupt ein Boss besiegt. Keine dieser 16 Runden erreichte die Schlusslieferung.

Das beweist keine überhöhte Schwierigkeit für Menschen. Die Simulation bildet einige wichtige Fahr- und Koop-Möglichkeiten nur eingeschränkt ab.

Es ist trotzdem ein Warnsignal.

Wenn menschliche Anfänger ebenfalls häufig am ersten Boss scheitern, werden sie wesentliche Teile des interessantesten Rundenablaufs lange gar nicht erleben.

Ich würde die erste erfolgreiche Lieferung und die erste Evolution als besonders wichtige Meilensteine behandeln.

## Der Final-Sprint

Die Schlusslieferung ist wesentlich interessanter als ein bloß ablaufender Timer.

Die Entscheidung zwischen Bosskampf und sofortiger Lieferung gibt unterschiedlichen Teams verschiedene Möglichkeiten, das Ende anzugehen.

Das Problem liegt in der Entscheidungsmotivation.

**[Vermutung]** Wenn die sofortige Lieferung zuverlässig zum Sieg führt und der Boss hauptsächlich zusätzliche Punkte bringt, werden normale Spieler den Boss häufig ignorieren. Nur Spieler, die gezielt hohe Punktzahlen verfolgen, werden das zusätzliche Risiko eingehen.

Der neue Kettenbonus des Bosses hilft dabei.

Ich würde zusätzlich eine überzeugende sichtbare Belohnung schaffen. Beispielsweise könnte der besiegte Boss den Weg zum Schlusskunden kurzzeitig freiräumen oder eine besonders wertvolle Lieferung ermöglichen.

---

# 8. Builds, Karten und Wiederspielwert

**Bewertung 7/10**

Hier sehe ich den größten langfristigen Entwicklungsbedarf innerhalb des Survivors-like-Genres.

**[Text, Spiel]**

Im aktuellen Stand finde ich 29 Kartendefinitionen einschließlich Evolutionen. Es existieren unterschiedliche Kategorien, sechs mögliche Waffenpositionen beziehungsweise Waffen und zwei ausgearbeitete Waffen-Evolutionen.

Das reicht für eine interessante Demo.

Für viele Dutzend Stunden Wiederspielwert erscheint mir das gegenwärtige Build-System noch zu schmal.

## Was bereits gut ist

Die Kompromiss-Karten passen hervorragend zu einem Koop-Spiel.

Beispiele wie das offene Verdeck, der schwere Unterboden und der überladene Kondensator erzeugen tatsächlich Gesprächsbedarf.

Eine Person gewinnt einen erheblichen Vorteil, während das gesamte Team mit den Folgen umgehen muss.

Auch der Rammbock-Nachlader ist eine gute Idee. Der Fahrer kann durch seine Leistung die Angriffsmöglichkeiten des Schützen verbessern.

## Was mir fehlt

Stärkere Veränderungen der Spielweise während einer einzelnen Runde.

Viele Karten erhöhen momentan Schaden, Frequenz, Reichweite oder Ressourcen. Diese klassischen Verbesserungen werden benötigt. Die besonders erinnerungswürdigen Builds entstehen aber durch Veränderungen der Spielregeln.

Ich würde folgende mögliche Build-Richtungen ausbauen.

| Build | Spielerfantasie |
|---|---|
| Drift-Build | Eine durchgehende brennende Spur hinter dem Fahrzeug hinterlassen |
| Rammbock-Build | Durch Gegnergruppen brechen und dadurch immer stärker werden |
| Frost-Build | Ganze Gruppen einfrieren und mit der Stoßstange zerschmettern |
| Greifhaken-Build | Gegner und Gegenstände als Hauptwaffen verwenden |
| Lieferdienst-Build | Besonders viele Kunden bedienen und daraus Kampfkraft gewinnen |
| Bimmel-Build | Gegner absichtlich zu gefährlichen Gruppen bündeln |
| Explosions-Build | Kettenreaktionen aus Fässern, Böllern und geworfenen Objekten auslösen |

Das sind Vorschläge für Weiterentwicklungen vorhandener Systeme.

### Meine Priorität

Ich würde vor einem achten Fahrzeug zunächst die bestehenden Waffen und Mechaniken um weitere Evolutionen erweitern.

Mindestens jede zentrale Waffe sollte langfristig die Möglichkeit haben, ihren Charakter deutlich zu verändern.

## Die Häufigkeit der Kartenwahl

**[Simulation]**

Aus den einzelnen simulierten Runden ergibt sich beim kompetenten Duo im Median ungefähr ein Levelaufstieg je 19 Sekunden Spielzeit. Zusätzliche Karten durch Lieferstopps kommen noch hinzu.

Die Bots bilden die menschliche Bedenkzeit nicht realistisch ab.

Für ein Koop-Spiel ist das ein wichtiger Punkt. Bei jeder Kartenauswahl müssen zwei Personen ihr aktuelles Vorhaben unterbrechen, die Angebote lesen und eine Entscheidung treffen.

Die erste unbegrenzte Kartenwahl und die einstellbare Bedenkzeit sind deshalb richtige Entscheidungen.

Ich würde trotzdem testen, ob weniger häufige, dafür stärkere Aufwertungen den Spielfluss verbessern.

### Kapitäns-Token und Veto

Beides würde ich behalten.

Den Teamgeist-XP-Bonus würde ich dagegen kritisch prüfen. Er könnte dazu führen, dass der weniger dominante Spieler regelmäßig einfach dieselbe Karte auswählt wie sein Partner.

Dann belohnt das Spiel Zustimmung, obwohl eine Auseinandersetzung über den besten Build eigentlich interessanter wäre.

---

# 9. Die sieben Fahrzeuge

**Bewertung des Fuhrparks 9/10**

Sieben Fahrzeuge mit verschiedenen Fahreigenschaften, Schussrichtungen, Aufgaben und Sonderwaffen sind für ein Spiel dieser Größe bereits ein beachtlicher Umfang.

Die automatisierten fahrzeugspezifischen Spielszenarien liefen bei mir erfolgreich durch. Die folgenden Einzelnoten bewerten die jeweilige Designidee. Das menschliche Fahrgefühl der sechs zusätzlichen Wagen konnte ich nicht selbst abschließend prüfen.

| Fahrzeug | Bewertung | Urteil |
|---|---:|---|
| Eiswagen | **9,5/10** | Beste Gesamtidee und ideale Hauptfigur |
| Pizza-Roller | **9/10** | Hervorragende asymmetrische Zusammenarbeit |
| Hochzeitslimousine | **9/10** | Sehr eigenständige Fahr- und Kampfweise |
| Fahrschulwagen | **8,5/10** | Enormes Comedy-Potenzial |
| Müllwagen | **8/10** | Gute Identität, anspruchsvolle Nebenaufgabe |
| Feuerwehr | **7,5/10** | Gute Physikidee, fragwürdige Pumpmechanik |
| Rasenmäher-Traktor | **7/10** | Angenehme Abwechslung, schwächere Schützenfantasie |

## Eiswagen

Der richtige Einstiegswagen.

Rundumfeuer erleichtert den Einstieg, während der Bonus aus der rechten Klappe erfahrene Duos zu besserer Positionierung motiviert.

Er sollte dauerhaft das Gesicht des Spiels bleiben.

## Pizza-Roller

Mein Favorit unter den zusätzlichen Fahrzeugen.

Der seitliche Schussbereich führt zu einer unmittelbaren räumlichen Zusammenarbeit. Der Fahrer muss den Beiwagen zur richtigen Seite ausrichten. Der Schütze entscheidet zwischen Lieferung und offensivem Einsatz der Pizza.

Das Abkühlen und Abfangen der Pizza erzeugt natürliche Entscheidungen.

Der Wagen verändert die Fahrweise und die Aufgaben des zweiten Spielers gleichzeitig. Genau so sollte ein neues Fahrzeug funktionieren.

## Hochzeitslimousine

Die Kombination aus langem Fahrzeug, Heckfeuer, Dosenkette und Brautstrauß ist sehr einfallsreich.

Der Fahrer muss an seinen Zielen vorbeifahren, damit der Schütze sie anschließend erreichen kann. Das unterscheidet den Wagen erheblich vom Eiswagen.

Die Limousine wäre einer meiner wichtigsten Trailer-Kandidaten.

## Fahrschulwagen

Der wahrscheinlich lustigste Wagen für Freunde und Streamer.

Ein Beifahrer, der Anweisungen gibt und selbst bremsen kann, besitzt enormes Potenzial für soziale Komik.

Allerdings kann das Doppelpedal auch absichtlich oder versehentlich Frustration erzeugen.

Die neuen Abzweigungsaufgaben gefallen mir, weil der Fahrer dabei eigene Entscheidungen treffen kann.

Ich würde den Fahrschulwagen als besonderen Chaos-Wagen positionieren und vor der Veröffentlichung intensiv mit unterschiedlich erfahrenen Paaren ausprobieren.

## Müllwagen

Thematisch sehr gut.

Die Beschränkung auf den vorderen Schussbereich ist sinnvoll. Das Sortieren des Mülls könnte allerdings zu einer repetitiven Pflichtaufgabe werden.

Der Schütze muss gleichzeitig kämpfen, das Fahrzeugumfeld beobachten und Müll trennen.

Hier möchte ich insbesondere sehen, wohin der Spieler schaut. Verbringt er einen großen Teil der Zeit mit dem Förderband, verliert er möglicherweise den Bezug zum eigentlichen Kampf.

## Feuerwehr

Das Wegschieben von Gegnern mit Wasser finde ich wesentlich interessanter als das rhythmische Pumpen.

Ich würde dem Schützen eine Entscheidung über die Verwendung des Wasserdrucks geben.

- Breiter Strahl zum Freiräumen.
- Konzentrierter Strahl gegen einzelne gefährliche Gegner.
- Druck aufbauen für einen besonders starken Stoß.
- Löschen von Brandherden zugunsten langfristiger Sicherheit.

Ein rhythmischer Tastendruck kann ein Element davon sein. Als zentrale Beschäftigung würde er mir zu eintönig werden.

## Traktor

Der Traktor liefert eine gute Fahrerfantasie. Durch die Horde zu mähen, ist unmittelbar verständlich.

Seine Schützenaufgabe wirkt schwächer. Den Grasfangkorb rechtzeitig zu entleeren, ist überwiegend Ressourcenverwaltung.

Interessanter wäre eine Entscheidung zwischen sofortigem Mulchauswurf, einer komprimierten Heuballenattacke und dem Aufbewahren für eine Lieferung.

---

# 10. Biome und Leveldesign

**Bewertung 8/10**

**[Bild, Text]**

Die fünf Biome sind eine der größeren Stärken des Projekts. Sie unterscheiden sich in ihren fahrerischen Anforderungen.

| Biom | Bewertung | Wichtigster spielerischer Unterschied |
|---|---:|---|
| Strandpromenade | 7,5/10 | Offene Bewegungsfreiheit und unterschiedliche Untergründe |
| Campingplatz | 8/10 | Engere Fahrwege und explosive Gegenstände |
| Kleingartenkolonie | 8,5/10 | Abkürzungen durch Hecken und räumliche Orientierung |
| Seebrücke und Hafen | 9/10 | Schmale Stege, Wasser und Ankerpunkte |
| Vulkan-Freizeitpark | 8,5/10 | Gefahrenflächen, Rampen und riskante Streckenwahl |

## Strandpromenade

Als erstes Biom geeignet, aber ausgerechnet die erste Spielszene könnte visuell stärker sein.

In meinen Aufnahmen war zeitweise sehr viel Sand und vergleichsweise wenig Küstenidentität zu sehen.

Die Strandpromenade ist erkennbar, sobald Wasser, Sonnenschirme, Strandkörbe, Buden und Stege ins Bild gelangen.

Ich würde die Startposition so wählen, dass bereits das erste reguläre Spielbild gleich mehrere dieser Elemente enthält.

Ein Screenshot nach fünf Sekunden sollte eindeutig nach Strandurlaub aussehen.

## Campingplatz

Die vielen Gegenstände und begrenzten Wege ergeben einen guten Kontrast zum Strand.

Gasflaschen, Wohnwagen und Dixi-Klos passen hervorragend zum Greifhaken und zum Humor.

Hier würde ich die Interaktion mit der Umgebung stärker betonen. Wer einen Campingplatz besucht, sollte nach der Runde mindestens eine Geschichte über eine völlig eskalierte Gasflaschenexplosion erzählen können.

## Kleingartenkolonie

Die Kombination aus engen Wegen, Hecken und zerstörbaren Abkürzungen ist gut.

In der Übersicht wirken manche Bereiche allerdings sehr regelmäßig und geometrisch. Dadurch könnten sich verschiedene Abschnitte während der Fahrt ähnlich anfühlen.

Ich würde einzelne besonders auffällige Parzellen als Orientierungspunkte gestalten. Ein riesiger Gartenzwerg, eine übertriebene Gartenparty oder ein völlig verwilderter Wettbewerbsrasen würden dazu passen.

## Hafen

Für mich das stärkste Biom.

Die schmalen Wege verändern die Bedeutung der Fahrzeugsteuerung. Wasser macht Fehler nachvollziehbar. Poller ermöglichen besondere Manöver. Container können Orientierung und Hindernisse zugleich sein.

Hier kann die Zusammenarbeit zwischen Fahrer und Schütze besonders gut zur Geltung kommen.

Der Hafen gehört für mich unbedingt zum Early-Access-Start.

## Vulkan-Freizeitpark

Ein geeigneter Abschluss.

Die dunkleren Bodenflächen, orangefarbene Lava und blauen Beschleunigungsfelder erzeugen eine deutlich andere visuelle Stimmung. Der Vergnügungspark bietet eine nachvollziehbare Erklärung für extreme Rampen und Hindernisse.

Ich würde hier darauf achten, dass die vielen Gefahren nicht gleichzeitig die Fahrwege, den Boss und die Schlussbestellung unlesbar machen.

---

# 11. Gegner und Bosse

**Bewertung 8/10**

Die Gegnerauswahl ist funktional durchdacht.

Mir gefällt, dass unterschiedliche Gegnertypen unterschiedliche Antworten verlangen.

- Möwen entziehen sich dem normalen Rammen.
- Krabben verlangen Positionierung oder den Greifhaken.
- Böller-Zwerge verändern den Umgang mit dicht gedrängten Gruppen.
- Klammer-Kraken beschäftigen den Schützen unmittelbar mit dem Fahrzeug.
- Spucker gefährden die Sicht und damit die Arbeitsfähigkeit des Teams.
- Der Inspektor verbindet das Versäumnis einer Lieferung mit der Spielwelt.

Das ist wesentlich interessanter als eine reine Steigerung von Lebenspunkten und Laufgeschwindigkeit.

## Die Bossideen

| Boss | Urteil |
|---|---|
| Riesen-Strandkorb-Krabbe | Sehr guter erster Test für gemeinsame Positionierung |
| König der Möwen | Verständliches Ausweichen und anschließendes Bestrafen |
| Grillkönig | Sehr gute Verbindung zwischen Umgebung, Greifhaken und Bossmechanik |
| Zwergenkönig | Sinnvolle Zielpriorisierung durch die Leibgarde |
| Hafenkrake | Gute Verbindung zwischen engem Terrain und Fahrzeuggefährdung |
| Vulki | Interessante Zustandsmechanik mit Abkühlung |
| Der Kunde | Thematisch hervorragender Abschluss |

### Der Kunde ist König

Das ist einer der besten Einfälle des gesamten Spiels.

Die Bestellung des Finalbosses, seine Reklamation, die verschränkten Arme, die Papierkrone und die Möglichkeit, ihn mit der Bimmel zu beeinflussen, passen zur gesamten Spielwelt.

Ich würde diesen Boss in der Vermarktung lediglich andeuten.

Ein riesiger Schatten, ein Funkspruch der Chefin und die Meldung „Der Kunde möchte persönlich mit euch sprechen“ reichen vollkommen aus.

### Mein Verbesserungsvorschlag für die Bosse

Die Krabbe ist als wiederkehrender Zwischenboss verständlich. Wenn dieselbe Krabbe in jedem Biom zur selben Zeit auftaucht, könnte sie allerdings schnell zu einer Pflichtübung werden.

Langfristig würde ich pro Biom einen eigenen Zwischenboss oder mehrere alternative Zwischenereignisse einführen.

Das wäre für mich wertvoller als ein weiterer vollständiger Spielmodus.

---

# 12. Optik und Lesbarkeit

**Optische Richtung 7/10**  
**Lesbarkeit 5,5/10**

Hier möchte ich besonders konkret werden, weil ich den aktuellen Stand tatsächlich sehen konnte.

## 12.1 Der Grafikstil

**[Bild]**

Die Voxel-Modelle, kräftigen Farbflächen und niedrig aufgelösten Texturen passen zum Spiel.

Der rosa Eiswagen ist aus der Vogelperspektive gut wiederzuerkennen. Die riesige Eistüte auf dem Dach vermittelt die Fahrzeugidentität sofort. Auch die unterschiedlichen Umgebungen besitzen erkennbare Farbwelten.

Der Humor profitiert von dieser bewusst einfachen grafischen Sprache.

Ich würde den Stil beibehalten.

Eine realistischere Darstellung würde den Produktionsaufwand erhöhen und einen Teil der komischen Wirkung verlieren.

### Was mir noch fehlt

Eine stärkere individuelle Handschrift innerhalb des Voxel-Stils.

In manchen Aufnahmen wirken die Umgebung und besonders die Gebäudeflächen sehr zweckmäßig. Der Eiswagen besitzt mehr Persönlichkeit als große Teile seiner Umgebung.

Ich würde deshalb gezielt wiederkehrende gestalterische Merkmale entwickeln.

- Übertriebene Werbeschilder des Lieferdienstes.
- Wiedererkennbare Firmenfarben.
- Schiefe, leicht absurde Proportionen.
- Eigenwillige Produktmarken.
- Witzige Ortsnamen und Beschilderungen.
- Besonders charakteristische Silhouetten großer Objekte.

Die vorhandene [Art-Bible](https://github.com/seb-nsu/Two-behind-the-wheel/blob/main/docs/ART-BIBLE.md) ist eine gute Grundlage.

## 12.2 Das HUD ist momentan ein echtes Problem

**[Spiel, Bild]**

In meinen aktuellen Aufnahmen konnte ich gleichzeitig beziehungsweise eng übereinander folgende Informationen sehen.

- Fahrzeug-Lebenspunkte
- Tank
- Level und Erfahrung
- Dachsprung
- Geschwindigkeit
- Waffen und Aufwertungen
- Timer
- Etappe
- Sonderwaffenladung
- Kettenmultiplikator
- Tagesaufträge
- Bimmel
- Funkmeldungen
- Sortenauswahl
- Waffenhitze
- Minikarte
- Zielmarkierungen
- Bossinformationen
- Einsteiger-Tipps
- Ereignismeldungen

Die Entwickleranzeigen am Bildschirmrand rechne ich dabei ausdrücklich nicht als gestalterischen Mangel an.

Das Problem besteht auch ohne diese Anzeigen.

### Konkrete Beobachtungen

**[Spiel]** Beim Start der ersten Schicht lagen der Solo-Einsteigerhinweis und die große Erklärung zur ersten Schicht gleichzeitig im oberen zentralen Sichtbereich.

**[Bild]** In der Boss-Szene lagen Bossleiste, Schwachstellenhinweis und ausblendende Ping-Texte übereinander beziehungsweise sehr dicht am Bossmodell.

**[Bild]** Beim Schlusskunden konkurrierten Bossleiste, Entfernung zum Kunden, Wartezeit und Bossanweisung um denselben Bereich.

**[Spiel]** Bei der Karte Turbo-Modul wurde die Evolution sowohl im Beschreibungstext als auch noch einmal als separater Evolutionshinweis genannt.

**[Spiel]** Trotz aktivem „Solo entspannt“ zeigte eine technische Rollenanzeige weiterhin „Solo-Doppelsteuerung“. Die Automatik funktionierte. Die Bezeichnung war widersprüchlich.

Das sind konkrete Informationsprobleme, unabhängig vom grafischen Feinschliff.

## Meine Empfehlung für die Informationshierarchie

| Priorität | Informationen |
|---|---|
| 1 – jederzeit unmittelbar sichtbar | Fahrzeug, unmittelbare Gefahren, Schussrichtung, aktuelle Bestellung |
| 2 – dauerhaft am Rand | Lebenspunkte, Tank, Erfahrung, Sonderwaffe, Zeit |
| 3 – situationsabhängig | Kette, Boss-Schwachstelle, Zielentfernung, Lieferfortschritt |
| 4 – kurz einblendbar | Tagesaufträge, Funktexte, neue Aufwertungen |
| 5 – Pause und Ergebnis | Detailstatistiken, vollständiger Build, persönliche Leistungen |

Die Spielfeldmitte sollte den gefährlichen Situationen gehören.

Ich würde grundsätzlich nur eine größere zentrale Textmeldung gleichzeitig zulassen. Neue Meldungen können eine niedrigere Priorität verdrängen oder warten.

## 12.3 Farben und Formen

Die zusätzliche Kennzeichnung der Eissorten durch Dreieck, Quadrat und Kreis halte ich für richtig.

In den getesteten Aufnahmen konnte ich die Form am Fahrzeug gut erkennen. Bei den kleinen Gegnern in einer größeren Gruppe ist die Erkennbarkeit deutlich anspruchsvoller.

Ich würde das zwingend mit Spielern prüfen, die eine Farbsehschwäche haben.

Bei einer Spielmechanik, die so häufig zum Sortenwechsel auffordert, entscheidet diese Lesbarkeit direkt über die Spielqualität.

---

# 13. Ton, Musik und Humor

**Bewertung 8/10**

## Die Chefin

**[Text, Audio]**

Ich habe mehrere tatsächliche deutsche und englische Sprachdateien angehört.

Unter anderem diese deutschen Durchsagen.

> „Da geht ein Kunde. Ohne Eis. Mit Bewertung.“

> „Spieler eins, der Wagen ist geleast!“

> „Bremsbeläge sind teuer. Dreißig Sekunden keine Bremse, verstanden?“

Der erste Satz trifft für mich genau den richtigen Humor.

Er ist kurz, benötigt keine Erklärung und verbindet die Spielhandlung mit der absurden Prioritätensetzung der Chefin.

Die gehörte deutsche Stimme funktioniert besser, als ich bei einer synthetisch erzeugten Funkstimme erwartet hätte. Sie ist verständlich, durchsetzungsfähig und besitzt eine erkennbare Haltung.

Einige Betonungen wirken sehr stark gesetzt. Das kann bei den ersten Durchsagen lustig sein und nach vielen Runden anstrengend werden.

### Würde ich eine echte Sprecherin engagieren?

Noch nicht sofort.

Ich würde zunächst mit den vorhandenen Aufnahmen testen, welche Sprüche tatsächlich funktionieren und wie oft die Chefin zu hören sein sollte.

Anschließend würde ich eine kleine Auswahl professionell einsprechen lassen und beide Fassungen mit Spielern vergleichen.

Die Chefin besitzt genügend Potenzial, einer der bekanntesten Bestandteile des Spiels zu werden. Eine gute Sprecherin könnte sich deshalb langfristig lohnen.

## Musik

**[Audio, Text]**

Die angehörte Strandmusik vermittelt eine leichte, sommerliche Stimmung. Die Boss- und späteren Etappenstücke arbeiten mit stärkerem Rhythmus und perkussivem Druck.

Das passt grundsätzlich zur optischen Richtung.

Besonders interessant finde ich die Verbindung zwischen Musik und Spielmechanik, beispielsweise die rhythmisch ausgelöste Lautsprecher-Schockwelle.

Ich würde die Musik noch stärker als Teil der Identität des Spiels behandeln.

Eine kurze, sehr einprägsame Eiswagenmelodie könnte in unterschiedlichen Varianten immer wieder auftauchen.

- Als freundliches Hauptmenü-Thema.
- Als Bimmel im Spiel.
- Als verzerrte Fassung im Bosskampf.
- Als triumphale Variante bei der Schlusslieferung.
- Als kläglich auslaufende Melodie nach einem Wrack.

Das würde dem Spiel akustisch mehr Zusammenhalt geben.

Die vollständige Mischung aus Musik, Schüssen, Sprachchat, Gegnergeräuschen und Funk konnte ich nicht verlässlich beurteilen.

---

# 14. Meta-Fortschritt und Langzeitmotivation

**Bewertung 7,5/10**

Die Firmenzentrale mit Fuhrpark, Werkstatt, Kartenpool, Bestenlisten und Schwierigkeitsstufen ist eine gute Grundlage.

Besonders sinnvoll finde ich folgende Entscheidungen.

- Das Trinkgeld gilt für den gesamten Fuhrpark.
- Neue Wagen verändern die Spielweise.
- Karten können gezielt aus dem Pool genommen werden.
- Die erste erfolgreiche Schlusslieferung kann einen neuen Wagen schenken.
- Die Werkstatt besitzt wenige verständliche Verbesserungen.
- Höhere Schichten führen zusätzliche Regeln ein.

## Das Risiko der Werkstatt

Permanente Verbesserungen sind motivierend. Sie können aber auch dazu führen, dass neue Spieler die ersten Stunden mit einer absichtlich schwachen Fahrzeugversion verbringen.

Ich würde die Basisversion so balancieren, dass ein gutes neues Duo theoretisch die erste Schicht schaffen kann.

Die Werkstatt sollte Fehler verzeihen und unterschiedliche Vorlieben ermöglichen.

## Die Schichten

Die Nachtschicht ist für mich die interessanteste Schwierigkeitserhöhung.

Sie verändert die Wahrnehmung und die Anforderungen an die Zusammenarbeit.

Weniger interessant sind reine Erhöhungen von Gegner-Lebenspunkten oder Schaden.

Weitere denkbare Regeln wären beispielsweise:

- Baustellen verändern während der Runde die Fahrwege.
- Ein besonders anspruchsvoller VIP-Kunde muss beliefert werden.
- Ein Kühlungsdefekt verändert die Kette.
- Ein Abschleppauftrag verlangt zeitweise einen Anhänger.
- Eine Feierabendwelle bringt viele Kunden gleichzeitig.

Solche Regeln erzeugen neue Geschichten und passen zum Setting.

---

# 15. Solo-Modus

**Bewertung 7,5/10**

**[Spiel, Simulation]**

Die Entscheidung für „Solo entspannt“ als Standard ist richtig.

Ich konnte den Wagen steuern, während das Spiel selbstständig zielte, schoss und die Eissorte wechselte.

Damit besitzt das Spiel einen nachvollziehbaren Einzelspieler-Zugang.

Das ist wirtschaftlich wichtig. Ein Käufer kann spielen, wenn sein Partner gerade keine Zeit hat. Er kann Fahrzeuge ausprobieren und seinen Fortschritt weiterentwickeln.

Die manuelle Doppelsteuerung würde ich zusätzlich anbieten.

### Eine wichtige Einschränkung der Simulation

In meinen Simulationsergebnissen waren die Einzelrunden der automatischen Sortenwahl und des entspannten Solomodus in allen ausgewerteten Messwerten identisch.

Damit lässt sich aus dieser Simulation kein belastbarer Unterschied zwischen der menschlichen Beanspruchung beider Steuerungsarten ableiten.

Das muss ein echter Solo-Test beantworten.

### Vermarktung

Die Formulierung „genau zwei Spieler“ passt inzwischen nur noch eingeschränkt zum vorhandenen Produkt.

Ich würde auf Steam schreiben:

> Für zwei gemacht. Auch allein spielbar.

Das erhält den Koop-Schwerpunkt und vermeidet eine unnötige Abschreckung potenzieller Einzelspieler.

---

# 16. Die zusätzlichen Spielmodi

Hier muss ich als Produzent besonders kritisch sein.

Du entwickelst mittlerweile neben dem eigentlichen Survivors-like mehrere weitere Spiele.

## Zombiemeister

**Bewertung der Idee 8/10**

Das ist der Zusatzmodus, den ich am interessantesten finde.

Er nutzt bestehende Gegner, Arenen, Fahrzeuge und Spielmechaniken. Ein Spieler übernimmt die Rolle des Gegenspielers und kann gezielt für Chaos sorgen.

Das eignet sich für Freunde, kleine Wettbewerbe und Streaming.

Ich würde ihn behalten und nach dem Early-Access-Start als größeres Update veröffentlichen.

## Duell

**Bewertung der Idee 7/10**

Die Kombination aus direkter Fahrzeugkonkurrenz, Kundenklau, Sabotage und Sonderwaffen besitzt einen klaren Reiz.

Der automatisierte Test funktionierte sowohl im 1-gegen-1 als auch im 2-gegen-2.

Allerdings bringt PvP einen erheblichen zusätzlichen Balanceaufwand mit sich.

Ein Fahrzeug kann im Koop perfekt funktionieren und im direkten Wettbewerb völlig überlegen sein. Die sieben Wagen ergeben bereits zahlreiche unterschiedliche Paarungen.

Ich würde Duell als optionalen Freundschaftsmodus behandeln und vorerst auf eine umfangreiche kompetitive Infrastruktur verzichten.

## Großer Preis

**Bewertung der Idee 6,5/10**

Ich kann nachvollziehen, warum dieser Modus interessant ist. Die Fahrzeuge, Gegenstände und Biome bieten eine gute Grundlage für einen Fun-Racer.

Die aktuellen Aufnahmen zeigen allerdings auch, wie weit sich dieser Modus vom eigentlichen Spiel entfernt. Perspektive, Streckenführung, Benutzeroberfläche und Aufgaben ändern sich fundamental.

Ein guter Kart-Racer benötigt viel eigenständige Arbeit an Strecken, Abkürzungen, Fahrphysik, Gegner-KI und Gegenstandsverteilung.

**Ich würde den Rennmodus vorerst vollständig aus der Verkaufsargumentation herausnehmen.**

Er darf als vorhandenes Experiment weiterbestehen. Seine weitere Ausarbeitung hätte für mich momentan die niedrigste Priorität.

---

# 17. Wirkt das Spiel aus einem Guss?

**Meine gegenwärtige Bewertung 7/10.**

Beim eigentlichen Eiswagen-Spiel erkenne ich inzwischen einen klaren Zusammenhang.

Der Lieferdienst verbindet Kunden, Kette, Bimmel, Schichten, Chefin, Fuhrpark und Schlussbestellung. Selbst die Meta-Währung passt dazu.

Die frühere Sorge, dem Spiel könnte eine eigene Identität fehlen, wäre deshalb aktuell nicht mein Hauptproblem.

Was den Zusammenhalt gefährdet, ist die Menge an parallelen Systemen.

Ein Spieler beschäftigt sich gegebenenfalls gleichzeitig mit einem überhitzenden Eiswerfer, einer schmelzenden Kette, einem fast leeren Tank, einer Boss-Schwachstelle, einer Bestellung und mehreren Tagesaufträgen.

Diese Elemente ergeben einzeln Sinn. Gemeinsam können sie sich gegenseitig entwerten.

### Mein gestalterischer Leitsatz für die weitere Entwicklung

**Jede neue Mechanik sollte mindestens eine dieser drei Fragen überzeugend beantworten.**

1. Macht sie das gemeinsame Fahren und Kämpfen interessanter?
2. Macht sie den Lieferdienst als Spielziel interessanter?
3. Erzeugt sie eine Situation, über die beide nach der Runde sprechen?

Wenn keine dieser Fragen mit Ja beantwortet werden kann, würde ich die Mechanik zurückstellen.

---

# 18. Markt und Konkurrenz

**Wissens- und Recherchestand 18. Dezember 2026.**

Ich habe die folgenden Titel anhand ihrer aktuellen Steam-Produktbeschreibungen überprüft. Die Vergleiche beziehen sich auf die dokumentierten Spielkonzepte. Ich habe diese Konkurrenzspiele im Rahmen dieses Gutachtens nicht erneut angespielt.

| Spiel | Überschneidung | Abgrenzung von Zwei am Steuer |
|---|---|---|
| [Vampire Survivors](https://store.steampowered.com/app/1794680/) | Gegnerhorden, Eskalation, Builds | Fahrzeugsteuerung und geteilte Kontrolle |
| [Brotato](https://store.steampowered.com/app/1942280/) | Kurze Kämpfe, Builds, Waffenstapelung | Gemeinsames Fahrzeug mit asymmetrischen Aufgaben |
| [Megabonk](https://store.steampowered.com/app/3405340/) | Dreidimensionale Survivors-Action | Gemeinsame Lieferung und Rollenteilung |
| [TerraTech Legion](https://store.steampowered.com/app/3596700/) | Fahrzeug-Bullet-Heaven, Rammen, Aufrüstung | Umfangreiches Fahrzeugbausystem gegenüber dem sozialen Rollenmodell |
| [Driveloop: Survivors](https://store.steampowered.com/app/3183730/) | Driften, Rammen und Gegnerwellen | Einzelspieler-Schwerpunkt und anderes Setting |
| [Dungeons & Drivers](https://store.steampowered.com/app/1573560/) | Fahrzeug-Bullet-Heaven mit Mehrspieler | Schwerpunkt auf dem gemeinsam bedienten Lieferfahrzeug |
| [Drive Together](https://store.steampowered.com/app/4117320/) | Mehrere Spieler teilen Fahrzeugkontrollen | Aufteilung einzelner Fahreingaben und Hindernisparcours |
| [Co-Drive Chaos](https://store.steampowered.com/app/4265920/) | Gemeinsam gesteuertes Auto | Horror-Parcours und Koordinationschaos |
| [RIGMAROLE](https://store.steampowered.com/app/4949050/) | Gemeinsames Fahrzeug mit Überlebensmechaniken | Offene Survival-Welt mit mobiler Basis |
| [Ship of Fools](https://store.steampowered.com/app/1286580/) | Koop-Roguelite auf gemeinsamem Gefährt | Schiff verteidigen und Kanonen bedienen |
| [Wild Woods](https://store.steampowered.com/app/1975580/) | Gemeinsamen Wagen gegen Gefahren verteidigen | Zusammenarbeit rund um den Wagen |
| [Lovers in a Dangerous Spacetime](https://store.steampowered.com/app/252110/) | Gemeinsames Fahrzeug, unterschiedliche Aufgaben | Wechsel zwischen Stationen im Raumschiff |

## Meine Einschätzung zur Alleinstellung

Die Aussage „Zwei Spieler teilen sich ein Fahrzeug“ ist allein keine ausreichende Alleinstellung.

Auch „Survivors-like mit einem Auto“ ist bereits besetzt.

Die Kombination aus den folgenden Eigenschaften ist dagegen stark.

- Zwei klar definierte Rollen.
- Ein einziges Fahrzeug.
- Kurze, eskalierende Survivors-Runden.
- Gemeinsamer Build.
- Lieferungen während des Kampfes.
- Ein bewusst absurd-komisches Setting.
- Koordinierter Rollenwechsel.
- Unterschiedliche Aufgaben je Fahrzeug.

Ich habe bei meiner Recherche keinen direkten Konkurrenten gefunden, der diese gesamte Kombination in derselben Form vermarktet.

Das beweist keine weltweite Einzigartigkeit. Es reicht aber für eine glaubwürdige eigenständige Positionierung.

## Die wichtigste Konkurrenz ist möglicherweise Ship of Fools

Wenn es um die Frage geht, weshalb zwei Freunde gemeinsam Geld ausgeben und einen Abend mit dem Spiel verbringen, halte ich Ship of Fools für einen besonders relevanten Vergleich.

Wenn es um das unmittelbare Fahrzeuggefühl geht, würde ich TerraTech Legion und Driveloop betrachten.

Für Verständlichkeit und Build-Faszination sind Brotato und Vampire Survivors wichtiger.

Für die Gestaltung gemeinsamer Aufgaben würde ich zusätzlich Lovers in a Dangerous Spacetime und Wild Woods untersuchen.

---

# 19. Zielgruppe und kommerzielles Potenzial

## Primäre Zielgruppen

| Zielgruppe | Passung |
|---|---:|
| Zwei Freunde, die regelmäßig gemeinsam spielen | Sehr hoch |
| Paare mit unterschiedlicher Spielerfahrung | Hoch, bei gutem Einstieg |
| Couch-Koop-Spieler | Sehr hoch |
| Fans von Survivors-likes | Hoch |
| Streamer und kleinere Content-Creator | Hoch |
| Spieler mit Interesse an lustigen Physikspielen | Hoch |
| Reine Solo-Roguelite-Spieler | Mittel |
| Wettbewerbsorientierte PvP-Spieler | Eher gering |
| Gruppen mit drei und vier Freunden | Eingeschränkt |

**[Markt, Vermutung]**

Das Spiel hat einen sehr gut kommunizierbaren Kaufanlass.

Eine Person sieht einen Clip und schickt ihn einem bestimmten Freund mit der Nachricht:

> „Das müssen wir zusammen spielen.“

Das ist für ein kleines Indie-Spiel wertvoll.

Die Zwei-Personen-Ausrichtung ist gleichzeitig eine Hürde. Ein Interessent benötigt für das vollständige Erlebnis eine zweite Person mit Zeit und Lust auf das Konzept.

Deshalb sind ein überzeugender Solo-Modus, eine kostenlose Demo und eine unkomplizierte Einladung besonders wichtig.

Eine belastbare Absatzprognose kann ich zum jetzigen Zeitpunkt nicht seriös abgeben. Dafür fehlen veröffentlichte Store-Daten, qualifizierte Wunschlisten, Demo-Nutzung und menschliche Wiederkehrraten.

---

# 20. Steam-Auftritt und Trailer

## Die vorhandenen Pressebilder

**[Bild]**

Die drei vorhandenen Pressebilder zeigen den Eiswagen und die Zwerge aus unterschiedlichen Perspektiven.

Sie vermitteln den grafischen Stil und das Setting.

Was sie momentan kaum vermitteln, ist die zentrale Besonderheit des Spiels.

Ein unvorbereiteter Betrachter könnte darin problemlos ein normales Einzelspieler-Fahrzeugspiel sehen.

Ich würde vor Veröffentlichung mindestens diese sechs Situationen als echte Gameplay-Aufnahmen herstellen.

1. Eiswagen mitten in einer großen Horde mit erkennbaren Fahrer- und Schützenmarkierungen.
2. Gemeinsamer Dachsprung mit wechselnden Rollen.
3. Schütze bedient einen Kunden während eines Drifts.
4. Greifhaken schleudert den Wagen um einen Hafenpoller.
5. Auswahl einer Kompromiss-Karte mit den Markierungen beider Spieler.
6. Ein extremer Endgame-Build mit sichtbarer Waffen-Evolution.

## Mein Vorschlag für die ersten 15 Sekunden des Trailers

| Zeit | Szene |
|---|---|
| 0–2 Sekunden | Rosa Eiswagen, hunderte Gartenzwerge und ein wartender Kunde |
| 2–5 Sekunden | Fahrer driftet, Schütze friert eine Gegnergruppe ein |
| 5–7 Sekunden | Wagen rammt durch die eingefrorene Horde |
| 7–10 Sekunden | Bimmel, Kunden und Gegner laufen gleichzeitig auf den Wagen zu |
| 10–12 Sekunden | Dachsprung und Rollenwechsel |
| 12–15 Sekunden | Explosion, erfolgreiche Lieferung und Kommentar der Chefin |

Die Vermarktung muss in diesen ersten Sekunden verständlich machen, dass zwei Menschen dieses eine Fahrzeug bedienen.

## Mein Vorschlag für die Steam-Kurzbeschreibung

> Deliver ice cream during the apocalypse. One drives, one shoots. Drift through hordes of mutant seagulls and garden gnomes, build ridiculous weapons, swap seats mid-chaos and keep your customers happy in this co-op bullet heaven built for two.

## Die wichtigsten Steam-Tags

1. Bullet Heaven
2. Co-op
3. Online Co-Op
4. Local Co-Op
5. Vehicular Combat

Danach würde ich Action Roguelike, Driving, Roguelite, Funny und Arcade ergänzen.

Die Verwendung von „Bullet Heaven“ als Steam-Tag konnte ich bei aktuellen vergleichbaren Spielen überprüfen.

---

# 21. Geschäftsmodell und Preis

**Bewertung 8,5/10**

## 7,99 US-Dollar

Den geplanten Preis halte ich für gut.

Der Inhalt rechtfertigt konzeptionell sogar eine spätere Überlegung in Richtung 9,99 US-Dollar, sofern das Spielgefühl und die Wiederholbarkeit überzeugen.

Für den Early Access würde ich bei 7,99 US-Dollar bleiben.

Mit einem Startnachlass von 20 Prozent ergibt sich ein Preis von ungefähr 6,39 US-Dollar.

Das ist aus meiner Sicht ein attraktiver gemeinsamer Spontankauf.

## Friend's Pass

**Eine der wichtigsten geschäftlichen Entscheidungen des Projekts.**

Ich würde den Friend's Pass mit hoher Priorität verfolgen.

Die Möglichkeit, einen Freund kostenlos einzuladen, nimmt dem Käufer eine erhebliche Unsicherheit. Insbesondere für ein unbekanntes Indie-Spiel ist es einfacher, selbst einen kleinen Betrag auszugeben, als zusätzlich eine zweite Person zu einem Kauf zu bewegen.

### Was ich dabei überprüfen würde

Der kostenlose Gast verfügt laut Planung über keinen eigenen dauerhaften Fortschritt.

Das ist als Kaufanreiz nachvollziehbar. Es könnte jedoch dazu führen, dass der zweite Spieler sich langfristig weniger mit dem Spiel verbunden fühlt.

Ich würde zumindest überlegen, ob sich persönliche Statistiken, kosmetische Erinnerungen oder gemeinsam erreichte Meilensteine später beim Kauf übernehmen lassen.

Die geplante konkrete Steam-Umsetzung muss weiterhin mit Valve geklärt werden.

## Duo-Paket

Als zusätzliche Geschenkoption denkbar. Ich würde es erst weiterverfolgen, wenn die technische und vertriebliche Umsetzung auf Steam bestätigt ist.

Der Friend's Pass hat für mich Vorrang.

## DLC

Die Idee, später zusätzliche Fahrzeuge mit eigenen Mechaniken zu verkaufen und neue Biome kostenlos bereitzustellen, halte ich für grundsätzlich sinnvoll.

Meine Empfehlung wäre:

- Während des Early Access keine kostenpflichtigen Erweiterungen.
- Zuerst eine überzeugende vollständige Version 1.0.
- Anschließend optional kleine Fahrzeugpakete.
- Besitzer eines Fahrzeugs dürfen es gemeinsam mit ihrem eingeladenen Partner benutzen.

## Eigenvertrieb oder Publisher?

Ich würde vorerst Eigenvertrieb verfolgen.

Die Kombination aus überschaubarem Preis, starkem visuellen Aufhänger, gut teilbaren Situationen und Friend's Pass besitzt grundsätzlich Potenzial für organische Verbreitung.

Ein Publisher wäre für mich interessant, wenn er konkrete Leistungen bei internationalem Marketing, Content-Creator-Kontakten, Qualitätssicherung, Konsolenportierungen oder Finanzierung zusichern kann.

Ein Vertrag allein aufgrund allgemeiner Marketingversprechen wäre mir zu wenig.

---

# 22. Ist das Spiel bereit für Early Access?

## Meine Antwort lautet aktuell Nein.

Der Umfang ist bereits ausreichend. Die entscheidenden Produktannahmen sind noch nicht hinreichend bestätigt.

### Was bereits für Early Access spricht

- Eine klar kommunizierbare Idee.
- Sieben grundsätzlich funktionierende Fahrzeuge.
- Fünf spielerisch unterschiedliche Biome.
- Ein vollständiger Rundenablauf.
- Verschiedene Bosse und ein thematisch passender Finalboss.
- Meta-Fortschritt.
- Solo-Unterstützung.
- Lokaler und technisch vorhandener Netzwerk-Koop.
- Ein umfangreiches Angebot für eine niedrige Preisklasse.

### Was mich momentan vom Start abhalten würde

| Problem | Priorität |
|---|---|
| Fehlender Nachweis, dass fremde Duos freiwillig mehrere Runden spielen | Kritisch |
| Potenzielle Überlastung des Schützen | Kritisch |
| Noch ungeklärte Zuverlässigkeit des Online-Erlebnisses | Kritisch |
| Zu viele gleichzeitige Informationen im HUD | Sehr hoch |
| Ungeprüfte Schwierigkeit mit menschlichen Spielern | Sehr hoch |
| Ungeklärte Friend's-Pass-Veröffentlichung | Sehr hoch |
| Langfristige Build-Vielfalt | Hoch |
| Ungeprüfte Übersetzungen | Hoch |
| Zusätzliche Spielmodi beanspruchen Entwicklungszeit | Hoch |

## Ein konkreter Befund zum Online-Koop

**[Spieltests]**

Bei meinen lokalen Netzwerkversuchen gab es uneinheitliche Ergebnisse.

Die Verbindung zwischen Host und Gast kam zustande. Der Rollenwechsel und das Fahren als Gast funktionierten in mehreren Versuchen. Auch die Wiederverbindung nach einem künstlichen Abbruch bestand mehrere Tests.

Der reguläre Netzwerk-Spieltest meldete jedoch wiederholt einen Fehler bei den erwarteten gemeinsamen Aktionen. In einem wiederholten Durchlauf registrierte der Host den Teamgeist-Bonus, während der Gast ihn bis zum Testende nicht registrierte.

Ich kann daraus nicht ableiten, dass die Kartenwahl für echte Spieler grundsätzlich defekt ist. Das automatische Testverhalten oder das zeitliche Zusammenspiel der Testprozesse können ebenfalls eine Rolle spielen.

Für ein Spiel, dessen wichtigstes Verkaufsargument Online-Koop ist, würde ich diesen Befund trotzdem vor einer Veröffentlichung klären.

Der Maßstab sollte eine verlässliche gemeinsame Runde über zwei echte Steam-Accounts sein, einschließlich Rollenwechsel, Kartenwahl und Wiederverbindung.

Auch Valves [Early-Access-Richtlinien](https://partner.steamgames.com/doc/store/earlyaccess) betonen, dass der gegenwärtig verfügbare Spielinhalt den Kauf rechtfertigen muss.

---

# 23. Welchen Umfang ich zum Early-Access-Start veröffentlichen würde

Ich würde den Startumfang bewusst begrenzen.

| Inhalt | Early Access | Später |
|---|:---:|:---:|
| Eiswagen | ✓ | |
| Müllwagen | ✓ | |
| Hochzeitslimousine | ✓ | |
| Pizza-Roller | ✓ | |
| Fahrschulwagen | Bei erfolgreichem Duo-Test | ✓ |
| Traktor | | ✓ |
| Feuerwehr | | ✓ |
| Strand | ✓ | |
| Campingplatz | ✓ | |
| Kleingarten | ✓ | |
| Hafen | ✓ | |
| Vulkan-Freizeitpark | | ✓ |
| Finalboss | | 1.0 |
| Erste Schwierigkeitsstufen | ✓ | |
| Weitere Schwierigkeitsstufen | | ✓ |
| Solo entspannt und Doppelsteuerung | ✓ | |
| Couch- und Online-Koop | ✓ | |
| Firmenzentrale und Werkstatt | ✓ | |
| Replay-Funktion | ✓ | |
| Zombiemeister | | ✓ |
| Duell | | Optional |
| Rennen | | Zurückstellen |

Damit besitzt die erste verkaufte Version vier Biome und vier bis fünf deutlich unterschiedliche Fahrzeuge.

Das ist für den geplanten Preis ein guter Umfang.

Ich würde allerdings keine bereits hervorragenden Inhalte künstlich zurückhalten, nur um spätere Ankündigungen zu produzieren. Der Grund für die Begrenzung ist der Aufwand, jeden Inhalt wirklich zu testen, zu balancieren und zu pflegen.

---

# 24. Was meine Simulationen über das Spiel verraten

Die interessanteste Erkenntnis ist für mich, dass der Lieferdienst inzwischen tatsächlich spielmechanische Bedeutung besitzt.

**[Simulation – eigener Durchlauf mit anfänglichem Kartenpool]**

| Spielweise | Überleben Ø | Abschüsse Ø | Beste Kette Ø | Endpunkte Ø |
|---|---:|---:|---:|---:|
| Kompetentes Duo | 7,4 Min. | 2.358 | 15,3 | 13.303 |
| Guter Schütze, ignoriert Sorten und Kunden | 6,3 Min. | 2.877 | 3,1 | 3.831 |
| Schütze feuert nur nach vorne | 6,2 Min. | 803 | – | – |
| Schütze tut nichts | 3,6 Min. | 589 | – | – |
| Fahrer fährt nur Kreise | 1,4 Min. | 433 | – | – |
| Fahrer tut nichts | 0,4 Min. | 57 | – | – |
| Solo entspannt | 7,1 Min. | 1.474 | – | – |

Das kompetente Duo erzielte außerdem im Durchschnitt 258 Trinkgeld gegenüber 41 Trinkgeld bei der Variante ohne aktive Sorten- und Kundenpriorisierung.

Daraus leite ich vier Dinge ab.

### 1. Der Lieferdienst hat einen echten Wert

Der auf Abschüsse konzentrierte Bot erledigt mehr Gegner und erzielt trotzdem erheblich weniger Punkte und Trinkgeld.

Das unterstützt die angestrebte Identität des Spiels.

### 2. Beide Rollen haben Einfluss

Ein untätiger Schütze verringert die Überlebenschancen deutlich. Ein untätiger Fahrer ist noch gravierender.

Damit erscheint die gegenseitige Abhängigkeit grundsätzlich vorhanden.

Die Simulation sagt allerdings nichts darüber aus, ob sich beide Personen gleichermaßen wichtig fühlen.

### 3. Der Fahrer trägt eine hohe Verantwortung

Seine Fehlentscheidungen können beide Spieler sehr schnell in Schwierigkeiten bringen.

**[Vermutung]** Daraus könnte eine soziale Schieflage entstehen. Der Fahrer wird für das Wrack verantwortlich gemacht, während Fehler des Schützen weniger offensichtlich bleiben.

Das sollte die Endstatistik berücksichtigen.

Ich würde gemeinsame Leistungen stärker hervorheben als persönliche Wrack-Schuld.

### 4. Die erste Bossphase verdient besondere Aufmerksamkeit

Die Häufung von Rundenenden kurz nach Minute sieben macht diese Phase zu einem naheliegenden Schwerpunkt des nächsten menschlichen Playtests.

Mich würde insbesondere interessieren, ob Spieler das Gefühl haben, einem lösbaren Boss gegenüberzustehen, oder ob plötzlich zu viele Gefahren gleichzeitig auftreten.

---

# 25. Die wichtigsten menschlichen Playtests

Die vorhandene Planung für fünf fremde Duos ist sinnvoll.

Ich würde fünf möglichst unterschiedliche Konstellationen wählen.

| Duo | Zusammensetzung |
|---|---|
| 1 | Zwei erfahrene Survivors-Spieler |
| 2 | Erfahrene Person und Gelegenheitsspieler |
| 3 | Zwei Gelegenheitsspieler |
| 4 | Regelmäßiges Koop-Paar ohne Genreerfahrung |
| 5 | Zwei erfahrene Freunde im Online-Koop |

Diese fünf Paare liefern eine erste qualitative Entscheidungshilfe. Für belastbare Aussagen über den Gesamtmarkt wäre die Stichprobe zu klein.

## Die zehn entscheidenden Beobachtungen

1. Verstehen beide ohne Erklärung, was das gemeinsame Ziel ist?
2. Wie lange dauert es, bis beide erfolgreich einen Kunden bedienen?
3. Wer beginnt die Kommunikation?
4. Fordert der Schütze selbstständig bestimmte Fahrmanöver an?
5. Nutzt das Duo den Greifhaken freiwillig?
6. Wird der Dachsprung absichtlich als Rettungsaktion eingesetzt?
7. Wie häufig verliert der Schütze wegen einer Nebenaufgabe den Überblick?
8. Werden Karten gemeinsam diskutiert oder entscheidet regelmäßig dieselbe Person?
9. Verstehen beide unmittelbar, warum der Wagen zerstört wurde?
10. Starten sie aus eigenem Antrieb eine weitere Runde?

Die letzte Frage ist für mich die wichtigste.

Es besteht ein erheblicher Unterschied zwischen einem höflichen „Ja, war ganz lustig“ und einem Spieler, der ohne Aufforderung bereits auf Neustart drückt.

## Meine vorgeschlagenen Freigabekriterien

Das sind bewusst gesetzte Entwicklungsziele, keine Branchenstandards.

- Mindestens vier der ersten fünf Duos wollen unmittelbar noch eine Runde.
- Beide Rollen werden von der Mehrheit als angenehm und wirksam empfunden.
- Neue Spieler verstehen Kunden und Kette ohne externe Erklärung.
- Keine fundamentalen Probleme beim Rollenwechsel.
- Keine regelmäßigen Unterbrechungen durch unverständliche Anzeigen.
- Stabile vollständige Sitzungen über echte Steam-Verbindungen.
- Mehrere Duos wollen nach einigen Tagen freiwillig erneut spielen.

Vor dem kommerziellen Start würde ich anschließend einen größeren geschlossenen Test mit weiteren unabhängigen Spielern durchführen.

---

# 26. Was ich in den nächsten zwei Entwicklungswochen machen würde

| Arbeitstag | Aufgabe |
|---|---|
| 1 | Funktionsumfang einfrieren und aktuellen Teststand sichern |
| 2 | Regulären Netzwerkablauf, Kartenwahl und Rollenwechsel zuverlässig prüfen |
| 3–4 | Erste fünf fremde Duos beobachten |
| 5 | Beobachtungen auswerten und wichtigste Probleme priorisieren |
| 6 | Schützenvarianten mit und ohne Überhitzung vergleichen |
| 7 | HUD vereinfachen und Meldungskonflikte beseitigen |
| 8 | Hof, Briefing und erste Schicht überarbeiten |
| 9 | Weitere Duo- und Steam-Tests |
| 10 | Über den endgültigen Demo-Umfang entscheiden |

Ein konkretes Detail würde ich sofort korrigieren. Das aktuelle Briefing erklärt Lieferstopps allgemein als 15-sekündiges Halten in einer Zone. Die neueren Slalom- und Wahlstopps verlangen teilweise etwas anderes.

Auch der Online-Einstieg sollte überprüft werden. Laut aktueller Dokumentation erhalten Online-Spieler sämtliche Systeme unmittelbar, während der lokale Einstieg Inhalte über mehrere Runden verteilt. Gerade zwei neue Online-Spieler könnten von derselben Einführung profitieren.

**In diesen zwei Wochen würde ich keinen weiteren Wagen, keinen neuen Spielmodus und kein neues Biom entwickeln.**

---

# 27. Die drei größten Stärken und Risiken

## Die größten Stärken

### 1. Die unmittelbar verständliche soziale Spielidee

Zwei Personen kontrollieren gemeinsam ein Fahrzeug. Das lässt sich schnell erklären und ermöglicht Situationen, die ein Einzelspielerspiel kaum erzeugen kann.

### 2. Das ungewöhnlich gut integrierte Setting

Der Eiswagen liefert die Grundlage für Kampf, Kunden, Ressourcen, Humor, Wertung und sogar den Finalboss.

### 3. Die unterschiedlichen Fahrzeuge

Der Wechsel vom Eiswagen zur Limousine oder zum Pizza-Roller verändert grundlegend, wie beide Spieler miteinander arbeiten müssen. Das bietet echten Wiederspielwert.

## Die größten Risiken

### 1. Überforderung des Schützen

Zu viele gleichzeitig erforderliche Handlungen könnten die interessantesten Koop-Momente verdrängen.

### 2. Fehlender Spielfluss

Kartenwahl, Meldungen, Aufgaben, Einführungen und Ressourcen konkurrieren um die Aufmerksamkeit beider Spieler.

### 3. Zu großer Produktionsumfang

Ein einzelner Entwickler muss mittlerweile sieben Fahrzeuge, fünf Biome, zahlreiche Gegner, mehrere Steuerungsvarianten, Online-Koop, Solo-Spiel und drei zusätzliche Spielmodi gemeinsam pflegen und ausbalancieren.

Das ist ein erhebliches Produktionsrisiko, selbst wenn die technische Umsetzung schnell voranschreitet.

---

# 28. Meine abschließende Einschätzung als Produzent

Wenn mir dieses Projekt mit dem gegenwärtigen Entwicklungsstand als potenzielles Publishing-Projekt vorgestellt würde, würde ich ein zweites Gespräch führen.

Ich würde den Entwickler bitten, mir eine echte, ungeschnittene Partie zweier fremder Personen zu zeigen.

Keine Präsentation des Umfangs. Keine Liste sämtlicher Fahrzeuge. Keine Erklärung der technischen Leistungen.

Ich möchte sehen, wie zwei Spieler gemeinsam einen eigentlich verlorenen Lauf retten. Wie einer den anderen zum Bremsen auffordert, während dieser bereits den Turbo aktiviert hat. Wie der Schütze im letzten Moment den richtigen Kunden trifft. Wie beide nach einem spektakulären Unfall lachen und sofort wieder starten.

**Wenn diese Situationen regelmäßig von selbst entstehen, hat Zwei am Steuer eine überzeugende kommerzielle Grundlage.**

Das Spiel besitzt bereits eine eigene Persönlichkeit. Die Bimmel, die Chefin, der Kundenservice während der Apokalypse und die verschiedenen Fahrzeuge sind dafür verantwortlich.

Meine größte positive Überraschung ist der Lieferdienst. Er gibt dem Spiel eine eigene Motivation innerhalb eines Genres, das häufig hauptsächlich vom Besiegen immer größerer Gegnergruppen lebt.

Meine größte negative Überraschung ist die Menge an gleichzeitig zu verarbeitenden Informationen. Sie ist deutlich höher, als der lockere erste Eindruck vermuten lässt.

## Endentscheidung

| Frage | Mein Urteil |
|---|---|
| Würde ich auf Steam darauf klicken? | Ja |
| Würde ich es auf die Wunschliste setzen? | Ja |
| Würde ich die Demo mit einem Freund ausprobieren? | Ja |
| Würde ich es für 7,99 Dollar kaufen? | Bei überzeugender Demo und funktionierendem Koop ja |
| Ist die Idee eigenständig genug? | Ja |
| Ist bereits genügend Inhalt vorhanden? | Mehr als ausreichend für Early Access |
| Sollte das Setting geändert werden? | Nein |
| Sollte Solo erhalten bleiben? | Unbedingt |
| Ist ein Publisher erforderlich? | Nein |
| Ist es momentan bereit für Early Access? | Nein |
| Würde ich die Entwicklung fortsetzen? | Eindeutig ja |
| Wichtigste nächste Investition | Fremde menschliche Duos und Verbesserung des Spielflusses |

**Mein Fazit in einem Satz: Zwei am Steuer hat bereits genügend Inhalt für ein interessantes kommerzielles Indie-Spiel. Jetzt muss es beweisen, dass zwei Menschen auch nach der zehnten gemeinsamen Schicht noch Lust auf die elfte haben.**

---

### Wichtigste Projektquellen

- [Aktuelles Game Design Document](https://github.com/seb-nsu/Two-behind-the-wheel/blob/main/docs/GDD.md)
- [Dokumentation des spielbaren Prototyps](https://github.com/seb-nsu/Two-behind-the-wheel/blob/main/docs/PROTOTYP.md)
- [Umsetzungsplan](https://github.com/seb-nsu/Two-behind-the-wheel/blob/main/docs/UMSETZUNGSPLAN.md)
- [Aktuelle Spieltexte](https://github.com/seb-nsu/Two-behind-the-wheel/blob/main/game/locale/texte.csv)
- [Fahrzeug- und Kartendaten](https://github.com/seb-nsu/Two-behind-the-wheel/tree/main/game/data)
- [Pressebilder](https://github.com/seb-nsu/Two-behind-the-wheel/tree/main/presskit/bilder)
- [Musik und Sprachaufnahmen](https://github.com/seb-nsu/Two-behind-the-wheel/tree/main/game/audio)
- [Simulationswerkzeug](https://github.com/seb-nsu/Two-behind-the-wheel/tree/main/tools/Simulation)
- [Steam-Store-Entwurf](https://github.com/seb-nsu/Two-behind-the-wheel/blob/main/docs/steam/STORE-TEXTE.md)
- [Trailer-Konzept](https://github.com/seb-nsu/Two-behind-the-wheel/blob/main/docs/steam/TRAILER.md)
