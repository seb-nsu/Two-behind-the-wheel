# Steam: Fristen, Friend's-Pass-Anfrage, Konkurrenz (Recherche 04.12.2026)

Paket C-23 aus `docs/review/ARBEITSPAKETE-CLAUDE.md`. Quellen am Ende. Keine Rechtsberatung.

## 1. Fristen an der Primärquelle geprüft

| Regel | Wert | Quelle |
| :--- | :--- | :--- |
| Wartezeit zwischen App-Gebühr (100 $) und Veröffentlichung | **21 Tage** (nicht 30, wie im Review vermutet) | Steamworks „Onboarding“ |
| Prüfung der Steuerangaben | **bis zu 30 Tage**, solange keine Änderung möglich | Steamworks „Onboarding“ |
| Store-Seite zur Prüfung einreichen | mindestens **7 Werktage** vor Wunschtermin | Steamworks „Coming Soon“ |
| „Demnächst“-Seite vor Veröffentlichung | mindestens **2 Wochen** | Steamworks „Coming Soon“ |
| App-Gebühr | nicht erstattbar, wird ab 1.000 $ bereinigtem Umsatz verrechnet; nur wer zahlt, kann die Gutschrift einlösen | Steamworks „App Fee“ |

### Next Fest Juni 2027 (Archiv: nicht geplant)

**Entscheidung 05.12.2026:** Sebastian nimmt nicht am Next Fest teil, die Termine gelten für das Projekt nicht. Sie bleiben hier nur als Nachschlag stehen, falls sich das ändert.

| Datum | Was |
| :--- | :--- |
| März 2027 (Tag offen) | Live-Fragestunde von Valve |
| **25.04.2027, 23:59 PDT** | **Anmeldeschluss**; Marketing-Material aktuell für offizielle Werbung |
| 03.05.2027 | Steam holt Trailer für den Fest-Trailer |
| 10.05.2027 | Demo-Build und Store-Seite zur Prüfung, wenn die Demo zur Presse-Vorschau laufen soll |
| 24.05.2027 | letzte Frist für alle Prüfungen |
| 03.06.2027, 10:00 PDT | Presse-Vorschau |
| 14.06.2027, 10:00 PDT bis 21.06.2027 | Next Fest |

Bedingungen: Entwicklerkonto in gutem Stand, öffentliche Store-Seite, öffentlich spielbare Demo zum Fest-Start, Spiel erscheint nach dem 21.06.2027, **jedes Spiel nur einmal**. Nächstes Fest: Oktober 2027.

### Rückwärts gerechnet (ohne Fest, Stand 05.12.2026)

- Der Early Access hat kein festes Datum; er startet, wenn Sebastian das Spiel für fertig hält. Vom gewählten Tag rückwärts: Store-Seite mindestens **2 Wochen „Demnächst“**, eingereicht mindestens **7 Werktage** vorher, Release-Build rechtzeitig zur Prüfung.
- Die Store-Seite trotzdem **früh** öffentlich machen: Wunschlisten brauchen Zeit, und die Demo braucht die öffentliche Seite.
- Dafür muss das Partnerkonto samt Steuerprüfung stehen: bis zu 30 Tage. **Partnerkonto im Dezember 2026 beantragen**, dann ist Luft für Rückfragen.
- Die 21 Tage Wartezeit betreffen erst die Veröffentlichung (Early Access), nicht die Store-Seite oder die Demo.

## 2. Friend's Pass: Anfrage an Valve (Entwurf für Paket S-02)

Absenden über den Steamworks-Support, sobald das Partnerkonto und die App-ID stehen.

**Englisch (zum Absenden):**

> Subject: Friend's Pass for a strictly two-player co-op game – free companion app
>
> Hello Steamworks team,
>
> I'm a solo developer working on "Two Behind The Wheel" (App ID: …), a co-op bullet-heaven game built for exactly two players: one drives, the other shoots, with role swaps mid-run. Because the game only works with a partner, we'd like to offer a free "Friend's Pass", similar to It Takes Two and Split Fiction: a free app that can only join an online session hosted by an owner of the full game, with no solo play, no hosting and no progression of its own.
>
> Questions:
> 1. Is a free companion app of this kind allowed for a small developer, and which app type should it use (demo, free-to-play, or something else)?
> 2. May the free app be the same build as our demo, with the join-only restriction enforced at runtime via ownership checks?
> 3. Are there requirements for the store presentation (e.g. it must clearly say it requires a friend who owns the game)?
> 4. Can the Friend's Pass launch together with our public demo, or should it launch with Early Access?
>
> Fallback if this is not possible: Remote Play Together plus a two-pack gift option.
>
> Thank you!

**Deutsch (zum Mitlesen):** Wir fragen, ob ein kleiner Entwickler eine kostenlose Begleit-App anbieten darf, die nur einer Online-Sitzung eines Besitzers beitreten kann; welcher App-Typ dafür gilt; ob sie derselbe Build wie die Demo sein darf (Sperre zur Laufzeit per Besitzprüfung); welche Store-Angaben nötig sind; und ob sie schon zum Next Fest oder erst zum Early Access kommt. Rückfallplan: Remote Play Together plus Duo-Paket.

## 3. KI-Offenlegung

Die Präzisierung vom Januar 2026 kennen wir nur aus Presseberichten (PC Gamer, GamingOnLinux). Die Primärseite im Steamworks-Partnerbereich ist nur mit Konto lesbar. **Nachholen, sobald das Konto steht**, und dann den Formulartext für die gewählte KI-Linie (Frage 3) entwerfen (Paket C-22).

## 4. Konkurrenz

GDD Kapitel 2 um Drive Together und TerraTech Legion (beide Mai 2026) ergänzen. Die genaue Analyse von TerraTech Legion läuft in einem eigenen Arbeitsstrang; das Ergebnis wird dort in GDD Kapitel 2 eingetragen. Noch nicht einzeln geprüft: Driveloop: Survivors, Dungeons & Drivers, Co-Drive Chaos, Rogue Tanks.

## Quellen

- Next Fest Juni 2027: https://partner.steamgames.com/doc/marketing/upcoming_events/nextfest/june_2027
- Onboarding (21 Tage, Steuerprüfung): https://partner.steamgames.com/doc/gettingstarted/onboarding
- Coming Soon (2 Wochen, 7 Werktage): https://partner.steamgames.com/doc/store/coming_soon
- App-Gebühr: https://partner.steamgames.com/doc/gettingstarted/appfee
