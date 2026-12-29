# Lizenz: Vorschlag

**Stand:** 29. Dezember 2026. Die Lizenz wählt Sebastian. Das ist keine Rechtsberatung.

Das Repo ist öffentlich und hat keine Lizenzdatei. Ohne Lizenz bleiben alle Rechte bei Sebastian: Andere dürfen den Code
auf GitHub ansehen und dort forken, ihn aber sonst nicht nutzen. Eine Datei macht das für Besucher eindeutig.

| Möglichkeit | Bedeutet | Passt, wenn |
| --- | --- | --- |
| **A: Alle Rechte vorbehalten** (Empfehlung) | ansehen ja, verwenden nein | das Spiel auf Steam verkauft werden soll |
| B: Code unter MIT, Inhalte geschützt | Code darf jeder nutzen, auch in Verkaufsspielen. Grafik, Ton, Texte und Name nicht | der Code anderen helfen soll |
| C: Code unter GPL 3, Inhalte geschützt | wer den Code weitergibt, muss seinen auch offenlegen | Nachbauten offen bleiben sollen. Für Steam vorher prüfen, die Steam-Bibliothek ist nicht frei |

**Warum A:** Das lässt sich später jederzeit öffnen. Eine einmal gegebene freie Lizenz kann man für veröffentlichte
Stände nicht zurücknehmen.

## Text für `LICENSE` bei A

```text
Copyright (c) 2026 seb-nsu. Alle Rechte vorbehalten.

Der Quelltext und die Inhalte dieses Repositorys sind nur zur Ansicht veröffentlicht.
Nutzung, Vervielfältigung, Bearbeitung und Weitergabe brauchen eine schriftliche Erlaubnis.
Rechte, die sich aus dem Gesetz oder den Nutzungsbedingungen von GitHub ergeben, bleiben unberührt.

Bestandteile Dritter stehen unter ihren eigenen Lizenzen, siehe docs/ASSETS.md und die
Lizenzdateien in den jeweiligen Ordnern.

All rights reserved. Source and assets are published for viewing only.
```

Bei B kommt der MIT-Text in `LICENSE`, dazu ein Satz, dass `game/assets/`, `game/audio/`, `art/`, `presskit/` und der Name des
Spiels ausgenommen sind.

## Unabhängig von der Wahl

- Fremde Teile behalten ihre Lizenz: Schriften (SIL OFL, `game/assets/schriften/OFL.txt`), godot-ai (`game/addons/godot_ai/LICENSE`),
  Steamworks.NET (MIT) und die Steam-Bibliothek von Valve.
- Ein Teil von Ton und Sprache ist KI-erzeugt (`docs/ASSETS.md`). Ob daran überhaupt eigene Rechte bestehen, ist je nach Land offen.
- Statt `seb-nsu` kann der bürgerliche Name oder ein Firmenname im Vermerk stehen.
