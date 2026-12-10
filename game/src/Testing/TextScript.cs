using System.Collections.Generic;
using System.Linq;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Texte-Test (<c>--texte-test</c>, Umsetzungsplan 5.9): Passen alle Spieltexte in allen sieben Sprachen?
/// Je Sprache öffnet er jede Menüseite (Hauptmenü, Unterseiten, Kartenpool, Codex, Briefing, Steuerung, Pause) und
/// das HUD im laufenden Spiel und prüft jedes sichtbare Label und jeden Knopf mit <see cref="TextFit"/>: Text nicht
/// abgeschnitten, nichts ragt aus dem Bild, jedes Zeichen hat eine Schrift. Dazu Platzproben ohne Szene: jede Karte
/// (Name und Text auf der Kartenwahl), jeder Funkspruch der Chefin und die langen Einblendungen im Banner.
/// Zum Schluss deckt die Schrift jedes Zeichen jedes Textes ab (sonst Kästchen statt Zeichen).
/// </summary>
internal sealed class TextScript : RunScript
{
    private static readonly MenuPage[] Pages =
    {
        MenuPage.Main, MenuPage.Play, MenuPage.Modes, MenuPage.Online, MenuPage.Settings, MenuPage.Workshop,
        MenuPage.Cards, MenuPage.Codex, MenuPage.Briefing, MenuPage.Controls,
    };

    /// <summary>Einblendungen im Banner (900 × 80, Schrift 22): höchstens drei Zeilen.</summary>
    private static readonly string[] BannerPrefixes = { "ENEMY_", "BOSS_", "FINAL_", "STOP_", "OVERTIME", "CRATE_OPEN", "SOLO_", "MENU_COUCH_ONE_DEVICE" };

    private readonly List<string> _errors = new();
    private readonly List<(string Locale, string Where)> _steps = new();
    private int _step = -1;
    private bool _done;
    private int _wait;
    private ulong _lastProcessFrame = ulong.MaxValue;
    private Control? _probeRoot;

    public TextScript(Main main) : base(main)
    {
        foreach (var locale in Loc.Locales)
        {
            foreach (var p in Pages) _steps.Add((locale, p.ToString()));
            _steps.Add((locale, "Pause"));
            _steps.Add((locale, "HUD"));
        }
    }

    /// <summary>Menü zuerst, dann das HUD: eigener Ablauf über <see cref="Main.OpenMenuForTest"/>, nicht das Startmenü.</summary>
    public override bool SkipsHof => true;

    public override void Prepare()
    {
        Main.Combat.SpawningEnabled = false;
        Main.Combat.GodMode = true;
        // Probe-Labels für die Platzproben: in einer eigenen, unsichtbaren Ebene, damit sie Thema und Schrift erben.
        var layer = new CanvasLayer { Name = "TextProbe", Visible = false };
        Main.AddChild(layer);
        _probeRoot = new Control();
        layer.AddChild(_probeRoot);
    }

    public override void Frame()
    {
        ulong pf = Engine.GetProcessFrames();
        if (pf == _lastProcessFrame) return;
        _lastProcessFrame = pf;
        if (_done || _wait-- > 0) return;

        if (_step >= 0) CheckStep(_steps[_step]);
        _step++;
        if (_step >= _steps.Count) { Finish(); return; }

        var (locale, where) = _steps[_step];
        if (TranslationServer.GetLocale() != locale)
        {
            TranslationServer.SetLocale(locale);
            Probes(locale);
        }
        if (where == "HUD") Main.CloseMenuForTest();
        else if (where == "Pause") Main.OpenMenuForTest(MenuPage.Pause);
        else
        {
            var page = System.Enum.Parse<MenuPage>(where);
            Main.OpenMenuForTest(MenuPage.Main, page == MenuPage.Main ? null : page);
        }
        _wait = 3; // Container ordnen sich verzögert an, das HUD füllt sich im nächsten Tick.
    }

    private void CheckStep((string Locale, string Where) s)
    {
        Node? root = s.Where == "HUD" ? Main.Hud : Main.Menu;
        if (root == null) { _errors.Add($"{s.Locale}/{s.Where}: nichts offen"); return; }
        foreach (var e in TextFit.Check(root, new Rect2(0, 0, 960, 540)))
            _errors.Add($"{s.Locale}/{s.Where}: {e}");
    }

    /// <summary>Platzproben ohne Szene: Karten, Funk und Banner mit denselben Maßen wie im Spiel.</summary>
    private void Probes(string locale)
    {
        foreach (var card in Main.Pool.Cards)
        {
            // CardFace (10.12.2026): Name und Text werden bis zur kleinsten Stufe verkleinert; die muss passen.
            Fit(locale, card.NameKey, Loc.T(card.NameKey), CardFace.NameWidth, CardFace.NameSizes[^1], CardFace.NameHeight);
            Fit(locale, card.TextKey, Loc.T(card.TextKey), CardFace.TextWidth, CardFace.TextSizes[^1], CardFace.TextHeight);
        }
        var keys = Keys().ToList();
        if (keys.Count < 600) _errors.Add($"{locale}: nur {keys.Count} Schlüssel aus texte.csv gelesen");
        foreach (var key in keys)
        {
            // Funk der Chefin: PrototypeHud._radio, 388 × 80 bei 13 pt (links davon das Funkgerät); Platzhalter mit einem typischen Namen.
            if (key.StartsWith("CHEF_") && key != "CHEF_PREFIX")
                Fit(locale, key, Loc.F("CHEF_PREFIX", Fill(Loc.T(key))), 388, 13, 80);
            if (BannerPrefixes.Any(key.StartsWith) && !key.EndsWith("_ARROW") && !key.EndsWith("_LABEL") && key != "FINAL_SPRINT")
                Fit(locale, key, Fill(Loc.T(key)), 900, 22, 92);
        }
        // Jedes Zeichen jedes Textes braucht eine Schrift (sonst Kästchen).
        var font = _probeRoot!.GetThemeDefaultFont();
        foreach (var key in keys)
        {
            var missing = Loc.T(key).Where(c => !char.IsWhiteSpace(c) && !char.IsControl(c) && !char.IsSurrogate(c) && !font.HasChar(c)).Distinct().ToArray();
            if (missing.Length > 0) _errors.Add($"{locale}/{key}: keine Schrift für „{new string(missing)}“ (tools/schriften.py laufen lassen)");
        }
    }

    /// <summary>Alle Schlüssel der deutschen Texte. Dafür importiert Godot texte.csv unkomprimiert (compress=0), sonst nennt die Übersetzung ihre Schlüssel nicht.</summary>
    private static IEnumerable<string> Keys() =>
        TranslationServer.FindTranslations("de", true).SelectMany(t => t.GetMessageList()).Select(k => k.ToString()).Distinct();

    /// <summary>Platzhalter durch typische, eher lange Werte ersetzen.</summary>
    private static string Fill(string text)
    {
        try { return string.Format(text, Loc.F("PLAYER_N", 2), "1234", "88", "99", "77", "66", "55", "44"); }
        catch (System.FormatException) { return text; }
    }

    private int _probes;

    private void Fit(string locale, string key, string text, float width, int fontSize, float maxHeight)
    {
        _probes++;
        if (TextFit.Probe(_probeRoot!, text, width, fontSize, maxHeight) is { } e) _errors.Add($"{locale}/{key}: {e}");
    }

    private void Finish()
    {
        _done = true;
        TranslationServer.SetLocale("de");
        if (_errors.Count == 0 && (TextFit.Checked < 500 || _probes < 500))
            _errors.Add($"zu wenig geprüft ({TextFit.Checked} Texte, {_probes} Proben)");
        bool ok = _errors.Count == 0;
        if (ok) GD.Print($"TEXTE-TEST OK: {Loc.Locales.Length} Sprachen ({string.Join(", ", Loc.Locales)}), {Pages.Length + 1} Menüseiten und HUD ({TextFit.Checked} Texte geprüft), {_probes} Platzproben (Karten, Funk, Banner), Schriftabdeckung");
        else
        {
            foreach (var e in _errors) GD.PrintErr("  " + e);
            GD.PrintErr($"TEXTE-TEST FEHLER: {_errors.Count} Stellen, z. B. {_errors[0]}");
        }
        Main.GetTree().Quit(ok ? 0 : 1);
    }
}

/// <summary>
/// Prüft, ob Texte in ihre Steuerelemente passen (Plan 5.9). Für jedes sichtbare Label und jeden Knopf unter einem Knoten:
/// abgeschnittener Text (Knopf mit ClipText, Label mit ClipText oder Kürzung), Rand aus dem Bild (nicht in einer
/// ScrollContainer-Liste) und Zeichen ohne Schrift. Gibt die Fundstellen als lesbare Zeilen zurück.
/// </summary>
internal static class TextFit
{
    /// <summary>Wie viele Texte bisher geprüft wurden (Plausibilität im Testergebnis).</summary>
    public static int Checked { get; private set; }

    public static IEnumerable<string> Check(Node root, Rect2 screen)
    {
        foreach (var c in Walk(root))
        {
            if (!c.IsVisibleInTree()) continue;
            string text = c switch { Label l => l.Text, Button b => b.Text, _ => "" };
            if (text.Length == 0) continue;
            Checked++;
            string name = $"{c.GetParent()?.Name}/{c.Name} „{Short(text)}“";
            var font = c.GetThemeFont("font");
            int size = c.GetThemeFontSize("font_size");

            var missing = text.Where(ch => !char.IsWhiteSpace(ch) && !char.IsControl(ch) && !char.IsSurrogate(ch) && !font.HasChar(ch)).Distinct().ToArray();
            if (missing.Length > 0) yield return $"{name}: keine Schrift für „{new string(missing)}“";

            float need = text.Split('\n').Max(line => font.GetStringSize(line, HorizontalAlignment.Left, -1, size).X);
            if (c is Button { AutowrapMode: TextServer.AutowrapMode.Off } btn)
            {
                var style = btn.GetThemeStylebox("normal");
                float room = btn.Size.X - (style?.GetMinimumSize().X ?? 0);
                if (need > room + 1f) yield return $"{name}: abgeschnitten, braucht {need:0} px, Platz {room:0} px";
            }
            else if (c is Label lab && lab.AutowrapMode == TextServer.AutowrapMode.Off
                     && (lab.ClipText || lab.TextOverrunBehavior != TextServer.OverrunBehavior.NoTrimming) && need > lab.Size.X + 1f)
                yield return $"{name}: abgeschnitten, braucht {need:0} px, Platz {lab.Size.X:0} px";

            // Aus dem Bild: in einer Scroll-Liste nur seitlich, sonst ganz.
            var r = c.GetGlobalRect();
            bool scrolled = InScroll(c);
            bool outside = r.Position.X < screen.Position.X - 1 || r.End.X > screen.End.X + 1
                           || (!scrolled && (r.Position.Y < screen.Position.Y - 1 || r.End.Y > screen.End.Y + 1));
            if (outside) yield return $"{name}: ragt aus dem Bild ({r.Position.X:0},{r.Position.Y:0} bis {r.End.X:0},{r.End.Y:0})";
        }
    }

    /// <summary>
    /// Platzprobe ohne Szene: ein umbrechendes Label mit dieser Breite und Schriftgröße unter <paramref name="parent"/>
    /// (erbt Thema und Schrift). Gibt eine Fehlerzeile zurück, wenn der Text höher als <paramref name="maxHeight"/> wird.
    /// </summary>
    public static string? Probe(Control parent, string text, float width, int fontSize, float maxHeight)
    {
        var l = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, Text = text, Size = new Vector2(width, 0) };
        l.AddThemeFontSizeOverride("font_size", fontSize);
        l.AddThemeConstantOverride("outline_size", 4);
        parent.AddChild(l);
        l.Size = new Vector2(width, 0);
        float h = l.GetMinimumSize().Y;
        string? error = h > maxHeight + 0.5f ? $"{l.GetLineCount()} Zeilen, {h:0} px hoch statt höchstens {maxHeight:0} (Breite {width:0}, {fontSize} pt)" : null;
        parent.RemoveChild(l);
        l.QueueFree();
        return error;
    }

    private static IEnumerable<Control> Walk(Node n)
    {
        foreach (var child in n.GetChildren())
        {
            if (child is Control c) yield return c;
            foreach (var d in Walk(child)) yield return d;
        }
    }

    private static bool InScroll(Node n)
    {
        for (var p = n.GetParent(); p != null; p = p.GetParent())
            if (p is ScrollContainer) return true;
        return false;
    }

    private static string Short(string s)
    {
        s = s.Replace('\n', ' ');
        return s.Length <= 40 ? s : s[..40] + "…";
    }
}
