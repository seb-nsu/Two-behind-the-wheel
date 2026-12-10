# KI-Linie und Steam-Offenlegung

**Paket:** C-22 · **Stand:** 5. Dezember 2026 · **Status:** Entwurf, den Ton des Store-Texts bestätigt Sebastian (Rest von Frage 3, `docs/review/ARBEITSPAKETE-SEBASTIAN.md`).

Dieses Dokument legt fest, wie das Spiel nach außen über KI spricht, und enthält die fertigen Texte für das Steam-Formular und die Store-Seite. GDD 15.5, 16.4 und 17, der Umsetzungsplan und die Musikliste verweisen hierher. Das ist keine Rechtsberatung.

---

## 1. Die Linie: offen

Seit dem 04.12.2026 steht fest, dass die Musik aus ACE-Step 1.5 kommt und offengelegt wird (GDD 17.1). Die Store-Seite zeigt damit ohnehin einen KI-Hinweis. Das frühere Ziel „Steam-Seite ohne KI-Hinweis“ ist erledigt.

Daraus folgt die Linie, die das Review empfiehlt (Review 7.3): **offen auftreten.** Das Spiel ist ein Solo-Projekt, das mit KI-Werkzeugen gebaut wird. Der Hinweis nennt alles, was Spieler sehen oder hören und mit KI-Hilfe entstanden ist, und sagt ebenso klar, was von Hand kommt. Der Mittelweg (Hinweis da, Text beschönigt) ist der schlechteste: Wer im KI-Hinweis etwas weglässt und später widerlegt wird, hat das größere Problem.

**Was das konkret heißt**

| Bereich | Wie er entsteht | Offenlegen? |
| :--- | :--- | :--- |
| Musik | ACE-Step 1.5 lokal; Auswahl, Schnitt, Arrangement von Hand | **ja** (vorgefertigter Inhalt) |
| 3D-Modelle | Blockout durch Claude per Blockbench-MCP, Textur und Feinschliff von Sebastian | **ja**, als „Rohformen mit KI-Hilfe, von Hand fertiggestellt“ (sichere Lesart, siehe Abschnitt 2) |
| Texturen, Pixel-Art, UI | Sebastian in Aseprite; Claude nur Batch-Export | nein |
| Spieltexte | Entwürfe teils von Claude, finale Fassung von Sebastian | **ja**, kurz („Textentwürfe mit KI-Hilfe, Endfassung von Hand“) |
| Übersetzungen | KI-Entwürfe, Prüfung durch Muttersprachler (Plan 5.10) | **ja**, sobald Übersetzungen über DE/EN hinaus erscheinen |
| Code | Claude Code im Repo | nein (Effizienz-Werkzeug, laut Steam-Formular nicht offenzulegen); im Store-Text trotzdem erwähnt, weil es zur offenen Linie gehört |
| Soundeffekte | eigenes Python-Skript (`tools/sfx/sfx.py`), synthetisch | nein |
| Sprache der Chefin | Mensch (Sebastian oder Sprecherin) | nein |
| Marketing (Capsule, Trailer, Screenshots) | aus dem Spiel bzw. von Hand; Trailer mit ACE-Step-Musik | **ja** für die Musik im Trailer; keine KI-Bilder für Capsule und Werbung |
| KI zur Laufzeit | keine (GDD 15) | nein, Feld „live-generated“ bleibt leer |

**Feinschliff von Hand bleibt.** Er war bisher mit dem KI-Hinweis begründet. Diese Begründung entfällt; der Feinschliff bleibt aus Stilgründen Pflicht, weil der eigene PS1-Look das Spiel von schnellen Klonen abhebt.

**Belege führen.** Jedes Asset steht vor dem Einbinden in [ASSETS.md](ASSETS.md), Musik in `musik_log.csv`. Daraus lässt sich der Formulartext jederzeit nachprüfen.

## 2. Was Steam verlangt (Stand der Recherche)

- Valve hat das Formular im Januar 2026 präzisiert: Offenzulegen sind KI-erzeugte Inhalte, die **mit dem Spiel ausgeliefert und von Spielern gesehen oder gehört** werden, ausdrücklich auch Ton und Musik, sowie Marketing-Material wie Store-Bilder und Trailer. Reine Effizienz-Werkzeuge im Hintergrund (Code-Assistenten, Hilfen in der Entwicklungsumgebung) fallen nicht darunter.
- Das Formular trennt **vorgefertigte Inhalte** („pre-generated“, entstehen in der Entwicklung) und **live erzeugte Inhalte** (zur Laufzeit). Für dieses Spiel gilt nur der erste Teil.
- Die Angabe erscheint öffentlich auf der Store-Seite im Abschnitt „AI Generated Content Disclosure“.
- Ob ein KI-Blockout mit Feinschliff von Hand offenzulegen ist, sagt Valve nicht ausdrücklich. Die sichere Lesart ist: ja, wenn die KI die Form erzeugt hat, die Spieler sehen. Weil der Hinweis wegen der Musik ohnehin erscheint, kostet die Nennung nichts.
- **Vor dem Absenden** (S-13) die Regeln in der Steamworks-Dokumentation erneut prüfen und diesen Abschnitt mit Datum nachziehen.

Quellen: PC Gamer, 16.01.2026 (https://www.pcgamer.com/software/ai/steam-updates-ai-disclosure-form-to-specify-that-its-focused-on-ai-generated-content-that-is-consumed-by-players-not-efficiency-tools-used-behind-the-scenes/); GamingOnLinux, 17.01.2026 (https://gamingonlinux.com/2026/01/valve-tweak-steam-ai-disclosure-form-for-developers-to-clarify-its-for-content-consumed-by-players); TechPowerUp, 16.01.2026 (https://www.techpowerup.com/345302/steam-ai-disclosure-gets-clarification-for-ai-in-dev-tools). Eine neuere Änderung war am 05.12.2026 nicht zu finden.

## 3. Texte für das Steam-Formular

Das Formular wird auf Englisch ausgefüllt; der öffentliche Text erscheint so auf der Store-Seite. Die deutsche Fassung dient zum Abgleich und für eine eigene Erklärung auf der Seite (Abschnitt 4).

**Vorgefertigte Inhalte (pre-generated), Englisch, Vorschlag:**

> Two Behind The Wheel is made by one developer with the help of AI tools. The music was generated with a locally run AI model (ACE-Step 1.5), then selected, edited and arranged by hand. The 3D models start as rough AI-assisted blockouts and are finished by hand; textures and pixel art are hand-made. Some in-game text and translations started as AI drafts and were rewritten and checked by people. The game does not generate any content with AI while you play.

**Deutsch, Abgleich:**

> Zwei am Steuer wird von einem Entwickler mit Hilfe von KI-Werkzeugen gebaut. Die Musik wurde mit einem lokal laufenden KI-Modell (ACE-Step 1.5) erzeugt und von Hand ausgewählt, geschnitten und arrangiert. Die 3D-Modelle beginnen als grobe Rohformen mit KI-Hilfe und werden von Hand fertiggestellt; Texturen und Pixel-Art sind handgemacht. Ein Teil der Spieltexte und Übersetzungen begann als KI-Entwurf und wurde von Menschen umgeschrieben und geprüft. Während des Spielens erzeugt das Spiel keine Inhalte mit KI.

**Live erzeugte Inhalte:** nicht ankreuzen, kein Text.

**Anpassen, wenn sich etwas ändert:** Kommt ein Modell ohne KI-Blockout aus, bleibt der Satz trotzdem richtig, solange mindestens ein Modell so entstand. Fallen Übersetzungen über DE/EN weg, den Satz zu Übersetzungen auf „text“ kürzen. Kommt eine Sprecherin dazu, nichts ändern (Mensch).

## 4. Abschnitt für die Store-Beschreibung

Ein kurzer Absatz am Ende der Langbeschreibung, damit die Haltung nicht nur im Pflichtkasten steht. Zwei Tonlagen waren zur Wahl; Sebastian hat am 05.12.2026 **A** gewählt. Der Wortlaut wird vor der Store-Seite noch feingeschliffen.

**A, sachlich-persönlich (gewählt)**

- **DE:** „Zwei am Steuer ist ein Solo-Projekt. Ich nutze KI-Werkzeuge, wo sie mir als Einzelnem Zeit sparen: beim Programmieren, für Rohformen der 3D-Modelle und für die Musik, die ein lokales KI-Modell erzeugt und ich von Hand auswähle und schneide. Spielidee, Gestaltung, Pixel-Art, Feinschliff und die Entscheidung, was ins Spiel kommt, bleiben Handarbeit.“
- **EN:** “Two Behind The Wheel is a solo project. I use AI tools where they save one person time: for coding, for rough 3D shapes and for the music, which a local AI model generates and I select and edit by hand. Game design, art direction, pixel art, the final polish and every decision about what goes into the game are done by hand.”

**B, knapp (nicht gewählt, als Vorlage für kurze Stellen)**

- **DE:** „Gebaut von einer Person, mit KI-Werkzeugen für Code, Rohformen und Musik. Gestaltung und Feinschliff von Hand.“
- **EN:** “Made by one person, with AI tools for code, rough shapes and music. Design and polish by hand.”

**Verwendet in:** [steam/STORE-TEXTE.md](steam/STORE-TEXTE.md) (Ende der Langbeschreibung) und `presskit/`. Bei Änderungen dort nachziehen.

**Nicht verwenden:** „handgemacht“ als Werbeversprechen, „ohne KI“ für einzelne Bereiche, die Claude mitgestaltet hat, und den alten Satz „Grafik, Code-Design und Texte sind von Menschen gemacht“ (Review 7.3).

## 5. Fragen und Antworten für Community und Presse

- **„Ist die Musik KI?“** Ja. Sie entsteht mit ACE-Step 1.5 auf dem eigenen Rechner, ohne Cloud-Dienst; jedes Stück wird ausgewählt, geschnitten und arrangiert. Das steht auch im Steam-Hinweis.
- **„Sind die Modelle KI?“** Die Rohformen entstehen mit KI-Hilfe in Blockbench, Textur und Feinschliff macht der Entwickler von Hand.
- **„Wurde das Modell mit fremder Musik trainiert?“** Laut Hersteller und AMD nur mit lizenzfreiem Material; das ist deren Angabe und hier nicht unabhängig geprüft (Review 7.3). Bei einer Änderung der Lage neu bewerten.
- **„Läuft im Spiel eine KI?“** Nein. Gegner-Verhalten ist klassische Spiel-Logik, keine generative KI.

## 6. Offene Punkte

- Wortlaut von A vor dem Einreichen der Store-Seite feinschleifen.
- Vor dem Absenden des Formulars (S-13) Regeln neu prüfen (Abschnitt 2).
- Lizenz der ACE-Step-Gewichte vor der Demo noch einmal prüfen (Review 7.3, Diskussion auf Hugging Face).
