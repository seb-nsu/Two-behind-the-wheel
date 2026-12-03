# Meshy-Assetplan

**Stand:** 3. Dezember 2026 · **Bezug:** [GDD](GDD.md) (Kap. 3, 7, 9, 10, 11, 15.5) und [Umsetzungsplan](UMSETZUNGSPLAN.md) (Aufgaben 3.3–3.6, 5.2, 5.4, 7.2)

Dieser Plan legt fest, welche Assets in den nächsten zwei Tagen über Meshy entstehen, in welcher Reihenfolge, mit welchen Prompts, was das an Credits kostet und wie die Ergebnisse nach Godot kommen. Generiert wird erst nach Freigabe. Meshy läuft nur über Sebastians Rechner (Meshy-CLI 0.4.0 über den Meshy-Skill); die Planung entstand in der Cloud.

---

## 1. Was Meshy in diesem Projekt leisten soll

Das GDD sagt: KI nur für Blockout, jedes finale Modell wird von Hand fertiggestellt, Texturen sind handgemachte 64×64- bzw. 128×128-Pixel-Texturen aus einer 32-Farben-Palette (GDD 3 und 15.5). Daraus folgt die Rolle von Meshy:

1. **Blockout statt Blockbench-Rohbau.** Meshy liefert die Grundform als Low-Poly-Mesh. Der Feinschliff (Reduktion, Kanten, UV, Pixel-Textur) bleibt Handarbeit in Blockbench bzw. Blender (Aufgabe 3.4).
2. **Form- und Farbreferenz.** Konzeptbilder und texturierte Varianten dienen als Vorlage für die Pixel-Texturen und für die Silhouetten-Prüfung aus der Spielkamera (−52°/−70°).
3. **Vorrat für spätere Phasen.** Was jetzt mit dem noch verfügbaren Modell entsteht, muss in Phase 5–7 nicht neu erzeugt werden (Biome 4–5, Pizza-Roller, Feuerwehr, Fahrschulwagen, Finalboss).

**Nicht** über Meshy: UI, Karten-Icons, Effekt-Loops, Billboards, Pixel-Texturen (Aseprite, Aufgabe 3.6), Steam-Capsules und Key-Art (KI-Bilder auf der Store-Seite würden einen KI-Hinweis erzwingen), triviale Formen unter ca. 100 Dreiecken (Kisten, Fässer, Poller, XP-Eiswürfel, Zäune: in Blockbench schneller und billiger).

---

## 2. Welches Modell abgeschaltet wird

Recherche vom 3.12.2026 in der offiziellen Meshy-Dokumentation ([Deprecations](https://docs.meshy.ai/en/api/deprecations), [API-Changelog](https://docs.meshy.ai/en/api/changelog), [Web-App-Changelog](https://docs.meshy.ai/en/webapp/changelog), [Modellvergleich](https://help.meshy.ai/en/articles/15697060-meshy-7-vs-meshy-6-vs-meshy-6-lite-which-ai-model-should-you-use)):

| Modell / Funktion | Status | Datum | Nachfolger |
| :--- | :--- | :--- | :--- |
| **Meshy 7** (`meshy-7`) | abgekündigt | seit 18.09.2026, **Abschaltdatum „wird angekündigt“** | Meshy 7.1 |
| Low-Poly-Modus (`model_type: lowpoly`) | abgekündigt | Abschaltung zum 30.10.2026 angekündigt | Smart Topology mit `meshy-t2.5` |
| Meshy T1 (`meshy-t1`) | abgekündigt | Abschaltung zum 30.10.2026 angekündigt | `meshy-t2.5` |
| Meshy 5 | abgeschaltet | 10.10.2026 | Meshy 6 Lite |
| Ultra Mode (Parameter) | ersetzt | 18.09.2026 | `geometry_resolution` 2k/4k |
| Meshy 7.1, Meshy 6, Meshy 6 Lite, Smart Topology T2 und T2.5 | aktiv | – | – |
| **Text-to-Motion „prime“** | wird laut Sebastian (Meshy-Mitteilung) abgeschaltet, Datum noch nachzutragen; nicht in der öffentlichen Doku | – | „swift“ (BVH, 3 Credits) bleibt |
| Meshy 7.5 (inkl. „Add Low-Poly“) | neu, nur Web-App, noch nicht in API/CLI | November 2026 | – |

**Einschätzung:** Öffentlich steht kein Abschaltdatum im Dezember. Der wahrscheinlichste Kandidat ist **Meshy 7**, dessen Datum noch offen ist (Meshy kündigt laut Doku mindestens einen Monat vorher an); möglich ist auch eine Mail an Kunden, die noch nicht in der Doku steht. **Sebastian bitte prüfen, welches Modell und welches Datum in der Meshy-Mitteilung steht.** Die Priorität hängt davon ab:

| Wenn abgeschaltet wird … | Bedeutung für den Plan |
| :--- | :--- |
| Meshy 7 | Kaum Folgen. Meshy 7.1 ist der bessere Nachfolger, der Plan nutzt ohnehin 7.1/T2.5. Höchstens Assets, für die ein Meshy-7-Look gewünscht ist, zuerst. |
| Meshy 6 | Alle „Hero“-Durchläufe (Fahrzeuge, Figuren, Bosse) zuerst mit Meshy 6, weil es die saubersten, geschlossenen Meshes liefert. Tag 1 komplett darauf auslegen. |
| Smart Topology T2 | T2 liefert getrennte Teile (Räder, Aufbauten): alle Fahrzeuge und Waffen-Aufbauten zuerst über T2. |
| Low-Poly-Modus / T1 (falls in der Web-App noch aktiv) | Das wäre der wichtigste Fall für den PS1-Look: alle Fahrzeuge, Gegner und Bosse zuerst im Low-Poly-Modus, danach erst Props. |

**Nachtrag 3.12.:** Abgeschaltet wird laut Sebastian **Text-to-Motion „prime“**. Prime-Clips sind reine Skelett-Animationen (FBX) und hängen an keinem Modell. Sie können deshalb sofort entstehen, noch bevor es Figuren gibt, und kommen als erster Block an Tag 1 (Abschnitt 4.9).

Der Plan unten ist so gebaut, dass er in jedem Fall funktioniert: Die betroffenen Assets werden nur nach vorn gezogen.

---

## 3. Grundsätze

- **Lizenz:** Ausgaben im Free-Plan stehen unter CC BY 4.0. Für kommerzielle Nutzung ohne Namensnennung muss vor dem ersten Durchlauf ein bezahlter Plan aktiv sein (Pro 20 $/Monat oder höher). Plan-Credits verfallen am Monatsende, gekaufte Credits nicht.
- **Ein Stil für alles:** Jeder Prompt endet mit demselben Stil-Block (Abschnitt 7.1). Zuerst entstehen sechs Stil-Referenzbilder; alle Fahrzeuge, Figuren und Bosse gehen danach als Bild-zu-3D mit diesen Referenzen, damit der Look einheitlich bleibt.
- **Low-Poly direkt erzeugen:** Standardroute ist Smart Topology (`meshy-t2.5`, Dreiecke, `target_polycount` 100–30.000). Für Hero-Assets zusätzlich ein Meshy-6/7.1-Durchlauf als detaillierte Formreferenz.
- **Texturen sparsam:** Die finalen Texturen malt Sebastian in Aseprite. Meshy-Texturen nur dort, wo sie als Farbvorlage helfen (Fahrzeuge, Figuren, Bosse). Props und Gegner meist ohne Textur.
- **Keine LOD-Credits:** Godot 4 erzeugt beim Import automatisch LODs (meshoptimizer). Bei den kleinen Dreieckszahlen reicht das. Meshy-Remesh nur, wenn ein Mesh nach dem Import zu dicht ist.
- **Bewegung prozedural:** Das GDD sieht keine Keyframes vor. Ausnahme **(Vorschlag)**: Die zwei Aushilfen bekommen ein Rig und wenige Clips (Dachsprung, Sitzen, Winken, Stolpern), weil der Dachsprung das Clip-Highlight ist. Gegner und Bosse bleiben ohne Rig.
- **Herkunft dokumentieren:** Jedes Asset bekommt einen Eintrag in `art/meshy/MANIFEST.csv` (Prompt, Modell, Task-ID, Datum, Credits, Status Feinschliff). Das ist die Grundlage für die Steam-KI-Prüfung (GDD 17.2/3, Aufgabe 3.20).

---

## 4. Asset-Inventar

**Priorität:** **A** = Prototyp/Vertical Slice (Biom 1, Eiswagen, Rasenmäher, 1. Boss), **B** = Early-Access-Start (Biome 2–3, Müllwagen, Limousine, 2. Boss), **C** = Reserve für EA-Updates und 1.0.
**Route:** **IMG** = Konzeptbild → Bild-zu-3D (Smart Topology), **IMG+H** = zusätzlich Hero-Durchlauf Meshy 6/7.1 texturiert, **TXT** = Text-zu-3D Smart Topology ohne Textur.
**Dreiecke** = Ziel für `target_polycount` (Budget: max. 25.000 Dreiecke pro Frame, GDD 15.1).

### 4.1 Stil-Referenzen (zuerst)

| ID | Inhalt | Zweck |
| :--- | :--- | :--- |
| `ref_stil_fahrzeug` | Eiswagen in 3/4-Ansicht, PS1-Look | Referenz für alle Fahrzeuge |
| `ref_stil_figur` | beide Aushilfen nebeneinander, A-Pose | Proportionen der Figuren |
| `ref_stil_gegner` | Möwe, Krabbe, Gartenzwerg nebeneinander | Gegner-Look, Silhouetten |
| `ref_stil_biom1` | Strandpromenade aus Spielkamera (−52°) | Farbstimmung, Prop-Dichte |
| `ref_stil_prop` | 6 Strand-Props auf einer Tafel | Prop-Look |
| `ref_stil_chefin` | Chefin mit Funkgerät, Brustbild | Funk-Porträt, Figur |

### 4.2 Fahrzeuge

Alle mit Teilen `chassis`, `wheel_fl`, `wheel_fr`, `wheel_rl`, `wheel_rr`, Halterungen `mount_roof`, `mount_side_l`, `mount_side_r`, `mount_front`, `mount_rear` und Sitzpunkten `seat_driver`, `seat_gunner` (Trennung per Auto Split „split wheels“ oder in Blender).

| ID | Fahrzeug | Prio | Route | Dreiecke | Maße L×B×H (m) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `veh_eiswagen` | Eiswagen (Start), Eistüte auf dem Dach, Bimmel | A | IMG+H | 1.500 | 5,5 × 2,2 × 2,8 |
| `veh_rasenmaeher` | Rasenmäher-Traktor mit Mähwerk | A | IMG+H | 1.000 | 2,4 × 1,3 × 1,4 |
| `veh_muellwagen` | Müllwagen, panzerhaft | B | IMG+H | 1.800 | 7,5 × 2,5 × 3,3 |
| `veh_limousine` | Hochzeitslimousine mit Dosenkette | B | IMG+H | 1.500 | 7,0 × 2,0 × 1,5 |
| `veh_pizzaroller` | Pizza-Roller mit Beiwagen | C | IMG+H | 900 | 2,2 × 1,6 × 1,3 |
| `veh_feuerwehr` | Feuerwehr-Oldtimer mit Wasserkanone | C | IMG+H | 1.800 | 6,5 × 2,3 × 2,8 |
| `veh_fahrschule` | Fahrschulwagen mit Dachschild, Doppelpedal | C | IMG+H | 1.200 | 4,2 × 1,8 × 1,6 |
| `veh_wrack` | ausgebranntes Wrack (Anzapfen, Crash) | B | TXT | 600 | wie Eiswagen |

### 4.3 Waffen-Aufbauten

| ID | Aufbau | Prio | Route | Dreiecke |
| :--- | :--- | :--- | :--- | :--- |
| `wpn_softeis_werfer` | Softeis-Werfer (Dach, Hauptwaffe) | A | IMG | 300 |
| `wpn_waffelrad` | Waffelrad-Säge (Seite) | A | IMG | 200 |
| `wpn_streuselkanone` | Streuselkanone (Heck) | A | IMG | 250 |
| `wpn_sahne_moerser` | Sahne-Mörser (Dach) | A | IMG | 300 |
| `wpn_lautsprecher` | Lautsprecher-Turm (Dach) | B | IMG | 250 |
| `wpn_frontschild` | Frontschild/Rammbügel | A | IMG | 200 |
| `wpn_flammenwaffel` | Evolution Flammenwaffel | A | IMG | 250 |
| `wpn_hirnfrost` | Evolution Hirnfrost-Kanone | A | IMG | 350 |
| `wpn_greifhaken` | Magnet-Greifhaken mit Seilrolle | A | IMG | 200 |
| `wpn_maehwerk` | Mähwerk (Rasenmäher-Fähigkeit) | A | TXT | 150 |
| `wpn_dosenkette` | Dosenkette (Limousine) | B | TXT | 150 |
| `wpn_wasserkanone` | Wasserkanone (Feuerwehr) | C | TXT | 200 |
| `wpn_beiwagen_mg` | Schützenplatz im Beiwagen | C | TXT | 200 |

### 4.4 Figuren

| ID | Figur | Prio | Route | Dreiecke | Extras |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `chr_aushilfe_a` | Aushilfe 1 in Speedy-Späti-Uniform | A | IMG+H, A-Pose | 700 | Rig + Clips Sprung, Sitzen, Winken, Stolpern **(Vorschlag)** |
| `chr_aushilfe_b` | Aushilfe 2, klar andere Silhouette | A | IMG+H, A-Pose | 700 | wie oben |
| `chr_chefin` | Chefin mit Funkgerät | A | IMG+H | 900 | 3 Porträt-Bilder für die Funk-Einblendung (neutral, wütend, zufrieden) |
| `chr_kunde_npc` | Kunde am Lieferstopp (Normalform) | B | IMG | 600 | – |

### 4.5 Gegner (ohne Rig, Vertex-Shader-Animation, MultiMesh)

| ID | Gegner | Prio | Route | Dreiecke |
| :--- | :--- | :--- | :--- | :--- |
| `enm_moewe` | Mutanten-Möwe | A | IMG | 150 |
| `enm_strandkrabbe` | Strandkrabbe (Panzer separat für „Entpanzern“) | A | IMG | 200 |
| `enm_gartenzwerg` | Gartenzwerg-Mob | A | IMG | 120 |
| `enm_qualle` | Quallen-Pfütze | A | TXT | 100 |
| `enm_spucker` | Sonnencreme-Spucker | A | IMG | 200 |
| `enm_kraken` | Klammer-Kraken | A | IMG | 200 |
| `enm_inspektor` | Ordnungsamt-Inspektor (Elite) mit Klemmbrett und Roller | A | IMG+H | 800 |

**Zielkonflikt Dreiecke:** 400 Gegner × 120 Dreiecke sind schon 48.000 Dreiecke, das GDD-Limit liegt bei 25.000 pro Frame. Meshy erzeugt mindestens 100 Dreiecke. Vorschlag: Gegner auf ca. 100–150 erzeugen und beim Feinschliff auf 40–60 reduzieren, oder das Frame-Budget im Prototyp neu messen (Steam Deck verkraftet deutlich mehr). Entscheidung in Phase 1, Generierung ist davon unabhängig.

**Varianten ohne Credits:** Elite- und Farbvarianten (z. B. goldene Möwe, Riesen-Zwerg) entstehen über Farbe und Skalierung (Umsetzungsplan, Risiko „Handarbeit“).

### 4.6 Bosse

| ID | Boss | Prio | Route | Dreiecke |
| :--- | :--- | :--- | :--- | :--- |
| `boss_strandkorbkrabbe` | Riesen-Strandkorb-Krabbe (1. Boss) | A | IMG+H | 2.500 |
| `boss_moewenkoenig` | König der Möwen | B | IMG+H | 2.000 |
| `boss_wohnwagen` | **(Vorschlag)** Campingplatz-Abschlussboss: Wohnwagen-Schnecke | B | IMG+H | 2.500 |
| `boss_zwergenkoenig` | **(Vorschlag)** Kleingarten-Abschlussboss: Gartenzwerg-König auf Rasenmäher-Thron | B | IMG+H | 2.500 |
| `boss_kunde` | Der Kunde (Finalboss, 1.0) | C | IMG+H | 3.000 |

Die zwei Vorschlags-Bosse decken den offenen Punkt GDD 17.2/7 ab. Sie kosten zusammen ca. 140 Credits und sind wertlos, falls Sebastian sich für „stärkere Variante“ entscheidet; bei Zeitdruck streichen.

### 4.7 Props

Alle **TXT**, ohne Textur, 100–400 Dreiecke, außer wo vermerkt.

| Bereich | Prio | Props |
| :--- | :--- | :--- |
| Hof Speedy Späti und Allgemein | A | `prop_hof_gebaeude` (Laden mit Schild, 1.200), `prop_hof_tor`, `prop_hof_schalter`, `prop_lieferstopp_haus` (800), `prop_upgrade_kiste`, `prop_evolutions_kiste`, `prop_kasse`, `prop_kanister`, `prop_explosivfass`, `prop_katapult_rampe`, `prop_funkgeraet` |
| Biom 1 Strandpromenade | A | `prop_b1_sonnenschirm`, `prop_b1_sonnencreme_fass`, `prop_b1_sandburg` (Riesen, 600), `prop_b1_strandkorb`, `prop_b1_liegestuhl`, `prop_b1_eisbude`, `prop_b1_rettungsturm`, `prop_b1_laterne`, `prop_b1_muelleimer`, `prop_b1_strandbar` |
| Biom 2 Campingplatz | B | `prop_b2_propangas`, `prop_b2_dixi`, `prop_b2_wohnwagen_wrack` (600), `prop_b2_zelt`, `prop_b2_grill`, `prop_b2_campingtisch`, `prop_b2_waschhaus` (800) |
| Biom 3 Kleingartenkolonie | B | `prop_b3_zwerg_statue`, `prop_b3_duenger_sack`, `prop_b3_rasensprenger`, `prop_b3_hydrant`, `prop_b3_hecke` (Modul), `prop_b3_laube` (800), `prop_b3_gewaechshaus`, `prop_b3_komposter` |
| Biom 4 Seebrücke und Hafen | C | `prop_b4_poller`, `prop_b4_fischfass`, `prop_b4_ladekran` (1.000), `prop_b4_container`, `prop_b4_rettungsring`, `prop_b4_steg` (Modul), `prop_b4_fischkutter` (1.000) |
| Biom 5 Vulkan-Freizeitpark | C | `prop_b5_magmafass`, `prop_b5_booster_pad`, `prop_b5_pinata`, `prop_b5_achterbahnwagen`, `prop_b5_karussell` (1.200), `prop_b5_lavafels`, `prop_b5_vulkan_kulisse` (1.500) |
| Sonderkarten-Objekte | B | `fx_handgranate`, `fx_kassenbon_stempel`, `fx_eis_am_stiel`, `fx_abschleppwagen_geist`, `fx_donut` |

### 4.9 Motion-Clips (Text-to-Motion „prime“, vor der Abschaltung)

**Entschieden am 3.12.2026: großer Vorrat (ca. 30 Clips).**

Prime liefert einen Skelett-Clip als FBX, 2–10 s in 0,5-s-Schritten, 10 Credits je Clip. In Godot werden die Clips über eine `BoneMap` mit `SkeletonProfileHumanoid` auf die später geriggten Figuren übertragen (Retargeting). Fahrzeuge, Gegner und Bosse ohne menschliche Gestalt bleiben prozedural animiert (GDD 9).

**Teil 1 (15 Clips):**

| ID | Figur | Clip | Dauer | Prio |
| :--- | :--- | :--- | :--- | :--- |
| `mot_aushilfe_dachsprung` | Aushilfen | aus dem Fenster hechten, Fassrolle über ein Autodach, Landung im Sitzen | 3 s | A |
| `mot_aushilfe_fahren_idle` | Aushilfen | sitzend lenken, leicht wippen (Loop) | 4 s | A |
| `mot_aushilfe_schuetze_idle` | Aushilfen | sitzend mit einem Gerät auf dem Dach zielen, umsehen (Loop) | 4 s | A |
| `mot_aushilfe_hupen` | Aushilfen | beide Hände auf die Hupe schlagen, jubeln | 2 s | A |
| `mot_aushilfe_crash` | Aushilfen | aus dem Fahrzeug geschleudert, rollt, bleibt benommen liegen | 4 s | A |
| `mot_aushilfe_jubel` | Aushilfen | Lieferung geschafft, Arme hoch, kleiner Siegestanz | 3 s | A |
| `mot_aushilfe_paket` | Aushilfen | Paket überreichen, kurze Verbeugung | 3 s | A |
| `mot_aushilfe_greifhaken` | Aushilfen | etwas Schweres an einem Seil zu sich reißen | 2,5 s | A |
| `mot_aushilfe_streit` | Aushilfen | wild gestikulierend diskutieren | 4 s | A |
| `mot_aushilfe_niederlage` | Aushilfen | in sich zusammensacken, Kopf in die Hände | 3 s | B |
| `mot_chefin_funk` | Chefin | in ein Funkgerät sprechen, mit der freien Hand gestikulieren (Loop) | 4 s | A |
| `mot_chefin_wuetend` | Chefin | wütend mit dem Finger drohen, Fuß aufstampfen | 3 s | B |
| `mot_chefin_zufrieden` | Chefin | zufrieden nicken, Daumen hoch | 2 s | B |
| `mot_inspektor_notiz` | Inspektor | streng etwas auf ein Klemmbrett schreiben, Strafzettel zeigen | 3 s | A |
| `mot_kunde_warten` | Kunde (NPC) | ungeduldig warten, auf die Uhr schauen, mit dem Fuß tippen (Loop) | 4 s | B |

**Teil 2 (15 Clips):**

| ID | Figur | Clip | Dauer | Prio |
| :--- | :--- | :--- | :--- | :--- |
| `mot_aushilfe_einsteigen` | Aushilfen | über die Tür in einen Sitz springen | 2,5 s | B |
| `mot_aushilfe_rennen_hof` | Aushilfen | eilig zum Fahrzeug rennen, Mütze festhalten | 3 s | B |
| `mot_aushilfe_fresskoma` | Aushilfen | satt zurückgelehnt, Bauch halten | 3 s | B |
| `mot_aushilfe_siegerpose` | Aushilfen | Siegerpose für die Duo-Karte | 3 s | B |
| `mot_aushilfe_highfive_l` | Aushilfen | High-Five nach rechts (linke Hälfte) | 2 s | B |
| `mot_aushilfe_highfive_r` | Aushilfen | High-Five nach links (rechte Hälfte) | 2 s | B |
| `mot_inspektor_schimpfen` | Inspektor | empört schimpfen, mit dem Klemmbrett wedeln | 3 s | B |
| `mot_inspektor_roller` | Inspektor | auf einem Roller sitzen und lenken (Loop) | 4 s | B |
| `mot_kunde_annehmen` | Kunde (NPC) | Paket annehmen und prüfen | 2 s | B |
| `mot_kunde_freuen` | Kunde (NPC) | sich übertrieben freuen | 2 s | B |
| `mot_boss_kunde_stampfen` | Finalboss | schwerfällig stampfen, Boden bebt | 3 s | C |
| `mot_boss_kunde_greifen` | Finalboss | nach etwas Großem am Boden greifen | 3 s | C |
| `mot_boss_kunde_bruellen` | Finalboss | vorgebeugt brüllen, Arme ausgebreitet | 3 s | C |
| `mot_boss_kunde_bodenschlag` | Finalboss | mit beiden Fäusten auf den Boden schlagen | 3 s | C |
| `mot_boss_kunde_rennen` | Finalboss | schwerfällig rennen (Loop) | 3 s | C |

Optional aus der Reserve: `mot_zwergenkoenig_zepter` (Zepter schwingen), falls der Vorschlags-Boss kommt.

Pro A-Clip zwei Durchläufe (Auswahl des besseren), sonst einer. Prompts auf Englisch, z. B. `a person dives sideways out of a car window, does a barrel roll over the car roof and lands sitting in the passenger seat, cartoonish, energetic`.

### 4.8 Boden- und Materialvorlagen (Text-zu-Bild)

Zwölf kachelbare Vorlagen als Ausgangspunkt für die Pixel-Texturen (werden auf 64/128 px reduziert und auf die Palette gemappt, dann von Hand überarbeitet): Sand, nasser Sand, Promenadenpflaster, Asphalt, Rasen, Kies, Holzsteg, Hecke, Wasser, Lava, Wohnwagen-Blech, Eiswagen-Lack mit Streifen. Priorität A für die ersten vier, sonst B/C.

---

## 5. Credits

Preise laut [API-Preisliste](https://docs.meshy.ai/en/api/pricing), gelesen am 3.12.2026. Die CLI nutzt die API-Preise. Fehlgeschlagene Aufträge kosten nichts.

| Schritt | Credits |
| :--- | :--- |
| Konzeptbild `nano-banana-2` / `nano-banana-pro` | 6 / 9 |
| Bild- oder Text-zu-3D Smart Topology T2.5, nur Mesh | 5 |
| … mit 2K-Textur | 15 |
| Bild-zu-3D Meshy 6 oder 7.1 mit Textur (Hero) | 30 (+5 bei Ultra-Geometrie, nur 7.1) |
| Auto Split | 10 |
| Rigging / Animation pro Clip | 5 / 3 |
| Text-zu-Bild klein (`nano-banana-2-1`) | 4 |
| Text-to-Motion prime / swift | 10 / 3 |

| Block | Menge | Rechnung | Credits |
| :--- | :--- | :--- | :--- |
| Stiltest (Abschnitt 6, Schritt 1) | 3 Assets × 3 Routen | Bilder + 3D | 150 |
| Stil-Referenzen | 6 | 6 × 9 + 1 Wiederholung je | 110 |
| Fahrzeuge | 8 | Konzept 2 × 6, T2.5 texturiert 15, Hero 30, Split 10, Puffer 15 (Wrack nur 10) | 570 |
| Waffen-Aufbauten | 13 | 9 × (6 + 15) + 4 × 10 | 230 |
| Figuren | 4 | Konzept 12, T2.5 15, Hero 30, Puffer 15; Aushilfen + Rig 5 + 4 Clips 12; Porträts 3 × 6 | 360 |
| Gegner | 7 | 6 × (6 + 15 + 10 Puffer) + Inspektor 70 | 260 |
| Bosse | 5 | je Konzept 12, T2.5 15, Hero 30, Puffer 15 | 360 |
| Props A/B | 41 | je 5 + 5 Puffer | 410 |
| Props C | 14 | je 5 + 5 Puffer | 140 |
| Material-Vorlagen | 12 | je 4 | 50 |
| Motion-Clips prime (großer Vorrat) | 30 | 10 A-Clips × 2 + 20 × 1, je 10 | 400 |
| **Summe** | | | **ca. 3.040** |
| Reserve 15 % für Nachbesserungen | | | ca. 460 |
| **Gesamt** | | | **ca. 3.500** |

Nur Priorität A: ca. 1.500 Credits (inkl. Motion). Wenn das Konto weniger hergibt, wird in der Reihenfolge A → B → C gekürzt; Hero-Durchläufe der C-Fahrzeuge fallen zuerst weg (spart ca. 150). In der Web-App kosten Remesh, Rigging und Animation 0 Credits; wer dort nachbessert, spart gegenüber der CLI.

Vor dem Start: Kontostand mit `meshy` prüfen und den Plan (Pro/Premium/Ultra) so wählen bzw. Credits nachkaufen, dass mindestens Block A plus Reserve sicher ist.

---

## 6. Ablauf über zwei Tage

**Geändert am 3.12.2026 (Entscheidung Sebastian):** Nur die Motion-Clips (4.9) laufen sofort, am Abend des 3.12., weil „prime“ abgeschaltet wird. Prompts: `art/meshy/prompts/motion_prime.csv` (30 Clips, 41 Durchläufe, ca. 410 Credits). Alle anderen Meshy-Assets entstehen später im normalen Ablauf der Phasen (3.3–3.5, 5.2, 5.4, 7.2); die Tagesplanung unten bleibt als Vorlage dafür.

**Abend 3.12.: Motion-Lauf**

1. Remote-Control-Sitzung auf Sebastians Rechner (`E:\Claude\Two-behind-the-wheel`), Meshy-CLI 0.4.0 über `npm exec`, Anmeldung per Gerätecode (Sebastian bestätigt im Browser), Kontostand prüfen.
2. Testclip `mot_aushilfe_dachsprung`: erzeugen, FBX herunterladen, in Godot importieren (Skelett erkannt, Bewegung plausibel).
3. Restliche Durchläufe laut CSV, je Clip `text-to-motion create --mode prime --duration N`, warten, FBX nach `art/meshy/motion/<id>/` herunterladen, Task-JSON sichern.
4. Manifest füllen, Kontaktbogen (Liste mit Clip, Dauer, Credits), PR mit Manifest-Änderungen.

**Vorbereitung (Cloud, vor Tag 1):** dieser Plan, Prompts, Ordner, `MANIFEST.csv`-Vorlage, Import-Einstellungen in Godot.

### Tag 1

| Zeit | Schritt | Credits |
| :--- | :--- | :--- |
| 1 | Einrichtung auf Sebastians Rechner: Meshy-CLI anmelden, Kontostand, Lizenz/Plan prüfen, Ausgabeordner anlegen | 0 |
| 1b | **Motion-Clips prime (4.9) zuerst**, weil prime abgeschaltet wird. Ein Testclip vorab, Import als FBX in Godot prüfen, dann alle 30 | 400 |
| 2 | **Stiltest:** Eiswagen, Möwe, Sonnenschirm je über drei Routen (T2.5 Low-Poly, Meshy 6, Meshy 7.1 bzw. das abzuschaltende Modell). Import nach Godot, Blick durch die Spielkamera bei 960 × 540. **Sebastian entscheidet die Route.** | 150 |
| 3 | Stil-Referenzbilder (4.1), Abnahme durch Sebastian | 110 |
| 4 | Alles, was nur mit dem abzuschaltenden Modell geht (Abschnitt 2), sofort durchziehen | aus den Blöcken unten |
| 5 | Fahrzeuge A und B, dann C (4.2), inkl. Auto Split | 570 |
| 6 | Figuren mit Rigging (4.4); Retargeting-Test eines prime-Clips auf eine geriggte Aushilfe | 360 |
| 7 | Abendkontrolle: alle Downloads vollständig, Manifest gepflegt, Sicherung | 0 |

### Tag 2

| Zeit | Schritt | Credits |
| :--- | :--- | :--- |
| 1 | Gegner (4.5) | 260 |
| 2 | Bosse (4.6) | 360 |
| 3 | Waffen-Aufbauten (4.3) | 230 |
| 4 | Props Hof, Biom 1, 2, 3 (4.7) | 410 |
| 5 | Reserve: Props Biom 4–5, Sonderkarten-Objekte | 140 |
| 6 | Material-Vorlagen (4.8) | 50 |
| 7 | Nachbesserungen aus der Reserve, Godot-Import aller A-Assets, Sichtprüfung, Manifest abschließen, PR mit Metadaten | bis 400 |

Claude führt die Läufe über die Remote-Control-Sitzung auf Sebastians Rechner aus. Sebastian wird nur an drei Stellen gebraucht: Anmeldung/Plan, Stilentscheidung nach dem Stiltest, Abnahme der Stil-Referenzen. Den Rest bündelt Claude in Sammelvorschauen (Kontaktbogen je Block).

---

## 7. Prompts

Prompts auf Englisch (bessere Ergebnisse, max. 800 Zeichen). Jeder Prompt = Asset-Beschreibung + Stil-Block.

### 7.1 Stil-Block (an jeden Prompt anhängen)

```
stylized low-poly game asset, PS1-era retro 3D style, chunky simple shapes, bold readable silhouette, flat faces with hard edges, bright saturated summer colors, slightly toy-like and humorous proportions, clean geometry, no tiny details, no text, no logos, single object, centered, neutral grey background
```

Für Figuren zusätzlich: `full body, A-pose, arms slightly away from body, feet visible`.
Für Fahrzeuge zusätzlich: `three-quarter front view, wheels clearly separated from body, flat roof area for mounted equipment`.

### 7.2 Asset-Prompts (Auswahl Priorität A und B; C-Assets nach demselben Muster)

| ID | Prompt (vor dem Stil-Block) |
| :--- | :--- |
| `veh_eiswagen` | `old rundown ice cream van, boxy 1970s delivery van, pastel mint and pink paint with a stripe, big plastic ice cream cone on the roof, serving hatch on the side, small bell above the windshield, dented bumper` |
| `veh_rasenmaeher` | `ride-on lawn mower tractor, small and chunky, one seat plus a makeshift second seat on the back, big rear wheels, small front wheels, mower deck underneath, red and yellow` |
| `veh_muellwagen` | `heavy garbage truck, armored-looking, huge front bumper, rear compactor, orange municipal paint, very bulky` |
| `veh_limousine` | `long white wedding limousine, slightly old-fashioned, ribbons on the hood, tin cans on strings hanging from the rear bumper` |
| `veh_fahrschule` | `small compact driving school car, roof sign on top, white with red stripes, friendly rounded shape` |
| `wpn_softeis_werfer` | `roof-mounted turret that shoots soft-serve ice cream, swirled cone-shaped barrel, rotating base, pastel colors` |
| `wpn_waffelrad` | `circular saw blade made of a waffle, mounted on a side arm, golden brown` |
| `wpn_streuselkanone` | `rear-mounted mortar-like cannon that sprays colorful sprinkles, wide funnel barrel` |
| `wpn_sahne_moerser` | `short fat mortar shaped like a whipped cream canister, roof mounted` |
| `wpn_greifhaken` | `magnetic grappling hook launcher, horseshoe magnet head, cable reel, roof mounted` |
| `chr_aushilfe_a` | `young delivery worker, cap, red and white shop uniform with apron, sneakers, cheerful, slightly lanky` |
| `chr_aushilfe_b` | `young delivery worker, short and stocky, beanie, same red and white shop uniform, cargo shorts, headset` |
| `chr_chefin` | `middle-aged shop owner woman, stern but funny, reading glasses on a chain, cardigan, holding a big walkie-talkie` |
| `enm_inspektor` | `city regulation inspector, grey suit, clipboard, peaked cap, riding a small grey scooter, angry` |
| `enm_moewe` | `mutant seagull, oversized beak, three eyes, wings spread, menacing but silly` |
| `enm_strandkrabbe` | `beach crab with a thick armored front shell, big claws, small legs` |
| `enm_gartenzwerg` | `evil garden gnome, red pointy hat, white beard, angry grin, holding a tiny shovel` |
| `enm_spucker` | `blob creature made of sunscreen lotion with a nozzle-shaped mouth, bottle-like body` |
| `enm_kraken` | `small octopus with suction cups, tentacles reaching forward, goofy eyes` |
| `boss_strandkorbkrabbe` | `giant crab carrying a German wicker beach chair as its shell, huge claws, exposed soft back` |
| `boss_moewenkoenig` | `huge king seagull wearing a crown, holding an ice cream cone, fat and greedy` |
| `boss_wohnwagen` | `giant snail with an old camper caravan as its shell, slimy, awning flapping` |
| `boss_zwergenkoenig` | `garden gnome king sitting on a throne made from a lawn mower, crown, scepter made of a rake` |
| `prop_b1_sonnenschirm` | `beach umbrella, striped, folded slightly, wooden pole` |
| `prop_b1_sandburg` | `giant sandcastle with towers and a treasure chest visible in the gate` |
| `prop_b1_strandkorb` | `German roofed wicker beach chair, striped cushions` |
| `prop_b2_dixi` | `blue portable toilet cabin` |
| `prop_b2_wohnwagen_wrack` | `burnt-out old camper caravan, blackened, broken windows` |
| `prop_b3_zwerg_statue` | `garden gnome statue on a small base, cracked paint` |
| `prop_hof_gebaeude` | `small corner shop building with awning and delivery garage, flat roof` |

---

## 8. Pipeline nach Godot

### 8.1 Formate und Einstellungen

- **Format:** `.glb` (GLB 2.0) für alles. Für den Feinschliff in Blockbench zusätzlich `.obj`, falls der glTF-Import dort hakt.
- **Smart Topology:** Dreiecke (`topology: triangle`), `target_polycount` laut Inventar, `origin_at: bottom`.
- **Hero:** `ai_model: meshy-6` (oder 7.1), Textur 2K, `enable_pbr: false` (PBR passt nicht zum PS1-Look).
- **Figuren:** `pose_mode: a-pose`, Rigging mit `height_meters` 1,75 (Aushilfen) bzw. 1,65 (Chefin).

### 8.2 Maßstab und Ausrichtung

- 1 Godot-Einheit = 1 Meter, Y oben, Fahrzeugfront zeigt nach −Z (Godot-Standard „vorne“).
- Ursprung unten mittig; bei Fahrzeugen auf Achsmitte am Boden.
- Zielmaße laut Tabelle 4.2. Skalierung in Blender/Blockbench beim Feinschliff, nicht über Meshy-Resize (spart Credits). Figuren ca. 1,75 m, Gartenzwerg 0,6 m, Möwe 1,0 m Spannweite, Strandkrabbe 1,2 m breit, 1. Boss ca. 8 m breit.

### 8.3 Ordnerstruktur

```
art/                          # außerhalb von game/, wird von Godot nicht importiert
  meshy/
    MANIFEST.csv              # id, kategorie, prio, route, modell, task_ids, prompt, credits, datum, status
    prompts/                  # ein .txt je Asset, versioniert
    <kategorie>/<asset_id>/   # Rohdaten, NICHT im Git (siehe .gitignore)
      concept_*.png
      raw_lowpoly.glb
      raw_hero.glb
      task_*.json
game/
  assets/
    models/
      vehicles/<asset_id>.glb   # nur fertig überarbeitete Modelle
      weapons/
      characters/
      enemies/
      bosses/
      props/b1 … b5, hof, fx/
    textures/                    # Pixel-Texturen aus Aseprite
```

- Meshy-Rohdaten bleiben lokal unter `E:\Claude\Two-behind-the-wheel\art\meshy\` und werden zusätzlich gesichert (z. B. externe Platte oder Cloud-Laufwerk). Ins Repo kommen nur `MANIFEST.csv`, Prompts und die überarbeiteten Modelle. So bleibt das Repo klein; Git LFS ist erst nötig, wenn die fertigen Modelle wachsen.
- Status-Werte im Manifest: `roh`, `ausgewählt`, `feinschliff`, `fertig`, `verworfen`.

### 8.4 Import-Einstellungen in Godot

- Mesh: LOD-Generierung an (kostenlos), Lightmap-UV aus, Kollision per eigener vereinfachter `CollisionShape3D`.
- Materialien: beim Import durch das PS1-Shader-Material ersetzen (Aufgabe 3.1).
- Texturen: Filter `Nearest`, Mipmaps aus, Kompression verlustfrei.
- Teilnamen (`wheel_fl`, `mount_roof` …) bleiben als Nodes erhalten und werden vom Fahrzeug-Controller und der prozeduralen Animation gefunden.
- Gegner: Mesh als Ressource extrahieren (`.res`) für `MultiMeshInstance3D`.

---

## 9. Risiken

| Risiko | Gegenmaßnahme |
| :--- | :--- |
| Meshy-Ausgabe ist zu detailliert oder zu „realistisch“ für den PS1-Look | Stiltest zuerst; Smart Topology mit niedriger Dreieckszahl; Stil-Block in jedem Prompt |
| Uneinheitlicher Look über 100+ Assets | Bild-zu-3D mit den Stil-Referenzen für alle Hero-Assets; Sammelvorschau je Block |
| Steam verlangt trotz Feinschliff einen KI-Hinweis | Herkunft im Manifest; jedes Modell wird von Hand überarbeitet; Regeln in Aufgabe 3.20 prüfen. Generieren jetzt verbaut nichts, die Entscheidung bleibt offen. |
| Lizenz falsch (Free-Plan = CC BY) | vor dem ersten Lauf bezahlten Plan prüfen |
| Credits reichen nicht | strikt A → B → C; C-Hero-Durchläufe zuerst streichen |
| prime-Clips passen nicht auf das Meshy-Rig | Testclip vorab; Retargeting über `SkeletonProfileHumanoid`; notfalls Feinschliff in Blender |
| Abschaltung früher als gedacht | Assets des betroffenen Modells in Tag 1, Schritt 4 |
| Rohdaten gehen verloren (Download-Links laufen ab) | sofort herunterladen, Task-JSON speichern, abends sichern; abgelaufene Links per Task-ID neu holen statt neu zu erzeugen |

---

## 10. Offen bei Sebastian

1. Abschaltdatum von Text-to-Motion „prime“?
2. Welcher Meshy-Plan ist aktiv, wie viele Credits sind verfügbar?
3. Freigabe der Prioritäten und des Budgets (ca. 3.000 Credits gesamt, ca. 1.300 nur Priorität A).
4. Rig und Clips für die Aushilfen (Abweichung von „keine Keyframes“) (Motion-Vorrat: entschieden, groß)
5. Zwei Vorschlags-Bosse für Biom 2 und 3 mitgenerieren: ja oder nein?
