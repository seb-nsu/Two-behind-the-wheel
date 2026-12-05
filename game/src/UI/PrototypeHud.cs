using Godot;

namespace ZweiAmSteuer.UI;

/// <summary>Text-HUD für den Prototyp: Rollen, Tempo, Ressourcen, 15-Minuten-Timer, Sonderkarte, Netz, Tastenhilfe.</summary>
public partial class PrototypeHud : CanvasLayer
{
    private Label _status = null!;
    private Label _help = null!;
    private Label _banner = null!;
    private Label _timer = null!;
    private Label _stage = null!;
    private Label _special = null!;
    private Label _net = null!;
    private Label _radio = null!;
    private Label _order = null!;
    private double _radioTime;
    private double _bannerTime;

    public override void _Ready()
    {
        _status = MakeLabel(new Vector2(8, 6), 13);
        _help = MakeLabel(new Vector2(8, 482), 10);
        _banner = MakeLabel(new Vector2(0, 130), 22);
        _banner.HorizontalAlignment = HorizontalAlignment.Center;
        _banner.Size = new Vector2(900, 80);
        _banner.Position = new Vector2(30, 120);
        _banner.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _banner.Modulate = new Color(1f, 0.9f, 0.3f);
        _timer = MakeLabel(new Vector2(0, 4), 26);
        _timer.HorizontalAlignment = HorizontalAlignment.Center;
        _timer.Size = new Vector2(960, 34);
        _stage = MakeLabel(new Vector2(0, 36), 12);
        _stage.HorizontalAlignment = HorizontalAlignment.Center;
        _stage.Size = new Vector2(960, 20);
        // Wächst nach oben, damit mehrere Zeilen (Sonderkarte, Hitze, Sorte, Bestellung, Mörser) nicht in die Hilfe laufen.
        _special = MakeLabel(new Vector2(0, 278), 14);
        _special.HorizontalAlignment = HorizontalAlignment.Center;
        _special.VerticalAlignment = VerticalAlignment.Bottom;
        _special.Size = new Vector2(960, 200);
        _special.Modulate = new Color(0.85f, 0.6f, 1f);
        _net = MakeLabel(new Vector2(560, 6), 11);
        _net.HorizontalAlignment = HorizontalAlignment.Right;
        _net.Size = new Vector2(392, 40);
        _net.Modulate = new Color(0.6f, 1f, 0.7f);
        _radio = MakeLabel(new Vector2(8, 300), 14);
        _radio.Size = new Vector2(420, 80);
        _radio.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _radio.Modulate = new Color(1f, 0.75f, 0.45f);
        _order = MakeLabel(new Vector2(0, 56), 13);
        _order.HorizontalAlignment = HorizontalAlignment.Center;
        _order.Size = new Vector2(960, 20);
        _order.Modulate = new Color(1f, 0.75f, 0.45f);
        RefreshHelp();
    }

    /// <summary>Funkspruch der Chefin, ein paar Sekunden sichtbar.</summary>
    public void Radio(string text, double seconds)
    {
        _radio.Text = text;
        _radioTime = seconds;
    }

    public string RadioText => _radioTime > 0 ? _radio.Text : "";

    public void SetOrder(string text) => _order.Text = text;

    private Label MakeLabel(Vector2 pos, int fontSize)
    {
        var l = new Label { Position = pos };
        l.AddThemeFontSizeOverride("font_size", fontSize);
        l.AddThemeColorOverride("font_color", Colors.White);
        l.AddThemeColorOverride("font_outline_color", Colors.Black);
        l.AddThemeConstantOverride("outline_size", 4);
        AddChild(l);
        return l;
    }

    public void RefreshHelp() => _help.Text = $"{Loc.T("HELP_1")}\n{Loc.T("HELP_2")}\n{Loc.T("HELP_3")}";

    public void SetStatus(string text) => _status.Text = text;

    public void SetTimer(string time, string stage, bool urgent)
    {
        _timer.Text = time;
        _timer.Modulate = urgent ? new Color(1f, 0.4f, 0.3f) : Colors.White;
        _stage.Text = stage;
    }

    public void SetSpecial(string text) => _special.Text = text;

    public void SetNet(string text) => _net.Text = text;

    public string BannerText => _banner.Text;

    public void Flash(string text, double seconds = 1.5)
    {
        // Nach Rundenende bleibt der Endbildschirm stehen. Vorher überschrieben spätere Banner
        // (Level, Bestellung, Final-Sprint, F7) den Endtext, und nach ihrer Zeit war das Banner leer (Bot-Test 05.12.2026).
        if (EndShown) return;
        _banner.Text = text;
        _bannerTime = seconds;
    }

    /// <summary>True, sobald der Endbildschirm steht. Danach ändern Flash-Aufrufe das Banner nicht mehr.</summary>
    public bool EndShown { get; private set; }

    /// <summary>Endbildschirm (Feierabend oder Wrack) mit Statistik. Bleibt bis zum Neustart (Szene lädt neu) stehen.</summary>
    public void ShowEnd(string text)
    {
        EndShown = true;
        _banner.Text = text;
        _bannerTime = 0;
    }

    public override void _Process(double delta)
    {
        if (_radioTime > 0) { _radioTime -= delta; if (_radioTime <= 0) _radio.Text = ""; }
        if (_bannerTime > 0)
        {
            _bannerTime -= delta;
            if (_bannerTime <= 0) _banner.Text = "";
        }
    }
}
