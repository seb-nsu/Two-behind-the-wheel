# Werkzeuge der Spiele-Basis: Was dieses Spiel braucht

**Stand:** 29. Dezember 2026. Geprüft am Code dieses Repos. „Versucht“ heißt: im laufenden Spiel ausprobiert.
Aufwand ist grob geschätzt.

## Messen und Prüfen

| Werkzeug | Urteil | Grund | Aufwand |
| --- | --- | --- | --- |
| Leistungsmessung (`Leistungsmessung.cs`, `leistung.py`): GPU-Zeit, `--effekte` | **übernommen** | Teil der vorhandenen Messung: `game/src/Testing/GraphicsCost.cs`, `tools/leistung.*`. Das Python-Skript braucht es nicht, `leistung.*` macht dasselbe | erledigt |
| Bildbewertung (Art-Bible-Vorlage, Abschnitt 10) | **übernommen** | drei Szenen bewertet, siehe [BILDVERSUCHE.md](BILDVERSUCHE.md) | erledigt |
| Startwerte für Leistung (Zeichenaufrufe, Dreiecke, 12 ms) | **übernommen** | als Maßstab, keine Sperre. Alle Biome liegen darunter | erledigt |
| Effekte in drei Schritten | **übernommen** | als Prüfliste, Ergebnis in [BILDVERSUCHE.md](BILDVERSUCHE.md) | erledigt |
| `spieltests.py`, `Spieltest.cs` | passt nicht | `tools/spieltests.*` kann mehr: Netztests mit zwei Prozessen, Export, zweiter Versuch nach Absturz | – |
| `TextFit.cs` | schon da | der Texte-Test nutzt es in allen Sprachen | – |
| `bildschirm_vergleich.gd`, `referenzen.yml` | später | lohnt erst, wenn das Aussehen feststeht. Die Arenen entstehen aus Code und brauchen erst feste Kamerapunkte | 1 Tag |
| `telemetrie_auswertung.py` | später | ausgelegt auf Aufgaben und Hinweise, hier wären Tod, Kartenwahl und Rolle wichtig. Erst zum Playtest, nur mit Zustimmung | 1 Tag |
| `pruefpaket.py` | passt nicht | `tools/pruefpaket.sh` gibt es schon | – |

## Bild

| Werkzeug | Urteil | Grund | Aufwand |
| --- | --- | --- | --- |
| Glow (Notiz 3D-Licht) | **Versuch**, Empfehlung ja | nur Turbo, Scheinwerfer und Explosionskern leuchten | eingebaut, aus |
| Tonwertkurve | **Versuch**, Empfehlung eher nein | Filmic macht matter, AgX graut aus | Filmic eingebaut, aus |
| `spatial_kaustik` | **Versuch**, Geschmackssache | nur mit Pixelraster passend | eingebaut, aus |
| `spatial_regenringe` | passt nicht, versucht | lebt von Spiegelungen, die es im PS1-Look nicht gibt | – |
| `spatial_beschlagene_scheibe` | passt nicht | Kamera von oben, keine Innenansicht | – |
| Einfacher Nebel | schon da | je Biom in `BiomeLook.cs` | – |
| Volumetrischer Nebel | passt nicht | weicher Verlauf gegen Farbraster, dazu teuer | – |
| Normal Maps, SSAO, weiche Schatten | passt nicht | beißen sich mit dem PS1-Look, Art-Bible Kapitel 4 und 5 | – |
| PS1-Look (`Ps1Look`, `Greybox`, `Ps1Model`, Shader) | schon da | stammt aus diesem Spiel | – |

## Netz, Clips, Steam

| Werkzeug | Urteil | Grund | Aufwand |
| --- | --- | --- | --- |
| `core/Net`, ENet, Steam-Transport | schon da | stammt aus diesem Spiel | – |
| `ConnectionLog`, `NetLog` (Verbindungslog) | später, vor dem ersten öffentlichen Test | Tester könnten es einem Fehlerbericht beilegen. Fehlt heute | halber Tag |
| `MuxTransport`, `PublicLobby` | passt nicht | genau zwei Spieler, Einladung über Steam reicht | – |
| `SteamWorkshop` | passt nicht | keine Inhalte von Spielern geplant (Annahme) | – |
| Sprachchat (`VoiceGate`, `VoiceChat`, `ScreamGuard`) | später | das GDD setzt auf Sprachchat, heute über Steam oder Discord. Braucht zwei Konten und Mikrofone zum Testen | 2 bis 3 Tage |
| `PlayerSafety` (stummschalten, melden) | später | nur zusammen mit eigenem Sprachchat | halber Tag |
| `TwitchChat` | passt nicht | keine Zuschauerfunktion geplant (Annahme) | – |
| Clips, Fotomodus, Stream-Overlay, Streamer-Modus | schon da | stammt aus diesem Spiel | – |
| `SteamMarkers` (Marken in der Steam-Timeline) | später | nützlich, aber nur mit laufendem Steam prüfbar | halber Tag |

## Übriges

| Werkzeug | Urteil | Grund |
| --- | --- | --- |
| GDScript-Bausteine | passt nicht | das Spiel ist in C#, Speichern, Einstellungen und Gamepad gibt es schon |
| Muster „Chaos-Test für Mehrspieler“ | später | gute Ergänzung zum Vergleich aus [KOOP-TESTS.md](KOOP-TESTS.md): Der Gast schickt absichtlich ungültige Eingaben |
| godot-ai 4.6.8 | nicht hier | aktualisiert Sebastian für alle Spiele zusammen |

## Rückmeldung an die Basis

An der Basis wurde nichts geändert. Vorschläge:

1. **`Leistungsmessung.cs`:** Fallen Ereignisse des Spiels in nur einen Durchgang (hier eine Kartenwahl: 549 statt 446
   Zeichenaufrufe), stimmt der Vergleich nicht. Ein Hinweis bei `Prepare` und eine Warnung bei stark abweichenden
   Zeichenaufrufen würden helfen.
2. **`leistung.py --effekte`:** Auf der Prozessor-Grafik driftet der Takt, einzelne Effekte kamen mit negativen Kosten
   heraus (bis -1,0 ms bei 0,4 ms gemeldeter Schwankung). Genauer war: Lauf mit und ohne abwechselnd wiederholen. Besser
   nach jedem Effekt einen Durchgang mit allem einschieben.
3. **`leistung.py`:** Ein Schalter für die Grafikkarte (`--gpu-index` von Godot) macht den Test auf der Prozessor-Grafik einfach.
4. **`spatial_kaustik`:** `pixel_je_meter` steht auf 0 (glatt). Für PS1-Spiele 8 als Startwert nennen. Ein Schalter
   `unshaded` fehlt: Unbeleuchtetes Wasser ändert beim Tausch seine Farbe.
5. **`spatial_regenringe`:** braucht Spiegelungen. Für den PS1-Look fehlt ein Modus, der die Ringe als helle Pixel zeichnet.
6. **Für alle Koop-Spiele brauchbar:** Zustandsvergleich, Bewegungsprüfer und Gegenprobe aus [KOOP-TESTS.md](KOOP-TESTS.md).
