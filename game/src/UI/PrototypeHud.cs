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
    private Label _chime = null!;
    private bool _chimeReady;
    private double _chimePulse;
    private Label _order = null!;
    private Label _charge = null!;
    // Trinkgeld-Kette (Richtung A): große Zahl, Schmelzbalken, Punkte, darunter die Tagesaufträge.
    private Label _chain = null!;
    private Label _score = null!;
    private Label _goals = null!;
    private Label _hint = null!;
    private PanelContainer _hintBox = null!;
    private Panel _meltBack = null!;
    private ColorRect _meltFill = null!;
    private int _shownChain;
    private float _chainPunch;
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
        _chime = MakeLabel(new Vector2(8, 280), 13);
        _chime.Size = new Vector2(420, 18);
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

        _chain = MakeLabel(new Vector2(700, 80), 24);
        _chain.HorizontalAlignment = HorizontalAlignment.Right;
        _chain.Size = new Vector2(252, 30);
        _chain.PivotOffset = new Vector2(220, 15);
        _chain.Modulate = new Color(1f, 0.55f, 0.75f);
        var meltBack = new StyleBoxFlat { BgColor = new Color(0f, 0f, 0f, 0.55f), BorderColor = new Color(1f, 0.75f, 0.85f) };
        meltBack.SetBorderWidthAll(1);
        _meltBack = new Panel { Position = new Vector2(752, 112), Size = new Vector2(200, 8), MouseFilter = Control.MouseFilterEnum.Ignore };
        _meltBack.AddThemeStyleboxOverride("panel", meltBack);
        AddChild(_meltBack);
        _meltFill = new ColorRect { Position = new Vector2(1, 1), Size = new Vector2(0, 6), Color = new Color(1f, 0.6f, 0.75f), MouseFilter = Control.MouseFilterEnum.Ignore };
        _meltBack.AddChild(_meltFill);
        _score = MakeLabel(new Vector2(700, 122), 12);
        _score.HorizontalAlignment = HorizontalAlignment.Right;
        _score.Size = new Vector2(252, 18);
        _goals = MakeLabel(new Vector2(612, 142), 11);
        _goals.HorizontalAlignment = HorizontalAlignment.Right;
        _goals.Size = new Vector2(340, 60);
        _goals.Modulate = new Color(1f, 0.85f, 0.6f);
        SetChain(0, 1f, 0f, 0, "");

        // Einsteiger-Tipp (Tutorial-Runde 10.12.2026): unter Uhr und Auftrag, mit dunklem Kasten, damit er über der
        // bunten Arena lesbar bleibt. Unter der Auftragszeile (y 56), zwischen Statuszeilen links und Ladebalken rechts.
        var hintStyle = new StyleBoxFlat { BgColor = new Color(0.05f, 0.1f, 0.18f, 0.78f), BorderColor = new Color(0.45f, 0.85f, 1f) };
        hintStyle.SetBorderWidthAll(1);
        hintStyle.SetCornerRadiusAll(4);
        hintStyle.SetContentMarginAll(6);
        _hintBox = new PanelContainer { Position = new Vector2(338, 76), Size = new Vector2(408, 10), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _hintBox.AddThemeStyleboxOverride("panel", hintStyle);
        AddChild(_hintBox);
        _hint = new Label { CustomMinimumSize = new Vector2(396, 0), AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center };
        _hint.AddThemeFontSizeOverride("font_size", 13);
        _hint.AddThemeColorOverride("font_color", new Color(0.85f, 0.97f, 1f));
        _hintBox.AddChild(_hint);
        RefreshHelp();
    }

    /// <summary>Einsteiger-Tipp setzen (leer = weg). Die letzte Sekunde blendet er aus.</summary>
    public void SetHint(string text, float timeLeft)
    {
        bool on = text.Length > 0;
        if (on && _hint.Text != text)
        {
            _hint.Text = text;
            _hintBox.Size = new Vector2(408, 10); // Höhe neu an den Text anpassen
        }
        _hintBox.Visible = on && !EndShown;
        _hintBox.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(timeLeft, 0f, 1f));
    }

    /// <summary>Für Tests: der sichtbare Einsteiger-Tipp.</summary>
    public string HintText => _hintBox.Visible ? _hint.Text : "";

    // Lebensbalken des Bosses (08.12.2026): oben mittig, Name, Phase und ein zweiter Balken für Glut/Schild/Tauchzeit.
    private Control? _boss;
    private Label _bossName = null!;
    private ColorRect _bossFill = null!;
    private ColorRect _bossGauge = null!;
    private Label _bossNote = null!;

    /// <summary>Lebensbalken des stärksten Bosses. <paramref name="gauge"/> &lt; 0 blendet den zweiten Balken aus.</summary>
    public void SetBoss(bool visible, string name, float hp01, bool enraged, float gauge, Color gaugeColor, string note, bool belowBand)
    {
        if (!visible) { if (_boss != null) _boss.Visible = false; return; }
        if (_boss == null) BuildBoss();
        _boss!.Visible = true;
        _boss.Position = new Vector2(250, belowBand ? 126 : 74);
        _bossName.Text = name;
        _bossName.Modulate = enraged ? new Color(1f, 0.45f, 0.35f) : new Color(1f, 0.9f, 0.6f);
        _bossFill.Size = new Vector2(456f * Mathf.Clamp(hp01, 0f, 1f), 10f);
        _bossFill.Color = enraged ? new Color(1f, 0.2f + 0.15f * Mathf.Sin((float)_pulse * 8f), 0.15f) : new Color(0.95f, 0.3f, 0.25f);
        _bossGauge.Visible = gauge >= 0f;
        _bossGauge.Size = new Vector2(456f * Mathf.Clamp(gauge, 0f, 1f), 4f);
        _bossGauge.Color = gaugeColor;
        _bossNote.Text = note;
    }

    /// <summary>Für Tests: Name im Boss-Balken, leer wenn keiner zu sehen ist.</summary>
    public string BossBarText => _boss is { Visible: true } ? _bossName.Text : "";

    private void BuildBoss()
    {
        _boss = new Control { Position = new Vector2(250, 78), Size = new Vector2(460, 44), MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_boss);
        _bossName = new Label { Position = new Vector2(0, -2), Size = new Vector2(460, 18), HorizontalAlignment = HorizontalAlignment.Center };
        _bossName.AddThemeFontSizeOverride("font_size", 14);
        _bossName.AddThemeColorOverride("font_outline_color", Colors.Black);
        _bossName.AddThemeConstantOverride("outline_size", 4);
        _boss.AddChild(_bossName);
        var frame = new StyleBoxFlat { BgColor = new Color(0f, 0f, 0f, 0.6f), BorderColor = new Color(1f, 0.85f, 0.5f) };
        frame.SetBorderWidthAll(1);
        var back = new Panel { Position = new Vector2(0, 17), Size = new Vector2(460, 14), MouseFilter = Control.MouseFilterEnum.Ignore };
        back.AddThemeStyleboxOverride("panel", frame);
        _boss.AddChild(back);
        _bossFill = new ColorRect { Position = new Vector2(2, 2), Size = new Vector2(456, 10), MouseFilter = Control.MouseFilterEnum.Ignore };
        back.AddChild(_bossFill);
        _bossGauge = new ColorRect { Position = new Vector2(2, 32), Size = new Vector2(456, 4), MouseFilter = Control.MouseFilterEnum.Ignore };
        _boss.AddChild(_bossGauge);
        _bossNote = new Label { Position = new Vector2(0, 35), Size = new Vector2(460, 16), HorizontalAlignment = HorizontalAlignment.Center };
        _bossNote.AddThemeFontSizeOverride("font_size", 11);
        _bossNote.AddThemeColorOverride("font_outline_color", Colors.Black);
        _bossNote.AddThemeConstantOverride("outline_size", 3);
        _boss.AddChild(_bossNote);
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

    // Förderband des Müllwagens (07.12.2026): oben mittig unter dem Auftrag, Teile laufen nach links in die Klappe.
    private Control? _band;
    private readonly ColorRect[] _bandItems = new ColorRect[6];
    private ColorRect _bandBin = null!;
    private ColorRect _bandTick = null!;
    private Label _bandText = null!;

    /// <summary>Teile auf dem Band (vorderstes zuerst), Farbe der offenen Tonne, Takt bis zum nächsten Fall.</summary>
    public void SetBand(bool visible, System.ReadOnlySpan<Color> items, Color bin, float progress, string text)
    {
        if (_band == null)
        {
            if (!visible) return;
            BuildBand();
        }
        _band!.Visible = visible;
        if (!visible) return;
        for (int i = 0; i < _bandItems.Length; i++)
        {
            _bandItems[i].Visible = i < items.Length;
            if (i < items.Length) _bandItems[i].Color = items[i];
        }
        _bandBin.Color = bin;
        _bandTick.Size = new Vector2(34f * Mathf.Clamp(progress, 0f, 1f), 3f);
        _bandText.Text = text;
    }

    /// <summary>Für Tests: sichtbar, Zahl der Teile.</summary>
    public (bool Visible, int Items) BandShown => _band == null || !_band.Visible ? (false, 0) : (true, System.Array.FindAll(_bandItems, r => r.Visible).Length);

    private void BuildBand()
    {
        _band = new Control { Position = new Vector2(330, 78), Size = new Vector2(300, 46), MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_band);
        var back = new StyleBoxFlat { BgColor = new Color(0f, 0f, 0f, 0.55f), BorderColor = new Color(0.6f, 0.6f, 0.55f) };
        back.SetBorderWidthAll(1);
        var belt = new Panel { Position = new Vector2(48, 6), Size = new Vector2(250, 26), MouseFilter = Control.MouseFilterEnum.Ignore };
        belt.AddThemeStyleboxOverride("panel", back);
        _band.AddChild(belt);
        for (int i = 0; i < _bandItems.Length; i++)
        {
            _bandItems[i] = new ColorRect { Position = new Vector2(4 + i * 41, 4), Size = new Vector2(34, 18), MouseFilter = Control.MouseFilterEnum.Ignore };
            belt.AddChild(_bandItems[i]);
        }
        // Offene Tonne links: hier fällt das vorderste Teil hinein.
        _bandBin = new ColorRect { Position = new Vector2(4, 0), Size = new Vector2(38, 38), MouseFilter = Control.MouseFilterEnum.Ignore };
        _band.AddChild(_bandBin);
        _bandTick = new ColorRect { Position = new Vector2(52, 34), Size = new Vector2(0, 3), Color = new Color(1f, 1f, 1f, 0.8f), MouseFilter = Control.MouseFilterEnum.Ignore };
        _band.AddChild(_bandTick);
        _bandText = MakeLabel(new Vector2(48, 36), 11);
        RemoveChild(_bandText);
        _bandText.Size = new Vector2(250, 14);
        _band.AddChild(_bandText);
    }

    /// <summary>Trinkgeld-Kette: Zahl springt bei jedem Glied, der Balken schmilzt von Rosa nach Grau.</summary>
    public void SetChain(int chain, float multiplier, float cooling01, int score, string goals)
    {
        if (chain > _shownChain) _chainPunch = 1f;
        _shownChain = chain;
        bool on = chain > 0;
        _chain.Text = on ? Loc.F("HUD_CHAIN", chain, multiplier.ToString("0.0")) : "";
        _meltBack.Visible = on;
        float f = Mathf.Clamp(cooling01, 0f, 1f);
        _meltFill.Size = new Vector2(198f * f, 6f);
        _meltFill.Color = new Color(0.55f, 0.55f, 0.6f).Lerp(new Color(1f, 0.6f, 0.75f), f);
        _score.Text = Loc.F("HUD_SCORE", score.ToString("N0"));
        Clips.StreamOverlay.Set("punkte", score.ToString("N0"));
        Clips.StreamOverlay.Set("kette", on ? _chain.Text : "");
        _goals.Text = goals;
    }

    public string ChainText => _chain.Text;
    public string GoalsText => _goals.Text;

    /// <summary>Funkspruch der Chefin, ein paar Sekunden sichtbar. Die Stimmung färbt den Text (Lob grün-gelb, Ärger rot).</summary>
    public void Radio(string text, double seconds, ZweiAmSteuer.Core.Run.ChefMood mood = ZweiAmSteuer.Core.Run.ChefMood.Neutral)
    {
        _radio.Text = text;
        _radioTime = seconds;
        _radio.Modulate = mood switch
        {
            ZweiAmSteuer.Core.Run.ChefMood.Pleased => new Color(0.85f, 1f, 0.55f),
            ZweiAmSteuer.Core.Run.ChefMood.Angry => new Color(1f, 0.5f, 0.4f),
            _ => new Color(1f, 0.75f, 0.45f),
        };
    }

    /// <summary>Bimmel-Zeile über dem Funk: bereit (pulsiert), spielt, oder Sekunden bis bereit.</summary>
    public void SetChime(string text, bool ready)
    {
        _chime.Text = text;
        _chimeReady = ready;
        if (!ready) _chime.Modulate = new Color(0.75f, 0.7f, 0.6f);
    }

    public string ChimeText => _chime.Text;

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

    /// <summary>Unten nur noch der Hinweis auf Pause und Hilfe plus Funktionstasten; die volle Steuerung steht auf der Hilfe-Seite (F1).</summary>
    public void RefreshHelp() => _help.Text = $"\n{Loc.T("HELP_SHORT")}\n{Loc.T("HELP_3")}";

    public void SetStatus(string text) => _status.Text = Clips.ClipSettings.Clean(text);

    public void SetTimer(string time, string stage, bool urgent)
    {
        _timer.Text = time;
        _timer.Modulate = urgent ? new Color(1f, 0.4f, 0.3f) : Colors.White;
        _stage.Text = stage;
        Clips.StreamOverlay.Set("zeit", time);
        Clips.StreamOverlay.Set("abschnitt", stage);
    }

    public void SetSpecial(string text) => _special.Text = text;
    /// <summary>Für Tests: Sondertext mit Sorte, Korb oder Gabe und dem nächsten Kunden.</summary>
    public string SpecialText => _special.Text;

    public void SetNet(string text) => _net.Text = Clips.ClipSettings.Clean(text);

    public string BannerText => _banner.Text;

    public void Flash(string text, double seconds = 1.5)
    {
        // Nach Rundenende bleibt der Endbildschirm stehen. Vorher überschrieben spätere Banner
        // (Level, Bestellung, Final-Sprint, F7) den Endtext, und nach ihrer Zeit war das Banner leer (Bot-Test 05.12.2026).
        if (EndShown) return;
        _banner.Text = Clips.ClipSettings.Clean(text);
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
        if (_chimeReady)
        {
            _chimePulse += delta;
            float b = 0.75f + 0.25f * Mathf.Sin((float)_chimePulse * 5f);
            _chime.Modulate = new Color(1f, 0.95f * b + 0.05f, 0.5f * b);
        }
        if (_chainPunch > 0f)
        {
            _chainPunch = Mathf.Max(0f, _chainPunch - (float)delta * 5f);
            _chain.Scale = Vector2.One * (1f + 0.35f * _chainPunch);
        }
        if (_radioTime > 0) { _radioTime -= delta; if (_radioTime <= 0) _radio.Text = ""; }
        if (_bannerTime > 0)
        {
            _bannerTime -= delta;
            if (_bannerTime <= 0) _banner.Text = "";
        }
    }
}
