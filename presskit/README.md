# Presskit (Plan 3.28)

Statische Seite ohne Skripte: `index.html` (Deutsch) und `en.html` (Englisch), Bilder in `bilder/`. Lokal einfach im Browser öffnen.

- **Platzhalter** sind im Quelltext als `<span class="offen">…</span>` markiert (Entwickler, Datum, Preis, Steam-Link, Kontakt, Impressum). Vor dem Veröffentlichen alle ersetzen: `grep -n 'class="offen"' presskit/*.html` muss leer sein.
- **Bilder** stammen aus dem Fotomodus (`--foto-bilder=ordner`, siehe `docs/steam/CAPSULES.md`), 1920 × 1080. Vor dem Store-Start durch die finalen Screenshots ersetzen; Dateinamen beibehalten oder die `<img>`-Zeilen anpassen. Logo und Key-Art kommen dazu, sobald es sie gibt (Plan 3.22).
- **Hosting (S):** Das Repo ist privat. GitHub Pages aus einem privaten Repo braucht ein bezahltes Konto; einfacher ist ein eigenes öffentliches Repo nur mit diesem Ordner oder ein Ordner auf der eigenen Domain. Impressum und Datenschutzerklärung verlinken (Pflicht in Deutschland, Plan 4.9).
- **Texte** folgen den Store-Texten (`docs/steam/STORE-TEXTE.md`) und der KI-Linie (`docs/KI-OFFENLEGUNG.md`). Dort ändern, hier nachziehen.
