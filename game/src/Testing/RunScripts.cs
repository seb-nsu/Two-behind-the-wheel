using System.Linq;
using ZweiAmSteuer.Boot;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Wählt das Testskript nach der Kommandozeile (Review-Paket C-06). Höchstens eins läuft pro Run.
/// <list type="bullet">
/// <item><c>--smoke-test</c>: Fahren, Kampf, Karten, Lieferstopp, Boss, Texte (CI und EXE-Smoke-Test)</item>
/// <item><c>--benchmark</c>: 300 Gegner, Rechenzeit und Bildrate (Aufgabe 1.11)</item>
/// <item><c>--hof-test</c> (mit <c>--hof-ramme</c>): Onboarding im Hof (Aufgabe 3.12)</item>
/// <item><c>--ende-test</c> (mit <c>--ende-wrack</c> oder <c>--ende-kunde</c>): Endbildschirm bleibt stehen, Schlusslieferung</item>
/// <item><c>--gamepad-test</c>: zwei virtuelle Gamepads, Abstecken und Anstecken</item>
/// <item><c>--menue-test</c>: Hauptmenü und Neustart über <c>Game</c></item>
/// <item><c>--camping-test --biom=camping</c>: Campingplatz-Greybox, Gas-Kette, Stinkwolke (C-38)</item>
/// <item><c>--garten-test --biom=garten</c>: Kleingartenkolonie, Hecken, Zwergen-Splitter, Dünger-Wolke, Fontäne (07.12.2026)</item>
/// <item><c>--hafen-test --biom=hafen</c>: Hafen, Containerstapel, Kräne, Fischköder für Möwen, Sturz ins Becken mit Rettungsring (07.12.2026)</item>
/// <item><c>--vulkan-test --biom=vulkan</c>: Vulkan-Freizeitpark, Feuer-Rammbock, Piñata-Sonderkarte, Lava, Booster-Pad auf den Achterbahn-Damm (07.12.2026)</item>
/// <item><c>--schicht-test --schicht=5</c>: Schwierigkeitsstufen, Regeln der Feiertagsschicht, Nacht, Menütexte, zurück zur Frühschicht (Plan 7.3)</item>
/// <item><c>--einstieg-test --einstieg=1</c>: erste Schicht ohne Tagesaufträge, Bimmel und Kompromiss-/Sonderkarten, Hof-Kunde, Solo entspannt (11.12.2026)</item>
/// <item><c>--tipps-test</c>: Einsteiger-Tipps (Rollen, Wagen) im HUD und Profil, Schattenstufen (10.12.2026)</item>
/// <item><c>--foto-test</c>: Fotomodus, freie Kamera, sechs Kamerafahrten, Spiel laufen lassen, Zeitlupe (Plan 3.23)</item>
/// <item><c>--varianten-test --variante=demo|friendspass</c>: Menü, Biom und Wagen der Variante, Demo-Ende (Plan 4.1, 4.10)</item>
/// <item><c>--boss-test</c>: die fünf Abschlussbosse nacheinander, Modell, Lebensbalken, Vorwarnung, Sieg (08.12.2026)</item>
/// <item><c>--muell-test --wagen=muell</c>: Müllwagen, Förderband, Pressladung (07.12.2026)</item>
/// <item><c>--traktor-test --wagen=traktor</c>: Traktor, Mähwerk, Grasfangkorb, Heuballen-Walze (07.12.2026)</item>
/// <item><c>--limo-test --wagen=limo</c>: Limousine, Schussfeld hinten, Dosenkette, Brautstrauß (07.12.2026)</item>
/// <item><c>--pizza-test --wagen=pizza</c>: Pizza-Roller, Schussfeld rechts, Ofen, Lieferpizza, Familienpizza (08.12.2026)</item>
/// <item><c>--feuerwehr-test --wagen=feuerwehr</c>: Feuerwehr, Wasserdruck, Pumpen im Takt, Laube löschen, Löschschaum (08.12.2026)</item>
/// <item><c>--fahrschule-test --wagen=fahrschule</c>: Fahrschulwagen, Fuhrpark, Ansagen, Doppelpedal, Pylonen (08.12.2026)</item>
/// <item><c>--zombiemeister-test</c>: Zombiemeister kauft Trupp und Ölfleck, Wrack, Seitentausch (GDD 12.1)</item>
/// <item><c>--texte-test</c>: alle Sprachen, jede Menüseite, HUD, Karten, Funk: Überlauf und Schriftabdeckung (Plan 5.9)</item>
/// <item><c>--musik-test</c>: Musik-Spieler, Übergänge im Takt, Lautstärke (Aufgabe 3.14)</item>
/// <item><c>--replay-test</c>: Replay-Taste, Clips hoch und quer (MP4 oder AVI), Streamer-Modus (Plan 5.8)</item>
/// <item><c>--gegner-galerie=ordner</c>: alle Gegnertypen in einer Reihe, Bild speichern (braucht ein Fenster)</item>
/// <item><c>--bilder=ordner</c>: Wagen an feste Orte der Arena stellen, je ein Bild speichern (braucht ein Fenster)</item>
/// <item><c>--wagen-bilder=ordner</c>: Wagen mit Trophäen und Schäden, Schlusskunde (braucht ein Fenster)</item>
/// <item><c>--menue-bilder=ordner</c>: Möwen, Werkzeugkasten, Hauptmenü, Briefing, Codex, Hilfe (braucht ein Fenster)</item>
/// <item><c>--lesbar-bilder=ordner</c>: Sortenformen, Bestellblasen, Klappe, Pings, Boss-Schwäche, Müll-Tonne (braucht ein Fenster)</item>
/// <item><c>--hud-bilder=ordner</c>: HUD mit Wagenwerten und Karten, Kartenwahl, Boss-Balken (braucht ein Fenster)</item>
/// <item><c>--koop-bilder=ordner</c>: Kundenpaar, Lieferstopp-Arten, Final-Pfeil, Evolution, Wrack-Grund (braucht ein Fenster)</item>
/// <item><c>--bimmel-bilder=ordner</c>: Bimmel mit Schallwelle, Kunden mit Noten, Funk der Chefin (braucht ein Fenster)</item>
/// <item><c>--foto-bilder=ordner</c>: Fotomodus, je Kamerafahrt ein Foto mitten in der Horde (braucht ein Fenster)</item>
/// <item><c>--replay-clip=ordner</c>: Bot fährt 18 s, Replay-Taste, echter Beispiel-Clip hoch und quer (braucht ein Fenster)</item>
/// <item><c>--bewegung-test</c>: alle Gegner und Bosse auf Rutschen, starre Haltung, Schweben und Zittern prüfen, Ergebnis als Liste</item>
/// <item><c>--effekt-bilder=ordner</c>: feste Vergleichsbilder von Turbo und Explosion (mit <c>--biom=…</c>, <c>--schicht=…</c>)</item>
/// <item><c>--szenen-bilder=ordner</c>: Meute, Arenamitte und Boss, mit <c>--schicht=3</c> zwei Orte bei Nacht (braucht ein Fenster)</item>
/// <item><c>--net-smoke-host</c> / <c>--net-smoke-guest</c>: zwei Prozesse über ENet (mit <c>--net-drop=T</c>)</item>
/// </list>
/// </summary>
public static class RunScripts
{
    public static RunScript? Create(Main main, string[] args)
    {
        if (args.Contains("--benchmark")) return new Benchmark(main);
        if (args.Contains("--smoke-test")) return new SmokeScript(main);
        if (args.Contains("--hof-test")) return new HofScript(main);
        if (args.Contains("--ende-test")) return new EndScript(main, args.Contains("--ende-wrack"), args.Contains("--ende-kunde"));
        if (args.Contains("--gamepad-test")) return new GamepadScript(main);
        if (args.Contains("--menue-test")) return new MenuScript(main);
        if (args.Contains("--musik-test")) return new MusicScript(main);
        if (args.Contains("--texte-test")) return new TextScript(main);
        if (args.Contains("--replay-test")) return new ReplayScript(main);
        if (args.Contains("--camping-test")) return new CampingScript(main);
        if (args.Contains("--muell-test")) return new MuellScript(main);
        if (args.Contains("--traktor-test")) return new TraktorScript(main);
        if (args.Contains("--limo-test")) return new LimoScript(main);
        if (args.Contains("--pizza-test")) return new PizzaScript(main);
        if (args.Contains("--feuerwehr-test")) return new FeuerwehrScript(main);
        if (args.Contains("--fahrschule-test")) return new FahrschuleScript(main);
        if (args.Contains("--zombiemeister-test")) return new ZombieMasterScript(main);
        if (args.Contains("--garten-test")) return new GardenScript(main);
        if (args.Contains("--hafen-test")) return new HarbourScript(main);
        if (args.Contains("--vulkan-test")) return new VolcanoScript(main);
        if (args.Contains("--boss-test")) return new BossScript(main);
        if (args.Contains("--bewegung-test")) return new MovementScript(main);
        if (args.FirstOrDefault(a => a.StartsWith("--effekt-bilder=")) is { } effects) return new EffectScript(main, effects["--effekt-bilder=".Length..]);
        if (args.FirstOrDefault(a => a.StartsWith("--szenen-bilder=")) is { } scenes) return new SzenenScript(main, scenes["--szenen-bilder=".Length..]);
        if (args.Contains("--schicht-test")) return new SchichtScript(main);
        if (args.Contains("--tipps-test")) return new TippsScript(main);
        if (args.Contains("--einstieg-test")) return new EinstiegScript(main);
        if (args.Contains("--foto-test")) return new FotoScript(main);
        if (args.Contains("--varianten-test")) return new VarianteScript(main);
        if (args.FirstOrDefault(a => a.StartsWith("--gegner-galerie")) is { } g)
            return new GalleryScript(main, g.Contains('=') ? g[(g.IndexOf('=') + 1)..] : "user://galerie");
        if (args.FirstOrDefault(a => a.StartsWith("--wagen-bilder")) is { } wb)
            return new WagenBilderScript(main, wb.Contains('=') ? wb[(wb.IndexOf('=') + 1)..] : "user://wagen");
        if (args.FirstOrDefault(a => a.StartsWith("--hud-bilder")) is { } hb)
            return new HudBilderScript(main, hb.Contains('=') ? hb[(hb.IndexOf('=') + 1)..] : "user://hud");
        if (args.FirstOrDefault(a => a.StartsWith("--koop-bilder")) is { } kb)
            return new KoopBilderScript(main, kb.Contains('=') ? kb[(kb.IndexOf('=') + 1)..] : "user://koop");
        if (args.FirstOrDefault(a => a.StartsWith("--lesbar-bilder")) is { } lb)
            return new LesbarBilderScript(main, lb.Contains('=') ? lb[(lb.IndexOf('=') + 1)..] : "user://lesbar");
        if (args.FirstOrDefault(a => a.StartsWith("--bimmel-bilder")) is { } bb)
            return new BimmelBilderScript(main, bb.Contains('=') ? bb[(bb.IndexOf('=') + 1)..] : "user://bimmel");
        if (args.FirstOrDefault(a => a.StartsWith("--menue-bilder")) is { } mb)
            return new MenuBilderScript(main, mb.Contains('=') ? mb[(mb.IndexOf('=') + 1)..] : "user://menue");
        if (args.FirstOrDefault(a => a.StartsWith("--foto-bilder")) is { } fb)
            return new FotoBilderScript(main, fb.Contains('=') ? fb[(fb.IndexOf('=') + 1)..] : "user://fotos");
        if (args.FirstOrDefault(a => a.StartsWith("--replay-clip")) is { } rc)
            return new ReplayLiveScript(main, rc.Contains('=') ? rc[(rc.IndexOf('=') + 1)..] : "user://replay-clip");
        if (args.FirstOrDefault(a => a.StartsWith("--bilder")) is { } b)
            return new BilderScript(main, b.Contains('=') ? b[(b.IndexOf('=') + 1)..] : "user://bilder");
        if (NetZombieMasterSmoke.Create(main, args) is { } zm) return zm;
        return NetSmoke.Create(main, args);
    }
}
