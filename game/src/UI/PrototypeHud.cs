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
    private Label _charge = null!;
    private Panel _chargeBack = null!;
    private ColorRect _chargeFill = null!;
    private bool _chargeReady;
    private double _pulse;
    private double _radioTime;
    private double _bannerTime;

    // Sonnencreme auf der Scheibe (C-08): Flecken über der Bildmitte, blendet den Schützen.
    private readonly System.Collections.Generic.List<Panel> _cream = new();
    private static readonly (float X, float Y, float R)[] CreamBlobs =
    {
        (300, 170, 70), (430, 230, 95), (560, 160, 60), (620, 290, 80), (360, 320, 55), (500, 360, 65),
    };

    public override void _Ready()
    {
        // Zuerst anlegen, damit die Texte darüber lesbar bleiben.
        foreach (var (x, y, r) in CreamBlobs)
        {
            var style = new StyleBoxFlat { BgColor = new Color(1f, 0.96f, 0.82f) };
            style.SetCornerRadiusAll((int)r);
            var blob = new Panel { Position = new Vector2(x - r, y - r), Size = new Vector2(r * 2f, r * 2f), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
            blob.AddThemeStyleboxOverride("panel", style);
            AddChild(blob);
            _cream.Add(blob);
        }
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
        // Ladeanzeige der Sonderwaffe (Eiskugel): oben rechts, für beide sichtbar. Der Fahrer soll den Moment mit absprechen.
        _charge = MakeLabel(new Vector2(700, 46), 12);
        _charge.HorizontalAlignment = HorizontalAlignment.Right;
        _charge.Size = new Vector2(252, 18);
        var back = new StyleBoxFlat { BgColor = new Color(0f, 0f, 0f, 0.55f), BorderColor = new Color(0.75f, 0.95f, 1f) };
        back.SetBorderWidthAll(1);
        _chargeBack = new Panel { Position = new Vector2(752, 66), Size = new Vector2(200, 10), MouseFilter = Control.MouseFilterEnum.Ignore };
        _chargeBack.AddThemeStyleboxOverride("panel", back);
        AddChild(_chargeBack);
        _chargeFill = new ColorRect { Position = new Vector2(1, 1), Size = new Vector2(0, 8), Color = new Color(0.55f, 0.85f, 1f), MouseFilter = Control.MouseFilterEnum.Ignore };
        _chargeBack.AddChild(_chargeFill);
        SetSpecialCharge(false, 0f, "");
        RefreshHelp();
    }

    /// <summary>Ladebalken der eingebauten Sonderwaffe. Voll: Balken und Text pulsieren.</summary>
    public void SetSpecialCharge(bool visible, float charge, string text)
    {
        _charge.Visible = _chargeBack.Visible = visible;
        if (!visible) return;
        _charge.Text = text;
        _chargeReady = charge >= 1f;
        _chargeFill.Size = new Vector2(198f * Mathf.Clamp(charge, 0f, 1f), 8f);
        if (!_chargeReady)
        {
            _chargeFill.Color = new Color(0.55f, 0.85f, 1f);
            _charge.Modulate = new Color(0.8f, 0.95f, 1f);
        }
    }

    public string SpecialChargeText => _charge.Visible ? _charge.Text : "";

    /// <summary>Funkspruch der Chefin, ein paar Sekunden sichtbar.</summary>
    public void Radio(string text, double seconds)
    {
        _radio.Text = text;
        _radioTime = seconds;
    }

    public string RadioText => _radioTime > 0 ? _radio.Text : "";

    public void SetOrder(string text) => _order.Text = text;

    /// <summary>Creme-Flecken, 0 = weg, 1 = frisch getroffen. Sie verblassen mit der Restzeit.</summary>
    public void SetCreamSplat(float amount)
    {
        for (int k = 0; k < _cream.Count; k++)
        {
            // Die Flecken laufen nacheinander ab, die großen zuletzt.
            float a = Mathf.Clamp(amount * 1.4f - k * 0.08f, 0f, 0.92f);
            _cream[k].Visible = a > 0.01f;
            _cream[k].Modulate = new Color(1f, 1f, 1f, a);
        }
    }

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
        if (_chargeReady && _charge.Visible)
        {
            _pulse += delta;
            float a = 0.6f + 0.4f * Mathf.Sin((float)_pulse * 8f);
            _chargeFill.Color = new Color(0.85f + 0.15f * a, 1f, 1f);
            _charge.Modulate = new Color(1f, 1f, 0.5f + 0.5f * a);
        }
        if (_radioTime > 0) { _radioTime -= delta; if (_radioTime <= 0) _radio.Text = ""; }
        if (_bannerTime > 0)
        {
            _bannerTime -= delta;
            if (_bannerTime <= 0) _banner.Text = "";
        }
    }
}
