using System;
using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Texte-Check für Modi mit eigener Szene (Rennen, Duell; Plan 5.9, Stabilitätsrunde 10.12.2026): geht alle sieben
/// Sprachen durch, zeigt je Sprache jede Ansicht (Auswahl, HUD, Pause, Ergebnis …) wirklich an und prüft sie nach
/// dem Anordnen mit <see cref="TextFit"/>. Dazu Platzproben ohne Szene für Texte, die nur kurz aufblitzen
/// (Banner, Karten), oder Ansichten mit vielen Varianten (Wagenwahl je Strecke). Wird je Physik-Bild weitergeschaltet.
/// </summary>
internal sealed class ModeTextSweep
{
    private readonly Node _root;
    private readonly string[] _views;
    private readonly Action<string> _show;
    private readonly Action<ModeTextSweep> _probes;
    private readonly Func<IEnumerable<string>>? _extra;
    private readonly List<(string Locale, string View)> _steps = new();
    private readonly Control _probeRoot;
    private int _step = -1;
    private int _wait;
    private string _locale = "";

    public List<string> Errors { get; } = new();
    public int Probes { get; private set; }
    public int Views => _steps.Count;
    public bool Done { get; private set; }

    /// <param name="root">Knoten, unter dem die Ansichten liegen (HUD-Ebene).</param>
    /// <param name="views">Namen der Ansichten, je Sprache in dieser Reihenfolge.</param>
    /// <param name="show">Schaltet die genannte Ansicht ein.</param>
    /// <param name="probes">Platzproben für die gerade eingestellte Sprache (über <see cref="Fit"/> und <see cref="Line"/>).</param>
    /// <param name="extra">Zusätzliche Prüfungen nach dem Anordnen (z. B. Label wächst in ein Nachbarelement).</param>
    public ModeTextSweep(Node root, string[] views, Action<string> show, Action<ModeTextSweep> probes, Func<IEnumerable<string>>? extra = null)
    {
        _root = root;
        _views = views;
        _show = show;
        _probes = probes;
        _extra = extra;
        foreach (var locale in Loc.Locales)
            foreach (var v in views) _steps.Add((locale, v));
        // Probe-Labels in einer unsichtbaren Ebene, damit sie Thema und Schrift erben.
        var layer = new CanvasLayer { Name = "TextProbe", Visible = false };
        root.AddChild(layer);
        _probeRoot = new Control();
        layer.AddChild(_probeRoot);
    }

    public string Locale => _locale;

    /// <summary>Ein Schritt je Aufruf: vorige Ansicht prüfen, nächste zeigen, drei Bilder zum Anordnen warten.</summary>
    public void Frame()
    {
        if (Done || _wait-- > 0) return;
        if (_step >= 0)
        {
            var (loc, view) = _steps[_step];
            foreach (var e in TextFit.Check(_root, new Rect2(0, 0, 960, 540))) Errors.Add($"{loc}/{view}: {e}");
            if (_extra != null) foreach (var e in _extra()) Errors.Add($"{loc}/{view}: {e}");
        }
        _step++;
        if (_step >= _steps.Count)
        {
            Done = true;
            TranslationServer.SetLocale("de");
            if (Errors.Count == 0 && (Probes < 50 || _steps.Count < Loc.Locales.Length)) Errors.Add($"zu wenig geprüft ({Probes} Proben, {_steps.Count} Ansichten)");
            return;
        }
        var (locale, next) = _steps[_step];
        if (locale != _locale)
        {
            _locale = locale;
            TranslationServer.SetLocale(locale);
            _probes(this);
        }
        _show(next);
        _wait = 3;
    }

    /// <summary>Umbrechender Text: passt er bei dieser Breite und Schriftgröße in die Höhe?</summary>
    public void Fit(string where, string text, float width, int fontSize, float maxHeight)
    {
        Probes++;
        if (TextFit.Probe(_probeRoot, text, width, fontSize, maxHeight) is { } e) Errors.Add($"{_locale}/{where}: {e}");
    }

    /// <summary>Einzeiliger Text ohne Umbruch: passt er in die Breite?</summary>
    public void Line(string where, string text, float width, int fontSize)
    {
        Probes++;
        var font = _probeRoot.GetThemeDefaultFont();
        foreach (var line in text.Split('\n'))
        {
            float w = font.GetStringSize(line, HorizontalAlignment.Left, -1, fontSize).X;
            if (w > width + 1f) Errors.Add($"{_locale}/{where}: „{line}“ braucht {w:0} px, Platz {width:0} px ({fontSize} pt)");
        }
    }
}
