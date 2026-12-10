# Fotomodus, Kamerafahrten und Trailer-Drehbuch

**Paket:** Plan 3.23 (Claude-Teil) · **Stand:** 10. Dezember 2026 · Aufnahme und Schnitt macht Sebastian (**S**, OBS und Schnittprogramm).

## Fotomodus

Im Spiel **P** drücken (nur ohne Online-Partner). Das Spiel friert ein, HUD, Kartenwahl und Zielmarke verschwinden, eine eigene Kamera übernimmt den Blick der Spielkamera. **P** oder **Esc** beendet den Fotomodus, alles ist wie vorher.

| Taste | Wirkung |
| :--- | :--- |
| Pfeile | freie Kamera fliegen (vor, zurück, seitlich) |
| U / O | runter / hoch |
| J / L | drehen |
| I / K | neigen |
| rechte Maustaste ziehen | umschauen |
| Mausrad, + / − | zoomen (Sichtfeld 15° bis 100°) |
| Umschalt | dreimal so schnell |
| 1 bis 6, V | Kamerafahrt wählen bzw. weiterschalten |
| T | Spiel weiterlaufen lassen bzw. wieder einfrieren |
| Z | Zeitlupe: 100 %, 50 %, 25 % |
| F | Foto speichern (`user://bilder/foto-….png`, 1920 × 1080) |
| F1 | Tastenhilfe zeigen oder ausblenden (blendet nach 5 s von selbst aus) |

Die Tasten liegen neben WASD, Leertaste, Q, E, H und Tab. Wer mit Maus und Tastatur fährt, kann im laufenden Fotomodus (T) weiterfahren; bequemer ist es, wenn beide Spieler Gamepads nutzen und eine dritte Person die Kamera führt.

**Kamerafahrten**

| Nr. | Fahrt | Was sie zeigt | Gut für |
| :--- | :--- | :--- | :--- |
| 1 | Frei | selbst gesteuert | Standbilder, Details |
| 2 | Kreisfahrt | kreist in 18 s um den Wagen, 12 m Abstand, 4,5 m hoch | Titel, Hook, Key-Art-Vorlage |
| 3 | Verfolger | tief hinter dem Wagen, schaut voraus | Tempo, Drift, Turbo |
| 4 | Kran | steigt in 8 s von 1,4 m auf 30 m, immer wieder | „so viele Gegner“-Moment |
| 5 | Vorbeiflug | Kamera seitlich, der Wagen rauscht alle 4 s vorbei | Rammen, Feuerrad, Explosionen |
| 6 | Von oben | senkrecht, dreht langsam | Übersicht, Kartenstand |

Die Fahrten hängen nur von Zeit, Wagenposition und Fahrtrichtung ab (`core/Clips/CameraMoves.cs`). Dieselbe Fahrt sieht beim zweiten Versuch gleich aus; ein verpatzter Take lässt sich mit derselben Taste neu starten. Läuft das Spiel eingefroren, fährt die Kamera trotzdem: ein „Bullet Time“-Schwenk um eine stehende Explosion.

Für Aufnahmen hilft außerdem: **F5** schaltet den Retro-Look, die **Replay-Taste R** speichert die letzten 15 Sekunden als Clip (hoch und quer), **F6** (Testtasten, `--testtasten`) holt 300 Gegner, **F7** spult eine Minute vor.

Screenshot-Serie ohne Hand: `--foto-bilder=ordner` (siehe [CAPSULES.md](CAPSULES.md)).

## Trailer-Drehbuch (Entwurf)

Ziel laut Plan: 30 bis 60 Sekunden, Hook in den ersten Sekunden. Steam spielt Trailer auf der Seite ohne Ton an; alles Wichtige muss ohne Ton verständlich sein. Format 1920 × 1080, 60 Bilder/s, H.264 + AAC. Musik aus dem Spiel (ACE-Step, im Store-Hinweis offengelegt).

| Zeit | Bild | Kamera | Ton / Text im Bild |
| :--- | :--- | :--- | :--- |
| 0–3 s | Eiswagen driftet aus dem Stand mitten in eine Zwergen-Horde, Feuerrad zündet | Vorbeiflug (5) | Bimmel, dann Surf-Riff setzt ein |
| 3–6 s | Schnitt ins Innere der Szene: Fahrer lenkt, Schütze feuert aus der Klappe | Verfolger (3) | Text: **EINER FÄHRT.** |
| 6–8 s | Schütze greift ein Fass mit dem Magnethaken und schleudert es | Frei, eingefroren, dann T | Text: **EINER SCHIESST.** |
| 8–11 s | Dachsprung: beide tauschen die Plätze, Schockwelle | Kreisfahrt (2), Zeitlupe 50 % | Text: **KEINER HÄLT AN.** |
| 11–16 s | Kartenwahl: beide Marker wandern, Kompromiss-Karte, danach großer Effekt | Spielkamera (HUD an) | Musik hält kurz an |
| 16–22 s | Chefin am Funk („Der Kunde ist König!“), Lieferstopp, Kunden mit Noten | Spielkamera | Funk-Ton |
| 22–28 s | Horde wächst, Kran zeigt die ganze Masse | Kran (4) | Musik steigt |
| 28–34 s | Wagenwechsel im Schnitt: Müllwagen presst, Traktor mäht, Limousine wirft den Strauß | je 1,5 s Vorbeiflug | |
| 34–40 s | Boss des Bioms, Treffer, Sieg | Kreisfahrt, Zeitlupe 25 % beim letzten Treffer | |
| 40–45 s | Couch-Szene von oben, dann Online-Hinweis | Von oben (6) | Text: **KOOP ZU ZWEIT · ONLINE ODER AUF DER COUCH** |
| 45–50 s | Logo über der Kreisfahrt, Wunschlisten-Aufforderung | Kreisfahrt | Text: **AUF DIE WUNSCHLISTE** (keine nachgebauten Steam-Knöpfe) |

**Hochformat (Shorts, TikTok):** dieselben Takes mit der Replay-Taste (Hochformat folgt dem Wagen) oder im Schnitt aus dem Querformat ausschneiden; Text größer und mittig.

**Regeln:** nur Szenen aus dem Spiel, keine Inhalte, die der Early Access nicht hat (Demo-Regel, GDD 14). Die Wagen-Szene nur mit Wagen, die zum EA-Start freischaltbar sind.

## Prüfung

- Kern: `ReleaseTests` (Fahrten schauen auf den Wagen, Kran steigt, Vorbeiflug kreuzt, freie Kamera bleibt in Grenzen).
- Spiel: `--foto-test` (P an, Spiel steht, freie Kamera fliegt 14 m/s, alle sechs Fahrten über Tasten 1–6, T lässt weiterlaufen, Z halbiert die Zeit, P stellt alles zurück).
