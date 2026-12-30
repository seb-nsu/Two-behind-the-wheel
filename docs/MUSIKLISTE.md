# Musikliste mit ACE-Step-Prompts

**Stand:** 4. Dezember 2026, ACE-Step eingerichtet am 5. Dezember 2026 · gehört zu [GDD](GDD.md) Kapitel 3 (Sound) und 15.5 (Pipeline) sowie [Umsetzungsplan](UMSETZUNGSPLAN.md) Aufgabe 3.14

Dieses Dokument plant den kompletten Soundtrack: welche Tracks es braucht, wie lang sie sind, wie sie loopen und mit welchem Prompt sie in **ACE-Step 1.5** lokal erzeugt werden. Eiswagen-Bimmel, Jingles und Stinger stehen getrennt in [Kapitel 6](#6-bimmel-jingles-und-stinger-nicht-mit-ace-step), weil sie nicht aus ACE-Step kommen sollen.

---

## Inhalt

1. [Kurzfassung](#1-kurzfassung)
2. [Rechtliches: Lizenz und Steam-Offenlegung](#2-rechtliches-lizenz-und-steam-offenlegung)
3. [Arbeitsweise mit ACE-Step 1.5](#3-arbeitsweise-mit-ace-step-15)
4. [Stilrahmen pro Biom](#4-stilrahmen-pro-biom)
5. [Trackliste](#5-trackliste)
6. [Bimmel, Jingles und Stinger (nicht mit ACE-Step)](#6-bimmel-jingles-und-stinger-nicht-mit-ace-step)
7. [Umsetzung in Godot](#7-umsetzung-in-godot)
8. [Reihenfolge und Umfang](#8-reihenfolge-und-umfang)
9. [Quellen](#9-quellen)

---

## 1. Kurzfassung

- **Reicht ACE-Step 1.5 lokal?** Ja, für Entwürfe und fertige Loops. Das Modell läuft laut Herstellerangabe mit unter 4 GB VRAM, erzeugt Stücke von 10 s bis 10 min und lässt BPM, Tonart, Taktart und Länge fest vorgeben. Für Stufen-Varianten (Cover), Nahtreparatur (Repaint) und Einzelspuren (Lego/Extract, nur Base-Modelle) sind die Werkzeuge eingebaut. Mit 8–16 GB VRAM läuft die empfohlene Kombination *turbo + 1.7B LM*; die XL-Modelle brauchen mindestens 12 GB.
- **Umfang:** 43 Musik-Tracks für den vollen Stand 1.0 inklusive Zusatzmodi, davon **13 für die Demo** (siehe [Kapitel 8](#8-reihenfolge-und-umfang)).
- **Steam-Hinweis:** Musik aus ACE-Step ist nach den aktuellen Steam-Regeln **offenlegungspflichtig**. Entschieden am 04.12.2026: Die ACE-Step-Musik wird final verwendet und offengelegt (GDD 17.1).
- **Fester Rahmen pro Biom:** gleiche BPM, Tonart und Instrumentierung für alle Tracks eines Bioms. Dadurch passen Intensitätsstufen, Lieferstopp-Version und Stinger zusammen, und die Lautsprecher-Waffe („Schockwelle im Takt der Musik“, GDD 7.1) kennt den Takt.

---

## 2. Rechtliches: Lizenz und Steam-Offenlegung

Geprüft am 04.12.2026 per Websuche. Keine Rechtsberatung; vor dem Online-Gang der Steam-Seite noch einmal prüfen.

### 2.1 Lizenz von ACE-Step 1.5

- **Code und Modellgewichte: MIT-Lizenz** (GitHub-Repository und Hugging-Face-Modellkarte `acestep-v15-base`). Die XL-Varianten wurden nicht einzeln geprüft; vor Nutzung kurz deren Modellkarte ansehen.
- **Kommerzielle Nutzung der Ergebnisse:** Die Modellkarte sagt ausdrücklich, dass die erzeugte Musik kommerziell genutzt werden darf („Commercial-Ready“). Als Trainingsdaten nennt sie lizenzierte Musik, lizenzfreie Daten und synthetische Daten.
- **Einschränkungen:** Der Hersteller übernimmt keine Haftung für Missbrauch und empfiehlt, die Originalität der Ergebnisse selbst zu prüfen. Praktisch heißt das: keine Künstler- oder Songnamen in Prompts, und jeden fertigen Track einmal anhören, ob er zu nah an einem bekannten Stück liegt.
- **Urheberrecht am Ergebnis:** Rein KI-erzeugte Musik ist nach verbreiteter Auffassung (US Copyright Office, deutsches „persönliche geistige Schöpfung“-Kriterium) kaum geschützt. Andere könnten den Soundtrack also eher übernehmen. Eigene Bearbeitung (Schnitt, Arrangement, eingespielte Melodien, Bimmel-Motiv) stärkt die Position. Projektdateien, Prompts und Seeds aufheben (siehe 3.4), damit die Herkunft belegbar ist.
- **Streamer-Modus (GDD 13):** Selbst erzeugte Musik mit MIT-Modell ist für Streams unproblematisch, solange niemand die Tracks bei Content-ID-Diensten anmeldet. Den Soundtrack selbst **nicht** bei Content ID registrieren lassen.

### 2.2 Steam-Offenlegung für KI-Inhalte

- Valve hat das Formular im **Januar 2026** präzisiert: Offenzulegen ist KI-Nutzung für Inhalte, die **mit dem Spiel ausgeliefert und von Spielern konsumiert** werden, ausdrücklich auch „sound“, sowie für Marketing-Material. Reine Effizienz-Werkzeuge im Hintergrund (z. B. Code-Assistenten) fallen nicht darunter.
- Die Kategorie „pre-generated“ meint Inhalte, die „mit Hilfe von KI-Werkzeugen erstellt“ wurden. Eine Ausnahme für nachträglich von Hand bearbeitete Inhalte ist in den Berichten nicht erwähnt.
- **Folge für dieses Projekt:** Wird Musik aus ACE-Step im Spiel, in der Demo oder im Trailer verwendet, gehört sie in die KI-Offenlegung, und die Store-Seite zeigt einen KI-Hinweis. Für Code, Blockbench-Blockouts mit Handfeinschliff und Texte bleibt die Einschätzung aus GDD 15.5 unverändert.
- **Entschieden am 04.12.2026:** Die ACE-Step-Musik wird final in Spiel, Demo und Trailer verwendet und offengelegt (GDD 17.1). Der Text für Steam-Formular und Store-Seite steht in [KI-OFFENLEGUNG.md](KI-OFFENLEGUNG.md) (Linie „offen“, 05.12.2026). Er nennt neben der Musik auch die KI-Rohformen der Modelle und KI-Textentwürfe; der frühere Satz „Grafik, Code-Design und Texte sind von Menschen gemacht“ gilt nicht mehr, weil er nicht stimmt (Review 7.3).

---

## 3. Arbeitsweise mit ACE-Step 1.5

### 3.0 Einrichtung auf Sebastians Rechner (05.12.2026)

ACE-Step 1.5 läuft über ComfyUI (`E:\Comfy\ComfyUI_windows_portable`, ROCm auf der RX 7900 XT, Modell `acestep_v1.5_turbo`). Aufruf mit dem Skript der Spiele-Basis, das ComfyUI bei Bedarf selbst startet und neben jede Datei eine `.json` mit Seed und Prompt legt:

```powershell
E:\Comfy\ComfyUI_windows_portable\python_embeded\python.exe E:\Claude\Spiele-Basis\werkzeuge\skripte\ace_step.py --tags "[Instrumental] <caption>, <gemeinsamer Klang>" --bpm 168 --tonart "E minor" --sekunden 60 --seed 1002 --aus E:\Claude\Spiele-Basis\assets\two-behind-the-wheel\generiert\ace-step\<id>.ogg
```

60 s Musik brauchen 19 bis 35 s. Die drei Proben vom 05.12.2026 (`probe_menu_titel`, `probe_b1_strand_stufe1`, `probe_boss_krabbe`) stehen in [musik_log.csv](musik_log.csv).

### 3.1 Modelle und Einstellungen

| Zweck | Modell | Hinweis |
| :--- | :--- | :--- |
| Alltag, schnelle Varianten | `acestep-v15-turbo` + 1.7B LM | 8 Schritte, Standard der Entwickler |
| beste Qualität für finale Tracks | `acestep-v15-xl-sft` | ≥ 12 GB VRAM, 50 Schritte |
| Einzelspuren (Stems), Spuren ergänzen | `acestep-v15-base` bzw. `-xl-base` | einzige Modelle mit `extract`, `lego`, `complete` |

**Feste Parameter für jeden Track:**

- `lyrics`: `[Instrumental]` bzw. nur Struktur-Tags (siehe unten); `instrumental = true`
- `bpm`, `keyscale`, `timesignature`: immer aus dem Biom-Rahmen in [Kapitel 4](#4-stilrahmen-pro-biom) setzen, **nicht** vom LM wählen lassen
- `duration`: siehe Trackliste (Erzeugungslänge, etwas länger als der fertige Loop)
- `batch_size`: 4–8, dann die beste Variante wählen
- `seed`: notieren, sobald eine Variante gefällt

**Prompt-Aufbau:** Die Prompts sind auf Englisch, weil das Modell damit am zuverlässigsten arbeitet. Die `caption` (max. 512 Zeichen) beschreibt Stil, Instrumente, Stimmung und Klang. Die `lyrics` tragen nur den zeitlichen Ablauf als Struktur-Tags, z. B.:

```
[Intro - drums only]
[Main Theme - surf guitar]
[Variation - organ]
[Main Theme - full band]
```

Caption und Struktur-Tags dürfen sich nicht widersprechen. Keine Künstler-, Band- oder Songnamen verwenden.

### 3.2 Intensitätsstufen mit Cover

GDD 3 verlangt Musik, die „mit der Gefahr lauter wird“. Jedes Biom bekommt deshalb drei Stufen desselben Stücks:

1. **Stufe 1** per `text2music` erzeugen (Etappe 1).
2. **Stufe 2 und 3** per `cover` aus Stufe 1 erzeugen: Stufe 1 als `src_audio`, gleiche BPM/Tonart/Länge, Caption der höheren Stufe, `audio_cover_strength` etwa 0,6–0,8. So bleiben Harmonien und Form gleich, und das Spiel kann taktgenau überblenden.
3. Anhören, ob die Akkordfolgen wirklich übereinanderpassen. Wenn nicht, Stärke erhöhen oder neuen Seed nehmen.

### 3.3 Loops bauen

1. Länge eines Loops in ganzen Takten wählen (meist 32 oder 64 Takte). Länge in Sekunden = Takte × Schläge pro Takt × 60 / BPM.
2. Mit etwa 20–30 s Zugabe erzeugen, dann im Audio-Editor (z. B. Audacity oder Reaper) auf den ersten Schlag des ersten vollen Taktes und den ersten Schlag nach dem letzten Takt schneiden.
3. Knackt oder springt die Naht, das Ende per `repaint` (3–90 s Bereich) neu erzeugen lassen, mit dem Anfang als Kontext. Alternativ 10–20 ms Überblendung an der Naht.
4. Tempo nachmessen (z. B. per Python mit librosa). ACE-Step hält die BPM meist gut; weicht der Track ab, ist er für die Lautsprecher-Waffe unbrauchbar und wird neu erzeugt.
5. Lautheit angleichen: Spiel-Loops auf etwa −16 LUFS integriert, Menüs −18 LUFS, Spitzen unter −1 dBTP.
6. Export als OGG Vorbis (Qualität 6), 44,1 kHz, Stereo.

### 3.4 Ablage und Nachweis

- Rohdateien (FLAC) und Projektdateien nicht ins Spiel-Repo, sondern in einen Ordner auf Sebastians Rechner, `E:\Claude\Spiele-Basis\assets\two-behind-the-wheel\quelle\` (Ausgaben von ACE-Step nach `assets\two-behind-the-wheel\generiert\`).
- Pro Track eine Zeile in [`docs/musik_log.csv`](musik_log.csv): Track-ID, Modell, Seed, Caption, BPM, Tonart, Datum, gewählte Variante, Bearbeitungsschritte. Das dient als Herkunftsnachweis (Kapitel 2) und macht Neuerzeugung möglich.
- Ins Repo kommen nur die fertigen OGGs unter `game/audio/music/` mit der Track-ID als Dateiname, z. B. `b1_strand_stufe1.ogg`.

---

## 4. Stilrahmen pro Biom

Grundton aus GDD 3: **Surf-Rock und Schlager-Parodien**, komisch, nie düster. Alle Tracks eines Bioms teilen BPM, Tonart, Taktart und Kerninstrumente. Stufe 1 ist sparsam, Stufe 2 die volle Band, Stufe 3 dieselbe Band mit Zusatzschicht und mehr Druck.

| Biom | Genre-Rahmen | BPM | Tonart | Takt | Kerninstrumente | Stimmung | Stufe-3-Schicht |
| :--- | :--- | :---: | :--- | :---: | :--- | :--- | :--- |
| **B1 Strandpromenade** | 60er-Surf-Rock | 168 | E minor | 4/4 | Twangy E-Gitarre mit Federhall, Tremolo-Picking, Kombo-Orgel, E-Bass, Surf-Schlagzeug | sonnig, frech, etwas hektisch | Bariton-Saxofon, Bläser-Stabs, Handclaps |
| **B2 Campingplatz** | Schlager-Parodie mit Country-Polka | 132 | G major | 4/4 | Akkordeon, Banjo, Ukulele, Lagerfeuer-Akustikgitarre, Kontrabass, Besen-Snare, Pfeifen | gemütlich, schunkelnd, leicht schief | E-Gitarre, Kazoo, Mitklatschen |
| **B3 Kleingartenkolonie** | Blaskapellen-Schlager trifft Disco | 140 | Bb major | 4/4 | Tuba, Trompeten, Klarinette, Posaune, Glockenspiel, Marschtrommel | spießig-fröhlich, übertrieben ordentlich | Disco-Hi-Hats, Four-on-the-Floor, Synth-Streicher |
| **B4 Seebrücke und Hafen** | Shanty-Surf | 150 | D minor | 4/4 | Akkordeon, Fiddle, Surf-Gitarre, Stampfen, Bass, Männerchor-Rufe ohne Text („hey!“, „ho!“) | rau, salzig, kumpelhaft | Tin Whistle, Bodhrán-Wirbel, Chor lauter |
| **B5 Vulkan-Freizeitpark** | Surf-Metal mit Kirmesorgel | 176 | C minor | 4/4 | verzerrte Surf-Gitarre, Dampforgel (Kalliope), Pauken, Doublebass-Schlagzeug, Chor ohne Text | übertrieben dramatisch, Achterbahn-Gefühl | Kirchenorgel, Gong, Chor im Fortissimo |
| **Zentrale/Menüs** | Lounge-Schlager, Büro-Easy-Listening | 104 | F major | 4/4 | E-Piano, Vibrafon, gestopfte Trompete, gezupfter Bass, Bossa-Groove | entspannt, ironisch-geschäftig | – |

**Gemeinsamer Klang aller Tracks (an jede Caption anhängen):**
`retro low-fi mix, slightly lo-fi tape warmth, playful, comedic, video game soundtrack, instrumental, clean loopable ending`

---

## 5. Trackliste

**Legende:** *Erz.* = Erzeugungslänge in ACE-Step (`duration`), *Loop* = Länge des fertigen Loops. Prompts sind die `caption`; der gemeinsame Klang aus Kapitel 4 wird jeweils angehängt. Wo nichts anderes steht, gilt `lyrics = [Instrumental]` plus die genannten Struktur-Tags.

### 5.1 Menüs und Rahmen

| ID | Wo | Erz. / Loop | Loop-Hinweis | Prompt (caption) |
| :--- | :--- | :--- | :--- | :--- |
| `menu_titel` | Titelbildschirm | 150 s / 64 Takte ≈ 110 s (bei 140 BPM) | Intro 4 Takte einmalig, dann Loop | `main theme of a comedic co-op driving game, surf rock meets German schlager, twangy reverb guitar melody, accordion counter-melody, ice cream truck glockenspiel motif, upbeat, catchy, 140 BPM, Bb major` · Tags: `[Intro - glockenspiel] [Main Theme - surf guitar] [Chorus - full band, accordion] [Main Theme - full band]` |
| `menu_zentrale` | Firmenzentrale (Meta, Werkstatt, Freischalten) | 180 s / 64 Takte ≈ 148 s | nahtloser Loop, kein Intro | `lounge schlager office easy listening, electric piano, vibraphone, muted trumpet, plucked upright bass, light bossa groove, relaxed but busy, corporate hold music parody` |
| `menu_lobby` | Lobby, Warten auf Partner (Friend's Pass, Einladung) | 90 s / 32 Takte ≈ 74 s | nahtlos, leise abmischen | `minimal waiting music, vibraphone and soft bossa drums, gentle and patient, telephone hold music, sparse, light` |
| `hof_onboarding` | Innenhof von Speedy Späti, Tutorial (GDD 11.3) | 75 s / 32 Takte ≈ 55 s (bei 140 BPM) | nahtlos; Hupen-Moment mit Stinger überlagern | `warm-up rehearsal of a surf band in a backyard, drums and bass groove, short guitar licks, playful anticipation, getting ready to leave, light percussion, 140 BPM` |
| `ergebnis_lieferung` | Rundenende Auslieferung, Duo-Statistik | 60 s / 16 Takte | Anfang 2 Takte als Stinger nutzbar, Rest loopt | `triumphant comedic victory theme, surf guitar fanfare, brass hits, accordion flourish, cheerful, celebratory, schlager ending` |
| `ergebnis_wrack` | Rundenende Wrack, Duo-Statistik | 60 s / 16 Takte | wie oben | `sad comedic defeat theme, slow detuned accordion, sliding trombone, out-of-tune guitar, melancholic but funny, wobbly` |
| `credits` | Abspann | 180 s / kein Loop | durchkomponiert, Ende ausklingen lassen | `full-length credits song, surf rock and schlager medley, all main themes in sequence, warm, nostalgic, big finish` · Tags: `[Intro] [Theme A - surf] [Theme B - accordion] [Theme C - brass] [Finale - full band] [Outro]` |
| `trailer` | Steam-Trailer, Clips zum Demo- und EA-Start | 95 s / kein Loop | Aufbau in 3 Stufen, harter Schluss auf Schlag | `trailer music for a chaotic co-op ice cream truck game, starts with lonely ice cream truck chime, builds into frantic surf rock with brass, stops for a comedic pause, explodes into finale, hard stop` · Tags: `[Intro - glockenspiel] [Build] [Drop - full band] [Break - silence] [Finale] [Hard Stop]` |

Pause und Kartenwahl (6 s Bullet-Time) bekommen **keinen eigenen Track**: Die laufende Musik wird per Tiefpass gefiltert und verlangsamt (siehe Kapitel 7).

### 5.2 Kampagne pro Biom

Jedes Biom hat dieselbe Struktur. Etappe 1 = Stufe 1, Etappe 2 und 3 = Stufe 2, Final-Sprint = Stufe 3 (GDD 11.2). Bosse siehe 5.3.

| Track-Typ | Wann | Erz. / Loop | Erzeugung |
| :--- | :--- | :--- | :--- |
| `stufe1` | Etappe 1 (0:30–4:00) | 210 s / 96 Takte | `text2music` |
| `stufe2` | Etappe 2 und 3 (4–12 min) | 210 s / 96 Takte | `cover` aus Stufe 1 |
| `stufe3` | Final-Sprint (12–15 min) | 210 s / 96 Takte | `cover` aus Stufe 1 |
| `lieferstopp` | 20 s in der Lieferzone (GDD 5.3) | 60 s / 16 Takte | `cover` aus Stufe 1 mit Muzak-Caption, gleiche BPM |

**Lieferstopp-Idee:** Beim Einfahren in die Zone wechselt die Musik taktgenau zur Warteschleifen- bzw. Drive-Thru-Fassung desselben Biom-Themas (Bossa, Vibrafon, Fahrstuhlmusik). Das ist ein Gag, der zugleich klar signalisiert: „Ihr seid in der Zone“. Nach 20 s geht es mit einem Stinger zurück in die laufende Stufe.

#### B1 Strandpromenade (168 BPM, E minor, 4/4) · Early Access, Demo

| ID | Prompt (caption) |
| :--- | :--- |
| `b1_strand_stufe1` | `1960s surf rock instrumental, twangy reverb-drenched electric guitar melody, tremolo picking, combo organ chords, walking bass, light surf drums, sunny boardwalk, cheeky, 168 BPM, E minor` · Tags: `[Intro - drums] [Main Theme - guitar] [Variation - organ] [Main Theme - guitar]` |
| `b1_strand_stufe2` | `1960s surf rock instrumental, full band, driving surf drums with tom fills, double-tracked reverb guitar melody, fast tremolo picking, combo organ stabs, energetic, chaotic beach chase, 168 BPM, E minor` |
| `b1_strand_stufe3` | `frantic 1960s surf rock, full band at maximum energy, baritone saxophone riffs, brass stabs, handclaps, screaming reverb guitar, pounding drums, comedic panic, final sprint, 168 BPM, E minor` |
| `b1_strand_lieferstopp` | `elevator muzak bossa nova version of a surf rock theme, soft vibraphone melody, nylon guitar, brushed drums, gentle, drive-thru waiting music, 168 BPM half-time feel, E minor` |

#### B2 Campingplatz (132 BPM, G major, 4/4) · Early Access

| ID | Prompt (caption) |
| :--- | :--- |
| `b2_camping_stufe1` | `comedic German schlager parody with country polka, accordion melody, banjo picking, ukulele strums, campfire acoustic guitar, upright bass, brush snare, cozy campsite, swaying, slightly off-key charm, 132 BPM, G major` · Tags: `[Intro - banjo] [Main Theme - accordion] [Verse - whistling] [Main Theme - accordion]` |
| `b2_camping_stufe2` | `upbeat schlager country polka, full band, oompah bass, fast banjo, accordion and fiddle trading melody, stomping rhythm, campers in chaos, energetic, 132 BPM, G major` |
| `b2_camping_stufe3` | `wild schlager country polka at full speed, electric guitar joins, kazoo solo, crowd handclaps, frantic accordion, pounding drums, comedic mayhem at the campsite, 132 BPM, G major` |
| `b2_camping_lieferstopp` | `elevator muzak version of a schlager polka, soft accordion and vibraphone, light bossa drums, sleepy campsite reception waiting music, 132 BPM, G major` |

#### B3 Kleingartenkolonie (140 BPM, Bb major, 4/4) · Early Access

| ID | Prompt (caption) |
| :--- | :--- |
| `b3_garten_stufe1` | `German brass band schlager, tuba bass line, trumpets and clarinet melody, glockenspiel accents, marching snare, neat suburban allotment garden, overly orderly and cheerful, 140 BPM, Bb major` · Tags: `[Intro - tuba] [Main Theme - trumpets] [Variation - clarinet] [Main Theme - full brass]` |
| `b3_garten_stufe2` | `brass band schlager meets disco, tuba and trombone bass, trumpet melody, four-on-the-floor kick, glockenspiel, garden gnome army marching, energetic, 140 BPM, Bb major` |
| `b3_garten_stufe3` | `full schlager disco brass explosion, disco hi-hats, synth strings, screaming trumpets, funky tuba, four-on-the-floor, garden gnome mayhem, comedic chaos, 140 BPM, Bb major` |
| `b3_garten_lieferstopp` | `elevator muzak version of a brass band schlager, soft muted trumpet, vibraphone, bossa drums, allotment garden clubhouse waiting music, 140 BPM, Bb major` |

#### B4 Seebrücke und Hafen (150 BPM, D minor, 4/4) · während Early Access

| ID | Prompt (caption) |
| :--- | :--- |
| `b4_hafen_stufe1` | `sea shanty surf rock instrumental, accordion and fiddle melody, reverb surf guitar, foot stomping, bass, wooden pier, salty and rowdy, wordless male crew shouts hey and ho, 150 BPM, D minor` · Tags: `[Intro - stomps] [Main Theme - accordion] [Variation - fiddle] [Main Theme - full band]` |
| `b4_hafen_stufe2` | `driving sea shanty surf rock, full band, fast fiddle, surf guitar riffs, loud stomps and claps, wordless crew chant, stormy harbor chase, 150 BPM, D minor` |
| `b4_hafen_stufe3` | `furious sea shanty surf rock, tin whistle lead, bodhran rolls, distorted surf guitar, huge wordless crew chorus, storm at full force, comedic panic, 150 BPM, D minor` |
| `b4_hafen_lieferstopp` | `elevator muzak version of a sea shanty, soft accordion, vibraphone, gentle bossa drums, harbor office waiting music, 150 BPM, D minor` |

#### B5 Vulkan-Freizeitpark (176 BPM, C minor, 4/4) · Version 1.0

| ID | Prompt (caption) |
| :--- | :--- |
| `b5_vulkan_stufe1` | `surf rock with theme park steam calliope, overdriven reverb guitar, carnival organ melody, timpani hits, rollercoaster excitement, mischievous, 176 BPM, C minor` · Tags: `[Intro - calliope] [Main Theme - guitar] [Variation - calliope] [Main Theme - full band]` |
| `b5_vulkan_stufe2` | `surf metal with carnival calliope, distorted surf guitar riffs, double bass drums, timpani, wordless choir pads, volcanic theme park chaos, dramatic but funny, 176 BPM, C minor` |
| `b5_vulkan_stufe3` | `over-the-top surf metal finale, church organ, gong hits, fortissimo wordless choir, shredding surf guitar, calliope madness, lava and rollercoasters, epic comedic climax, 176 BPM, C minor` |
| `b5_vulkan_lieferstopp` | `elevator muzak version of a carnival theme, soft calliope and vibraphone, bossa drums, theme park ticket booth waiting music, 176 BPM half-time feel, C minor` |

### 5.3 Bosse

Bosse erscheinen in Minute 7 und 14 (GDD 10.3). Boss-Tracks übernehmen BPM und Tonart des Bioms, in dem sie laufen; die Prompts unten sind für B1 geschrieben. Für andere Biome BPM, Tonart und die Biom-Instrumente austauschen, oder per `cover` aus dem B1-Boss eine Biom-Fassung machen (`audio_cover_strength` 0,3–0,5 für mehr Stilwechsel).

| ID | Boss | Erz. / Loop | Prompt (caption) |
| :--- | :--- | :--- | :--- |
| `boss_krabbe` | Riesen-Strandkorb-Krabbe | 150 s / 64 Takte | `comedic boss battle surf rock, heavy palm-muted reverb guitar, sideways crab-walk rhythm, low brass stabs, snapping percussion like claws, menacing but silly, 168 BPM, E minor` · Tags: `[Intro - warning brass] [Main Theme - heavy guitar] [Break - percussion] [Main Theme - full band]` |
| `boss_moewenkoenig` | König der Möwen | 150 s / 64 Takte | `regal comedic boss theme, pompous fanfare trumpets, harpsichord, surf guitar, shrill piccolo bird calls, arrogant royal march, thief king of the seagulls, 168 BPM, E minor` |
| `boss_abschluss_<biom>` | Abschlussboss Minute 14 im Early Access, je Biom (B1–B4) | 150 s / 64 Takte | `final boss version of the [Biom] theme, everything doubled, choir, timpani, heaviest instruments of the biome, desperate and huge, comedic epic` · **hängt an GDD 17.2/7** (eigener Boss pro Biom oder stärkere Variante); bis dahin reicht Stufe 3 + Boss-Stinger |
| `boss_kunde_jagd` | Der Kunde, Phase Verfolgungsjagd (1.0) | 180 s / 64 Takte | `final boss chase music, frantic surf metal, calliope, choir shouting wordless, giant mutant hunting the ice cream truck, relentless, 176 BPM, C minor` |
| `boss_kunde_abwehr` | Der Kunde, Phase Abwehr (1.0) | 180 s / 64 Takte | `cover` aus `boss_kunde_jagd`: `final boss defense phase, slower half-time groove, crushing organ chords, heavy timpani, choir, standing your ground, 176 BPM half-time feel, C minor` |

### 5.4 Spielmodus Zombiemeister (GDD 12.1)

Beide Spieler hören unterschiedliche Musik, weil jeder Client selbst abspielt: Der Fahrer hört die normale Biom-Musik (Stufen wie in der Kampagne), der Zombiemeister hört seine eigene Schurken-Musik.

| ID | Wer / wann | Erz. / Loop | Prompt (caption) |
| :--- | :--- | :--- | :--- |
| `zm_meister_planung` | Zombiemeister, während er Budget verteilt | 150 s / 48 Takte | `sneaky comedic villain march, pizzicato strings, bassoon melody, tuba, tiptoeing snare, evil garden gnome general planning an attack, mischievous, 110 BPM, A minor` |
| `zm_meister_angriff` | Zombiemeister, nach großen Wellen und Boss-Freigabe | 150 s / 48 Takte | `cover` aus `zm_meister_planung`: `triumphant villain march, full brass, marching drums, evil laughter-like trombone glissandos, garden gnome army attacking, 110 BPM, A minor` |
| `zm_seitenwechsel` | Pause zwischen den Hälften | 45 s / 16 Takte | `short comedic intermission jingle, villain march theme played on music box and vibraphone, ironic calm` |

### 5.5 Spielmodus Duell und Wettkampf 1:1 / 2:2 (GDD 12.1)

Eigene Musik, damit sich der Wettkampf klar vom Koop unterscheidet: Surf-Western-Showdown.

| ID | Wann | Erz. / Loop | Prompt (caption) |
| :--- | :--- | :--- | :--- |
| `duell_kampf` | Hauptteil des Duells | 210 s / 96 Takte | `spaghetti western surf rock showdown, twangy baritone guitar, whistled melody, galloping drums, trumpet duel, rivalry between two ice cream trucks, competitive and cheeky, 156 BPM, A minor` · Tags: `[Intro - whistle] [Main Theme - guitar] [Duel - trumpet] [Main Theme - full band]` |
| `duell_schlussminute` | letzte 60 s oder knapper Punktestand | 120 s / 48 Takte | `cover` aus `duell_kampf`: `frantic final minute of a western surf showdown, faster drums, ticking clock percussion, screaming trumpets, tension, 156 BPM, A minor` |
| `duell_lobby` | Team- und Fahrzeugwahl | 90 s / 32 Takte | `relaxed western saloon lounge, slide guitar, honky-tonk piano, brushed drums, teams getting ready, 104 BPM, A minor` |
| `duell_sieg` | Siegerbildschirm | 45 s / 16 Takte | `western victory theme, triumphant trumpet and whistle, surf guitar flourish, cheeky celebration` |

Solo-Doppelsteuerung, Online- und Couch-Koop nutzen die Kampagnen-Musik, sie brauchen nichts Eigenes.

---

## 6. Bimmel, Jingles und Stinger (nicht mit ACE-Step)

Kurze Klänge unter etwa 5 s erzeugt ACE-Step schlecht (Mindestlänge 10 s, und kurze Stücke enden selten sauber). Sie werden deshalb **selbst gebaut** oder **als SFX gekauft**. Alles Musikalische hier richtet sich nach der Tonart des laufenden Bioms; am einfachsten wird jeder musikalische Stinger in den sechs Tonarten aus Kapitel 4 transponiert abgelegt (Godot kann per `pitch_scale` auch umrechnen, das klingt bei kurzen Klängen meist gut genug).

**Quellen-Spalte:** *selbst* = mit dem Python-SFX-Skript (Umsetzungsplan 3.13), einem Synth oder einer DAW bauen; *Schnitt* = aus einem fertigen ACE-Step-Track ausschneiden (Schlussakkord, Fanfare); *kaufen* = lizenzfreie SFX-Bibliothek mit kommerzieller Lizenz (z. B. das kostenlose GDC-Paket von Sonniss oder einzelne Packs; Lizenz pro Paket prüfen und im Repo notieren).

| ID | Was | Länge | Quelle | Hinweis |
| :--- | :--- | :--- | :--- | :--- |
| `bimmel_eiswagen` | **Eiswagen-Bimmel**, Sonderfähigkeit „lockt Gegner an“ (GDD 9), Musik-Build (7.4), Bimmel-Mega-Magnet (8.1) | 4–8 Takte, 3–6 s | **selbst** | Eigene Melodie komponieren (kein bekanntes Eiswagen-Lied), Glockenspiel/Spieluhr-Klang, leicht verstimmt. Wichtigstes Wiedererkennungs-Motiv des Spiels: taucht auch in `menu_titel` und `trailer` auf. Als MIDI und in allen sechs Tonarten ablegen, damit sie im Takt über der Musik liegt. **Umgesetzt 19.12.2026** als Leitmotiv im Code (`core/Audio/Leitmotiv.cs`) mit Varianten für Menü, Boss, Sieg, Wrack und Lockvogel, Tonart folgt dem Biom (PROTOTYP.md) |
| `bimmel_lockvogel` | Lockvogel-Bimmel im Duell (Sabotage) | 2–3 s | selbst | Bimmel-Motiv schief und schneller (umgesetzt 19.12.2026, Variante „Lockvogel“) |
| `stinger_levelup` | Level-up, Kartenwahl beginnt | 1–1,5 s | selbst | aufsteigendes Glockenspiel-Arpeggio |
| `stinger_karte_gewaehlt` | Karte gewählt | 0,5 s | selbst | |
| `stinger_kompromiss` | Kompromiss-Karte durchgedrückt (Kapitänstoken) | 1 s | selbst | schiefer Akkord, Augenzwinkern |
| `stinger_evolution` | Evolutions-Kiste, Waffen-Evolution | 2–3 s | Schnitt + selbst | Fanfare aus Stufe 3 + Glitzer |
| `stinger_sonderkarte` | Gemeinsame Sonderkarte, Engelschor (GDD 13) | 3–4 s | kaufen | Chor-„Aaah“ aus SFX-Bibliothek, dazu Bimmel |
| `stinger_dachsprung` | Dachsprung/Rollentausch | 1 s | selbst | Whoosh + kurzer Gitarren-Slide |
| `stinger_lieferstopp_an` | Lieferzone erscheint | 1,5 s | selbst | Ding-Dong wie Ladenklingel |
| `stinger_lieferstopp_ok` | Lieferung erfüllt | 2 s | Schnitt | Schlusstakt aus `<biom>_lieferstopp` + Kassen-„Ka-Ching“ (kaufen) |
| `stinger_lieferstopp_verpasst` | Lieferung ignoriert, Inspektor kommt | 2 s | selbst | Trillerpfeife (kaufen) + Posaunen-„Wah-wah“ |
| `stinger_inspektor` | Ordnungsamt-Inspektor erscheint | 2–3 s | selbst | Amtsstempel-Schlag + kurzes Bürokraten-Motiv auf Fagott |
| `stinger_boss_an` | Boss-Ankündigung (Min. 7 und 14) | 3 s | Schnitt | Intro-Takte aus dem Boss-Track |
| `stinger_boss_besiegt` | Boss besiegt | 3 s | Schnitt | Schlussakkord aus `stufe3` + Gong |
| `stinger_chefin_funk` | Funkgerät der Chefin an/aus | 0,3 s | selbst | Knacken und Rauschen, gleiche Filterkette wie die Sprachaufnahmen (FFmpeg) |
| `stinger_auftrag_ok` / `_fail` | Zusatzauftrag der Chefin erfüllt / gescheitert | 1 s | selbst | |
| `stinger_wrack` | Fahrzeug wird zum Wrack | 2–3 s | kaufen + selbst | Crash und Blech (kaufen), danach absteigendes Spieluhr-Motiv (Spieluhr umgesetzt 19.12.2026: Leitmotiv läuft in Moll ab; Crash aus dem SFX-Modell) |
| `stinger_auslieferung` | Auslieferung beim Kunden | 2 s | Schnitt | Anfang von `ergebnis_lieferung` |
| `stinger_tor_auf` | Onboarding: Tor öffnet sich nach gemeinsamem Hupen | 2 s | selbst | |
| `stinger_zm_welle` | Zombiemeister lässt eine Welle los | 1 s | selbst | Marschtrommel-Wirbel |
| `stinger_duell_countdown` | Duell: 3-2-1-Los | 4 s | selbst | Western-Glocke, Revolver-Klick (kaufen) |
| `stinger_duell_punkt` | Duell: Kunde weggeschnappt, Treffer am Gegner | 0,5 s | selbst | |
| `hupe_<fahrzeug>` | Hupen der sechs Fahrzeuge + Fahrschulwagen | 0,5–1 s | kaufen oder aufnehmen | eher echte Aufnahmen; Eiswagen-Hupe passend zur Bimmel-Tonart |

Die übrigen Retro-SFX (Schüsse, Treffer, Explosionen, Motor) gehören nicht in diese Liste; sie laufen wie geplant über das Python-Skript (Umsetzungsplan 3.13).

---

## 7. Umsetzung in Godot

Godot 4.3+ hat alles Nötige an Bord; Claude Code kann das im Repo umsetzen (gehört zu Aufgabe 3.14).

**Umgesetzt am 05.12.2026** (Details in [PROTOTYP.md](PROTOTYP.md), Abschnitt „Musik im Spiel“): Statt `AudioStreamInteractive` blendet ein eigener `MusicPlayer` (`game/src/Audio/`) über zwei Spieler; die Regeln (welcher Cue, wann gewechselt wird) liegen enginefrei in `core/Audio/` und sind mit xUnit getestet. Tempo und Takt stehen je Biom in `MusicCatalog` statt in `.tres`-Dateien; Loop, BPM und Takt setzt der Spieler beim Laden, eine Einstellung im Import ist nicht nötig. Tiefpass und 85 % Tempo bei Kartenwahl und Pause sind drin, ebenso die Takt-Uhr (`BeatClock`, Ereignis `Beat`). **Am 10.12.2026 ergänzt:** Gefahr-Lautstärke (Verstärker mit Limiter statt Kompressor, bis +2 dB), Ducking bei Funk (−6 dB, solange die Chefin spricht) und die Lautsprecher-Schockwelle im Takt. Die Welle nimmt den Takt aus der Wiedergabe des Hosts und wartet höchstens 0,3 s; der Gast bekommt sie als Netz-Ereignis, eine gemeinsame Takt-Uhr war deshalb nicht nötig. Details in [PROTOTYP.md](PROTOTYP.md).

- **Import:** OGGs mit `loop = true`, dazu in der Import-Ansicht `bpm`, `beat_count` und `bar_beats` setzen. Damit kann Godot taktgenau wechseln.
- **`AudioStreamInteractive`** pro Biom mit den Clips `stufe1`, `stufe2`, `stufe3`, `lieferstopp`, `boss_*`. Übergänge „am nächsten Takt“ mit kurzer Überblendung (1 Takt). Die Rundenlogik ruft nur noch `switch_to_clip_by_name()` auf.
- **Gefahr-Lautstärke:** Zusätzlich zur Stufe hebt ein Bus-Effekt bei vielen Gegnern auf dem Schirm leicht an (Kompressor + 1–2 dB), damit es „lauter mit der Gefahr“ wird, ohne neue Tracks.
- **Bullet-Time und Pause:** `AudioEffectLowPassFilter` auf dem Musik-Bus (Grenzfrequenz von 20 kHz auf etwa 800 Hz) plus `pitch_scale` 0,85 während der 6 s Kartenwahl.
- **Beat-Signal für die Lautsprecher-Waffe:** Ein kleiner `MusicClock`-Dienst liest die Wiedergabeposition und BPM des laufenden Clips und feuert ein `OnBeat`-Event auf dem Gameplay-Event-Bus (GDD 15.3). Daran hängen Lautsprecher-Schockwelle und Bimmel-Quantisierung.
- **Duck bei Funk:** Funksprüche der Chefin senken die Musik per Sidechain um etwa 6 dB.
- **Daten:** Pro Biom eine `.tres`-Resource `MusicSet` mit BPM, Tonart und den Clip-Pfaden, passend zur bestehenden Daten-Architektur.

---

## 8. Reihenfolge und Umfang

| Paket | Wann | Tracks | Stinger/SFX |
| :--- | :--- | :--- | :--- |
| **Prototyp-Test** (optional, sofort) | Phase 1/2 | `b1_strand_stufe1`, `b1_strand_stufe2` | `bimmel_eiswagen`, `stinger_levelup` |
| **Demo** | bis zum Demo-Start (Phase 4) | `menu_titel`, `menu_zentrale`, `menu_lobby`, `hof_onboarding`, B1 komplett (4), `boss_krabbe`, `boss_moewenkoenig`, `ergebnis_lieferung`, `ergebnis_wrack`, `trailer` = **13** | alle Kampagnen-Stinger |
| **Early-Access-Start** | wenn das Spiel fertig ist (kein festes Datum, 05.12.2026) | + B2 und B3 komplett (8), Abschlussbosse B1–B3 je nach Entscheidung 17.2/7 (0–3) = **21–24** | – |
| **Während Early Access** | | + B4 komplett (4), `boss_abschluss_b4` (0–1) | – |
| **Version 1.0** | Richtwert 4–6 Monate nach EA-Start | + B5 komplett (4), `boss_kunde_jagd`, `boss_kunde_abwehr`, `credits` | – |
| **Zusatzmodi** (Zeitpunkt offen, GDD 17.2) | | Zombiemeister (3), Duell (4) | Zombiemeister- und Duell-Stinger |
| **Gesamt** | | **43** inkl. vier Abschlussboss-Tracks | 23 Einträge |

**Zeitaufwand (Schätzung):** pro Loop-Track etwa 30–60 min (Varianten erzeugen, auswählen, schneiden, Naht prüfen, Lautheit). Für die Demo also rund zwei Arbeitstage, für alles rund vier bis fünf.

---

## 9. Quellen

- ACE-Step 1.5, GitHub (MIT-Lizenz, Funktionen, Hardware): https://github.com/ACE-Step/ACE-Step-1.5
- ACE-Step 1.5, Inferenz-Dokumentation (Parameter `caption`, `lyrics`, `bpm` 30–300, `keyscale`, `timesignature`, `duration` 10–600 s, `[Instrumental]`): https://github.com/ACE-Step/ACE-Step-1.5/blob/main/docs/en/INFERENCE.md
- ACE-Step 1.5, Tutorial (Modellwahl, Struktur-Tags, Cover/Repaint/Lego): https://github.com/ACE-Step/ACE-Step-1.5/blob/main/docs/en/Tutorial.md
- Modellkarte `acestep-v15-base` (MIT, „Commercial-Ready“, Trainingsdaten): https://huggingface.co/ACE-Step/acestep-v15-base
- Paper „ACE-Step 1.5: Pushing the Boundaries of Open-Source Music Generation“ (unter 4 GB VRAM): https://arxiv.org/abs/2602.00744
- GamingOnLinux, 17.01.2026, Steam-KI-Formular: https://gamingonlinux.com/2026/01/valve-tweak-steam-ai-disclosure-form-for-developers-to-clarify-its-for-content-consumed-by-players
- PC Gamer, 16.01.2026, Steam-KI-Formular: https://www.pcgamer.com/software/ai/steam-updates-ai-disclosure-form-to-specify-that-its-focused-on-ai-generated-content-that-is-consumed-by-players-not-efficiency-tools-used-behind-the-scenes/
