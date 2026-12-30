using Godot;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.UI;

/// <summary>
/// HUD: Wagen-Tafel (Leben, Tank, XP, Gegner, Karten), Uhr, Sonderwaffe, Trinkgeld-Kette, Funk, Sonderkarte, Netz,
/// Tastenhilfe. Seit 10.12.2026 auf Tafeln mit Pixel-Symbolen (<see cref="HudStyle"/>, <see cref="PixelIcons"/>).
/// </summary>
public partial class PrototypeHud : CanvasLayer
{
    private VehicleGauges _gauges = null!;
    // Tafeln hinter den Texten (10.12.2026): passen sich der Textgröße an.
    private Panel _timerPlate = null!, _stagePlate = null!, _orderPlate = null!, _chargePlate = null!, _chainPlate = null!;
    private Panel _bannerPlate = null!, _goalsPlate = null!, _specialPlate = null!, _chimePlate = null!;
    private TextureRect _radioIcon = null!, _chimeIcon = null!, _chargeIcon = null!, _chainIcon = null!, _scoreIcon = null!;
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
    // Nur eine große Meldung in der Mitte (Gutachten 18.12.2026, Punkt 6): Vorrang Gefahr > Bestellung > Hinweis > Tipp.
    private readonly ZweiAmSteuer.Core.Run.CenterMessages _messages = new();
    private float _bannerY = 138f;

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
        // Tafeln zuerst, damit sie hinter den Texten liegen.
        _timerPlate = Plate(HudStyle.PlateBox());
        _stagePlate = Plate(HudStyle.PlateBox(HudStyle.Dim, border: 1, shadow: 2));
        _orderPlate = Plate(HudStyle.PlateBox(HudStyle.Orange, border: 1, shadow: 2));
        _chargePlate = Plate(HudStyle.PlateBox(HudStyle.Sky));
        _bannerPlate = Plate(BannerBox(MessagePriority.Info));
        _chainPlate = Plate(HudStyle.PlateBox(HudStyle.Pink));
        _goalsPlate = Plate(HudStyle.PlateBox(HudStyle.Dim, border: 1, shadow: 2));
        _specialPlate = Plate(HudStyle.PlateBox(HudStyle.Violet));
        _chimePlate = Plate(HudStyle.PlateBox(HudStyle.Gold, border: 1, shadow: 2));
        _gauges = new VehicleGauges { Position = new Vector2(6, 6) };
        AddChild(_gauges);
        _clock = Icon("clock", 2, new Vector2(0, 7));
        _help = MakeLabel(new Vector2(8, 482), 10);
        _banner = MakeLabel(new Vector2(0, 130), 22);
        _banner.HorizontalAlignment = HorizontalAlignment.Center;
        _banner.Size = new Vector2(900, 80);
        _banner.Position = new Vector2(30, 138);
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
        _chimeIcon = Icon("bell", 1, new Vector2(10, 283));
        _chime = MakeLabel(new Vector2(26, 280), 13);
        _chime.Size = new Vector2(402, 18);
        _radioIcon = Icon("radio", 1, new Vector2(10, 302));
        _radio = MakeLabel(new Vector2(26, 298), 13);
        // Sebastian 10.12.2026: Funk ohne Tafel, damit Gegner dahinter sichtbar bleiben; dicker dunkler Rand für Kontrast.
        _radio.AddThemeConstantOverride("outline_size", 5);
        _radio.AddThemeColorOverride("font_outline_color", HudStyle.Ink);
        _radio.Size = new Vector2(388, 80); // Funk: unverkleinert und ohne Glätten, damit die Schrift scharf bleibt
        _radio.AutowrapMode = TextServer.AutowrapMode.WordSmart;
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
        _chargeIcon = Icon("snow", 2, new Vector2(750, 46));
        _chargeBack = new Panel { Position = new Vector2(778, 66), Size = new Vector2(174, 10), MouseFilter = Control.MouseFilterEnum.Ignore };
        _chargeBack.AddThemeStyleboxOverride("panel", back);
        AddChild(_chargeBack);
        _chargeFill = new ColorRect { Position = new Vector2(1, 1), Size = new Vector2(0, 8), Color = new Color(0.55f, 0.85f, 1f), MouseFilter = Control.MouseFilterEnum.Ignore };
        _chargeBack.AddChild(_chargeFill);
        SetSpecialCharge(false, 0f, "");

        _chainIcon = Icon("coin", 2, new Vector2(750, 86));
        _chain = MakeLabel(new Vector2(700, 80), 24);
        _chain.HorizontalAlignment = HorizontalAlignment.Right;
        _chain.Size = new Vector2(252, 30);
        _chain.PivotOffset = new Vector2(220, 15);
        _chain.Modulate = new Color(1f, 0.55f, 0.75f);
        var meltBack = new StyleBoxFlat { BgColor = new Color(0f, 0f, 0f, 0.55f), BorderColor = new Color(1f, 0.75f, 0.85f) };
        meltBack.SetBorderWidthAll(1);
        _meltBack = new Panel { Position = new Vector2(778, 112), Size = new Vector2(174, 8), MouseFilter = Control.MouseFilterEnum.Ignore };
        _meltBack.AddThemeStyleboxOverride("panel", meltBack);
        AddChild(_meltBack);
        _meltFill = new ColorRect { Position = new Vector2(1, 1), Size = new Vector2(0, 6), Color = new Color(1f, 0.6f, 0.75f), MouseFilter = Control.MouseFilterEnum.Ignore };
        _meltBack.AddChild(_meltFill);
        _scoreIcon = Icon("trophy", 1, new Vector2(0, 126));
        _score = MakeLabel(new Vector2(700, 126), 12);
        _score.HorizontalAlignment = HorizontalAlignment.Right;
        _score.Size = new Vector2(252, 18);
        _goals = MakeLabel(new Vector2(612, 148), 11);
        _goals.HorizontalAlignment = HorizontalAlignment.Right;
        _goals.Size = new Vector2(340, 60);
        _goals.Modulate = new Color(1f, 0.85f, 0.6f);
        SetChain(0, 1f, 0f, 0, "");

        // Einsteiger-Tipp (Tutorial-Runde 10.12.2026): unter Uhr und Auftrag, mit dunklem Kasten, damit er über der
        // bunten Arena lesbar bleibt. Unter der Auftragszeile (y 56), zwischen Statuszeilen links und Ladebalken rechts.
        // Seit 10.12.2026 im Tafel-Stil des HUD: hellblauer Pixelrand, Stern-Symbol links.
        var hintStyle = HudStyle.PlateBox(HudStyle.Sky, new Color(0.06f, 0.09f, 0.2f, 0.9f));
        hintStyle.SetContentMarginAll(6);
        _hintBox = new PanelContainer { Position = new Vector2(338, 76), Size = new Vector2(408, 10), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _hintBox.AddThemeStyleboxOverride("panel", hintStyle);
        AddChild(_hintBox);
        var hintRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        hintRow.AddThemeConstantOverride("separation", 6);
        _hintBox.AddChild(hintRow);
        var hintIcon = PixelIcons.Rect("star", 2, Vector2.Zero);
        hintIcon.CustomMinimumSize = new Vector2(24, 24);
        hintIcon.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        hintRow.AddChild(hintIcon);
        _hint = new Label { CustomMinimumSize = new Vector2(366, 0), AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center };
        _hint.AddThemeFontSizeOverride("font_size", 13);
        _hint.AddThemeColorOverride("font_color", new Color(0.88f, 0.97f, 1f));
        _hint.AddThemeColorOverride("font_outline_color", HudStyle.Ink);
        _hint.AddThemeConstantOverride("outline_size", 3);
        hintRow.AddChild(_hint);
        // Sebastian 10.12.2026: Anzeigen wirkten zu groß. Gruppen um ihre Bildschirmecke bzw. -kante verkleinern;
        // innen bleiben alle Maße gleich (Tafeln, Texte und Symbole skalieren zusammen).
        _gauges.Scale = Vector2.One * GaugeScale;
        _gauges.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
        _hintBox.PivotOffset = new Vector2(204, 0);
        _hintBox.Scale = Vector2.One * SideScale;
        _hintBox.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
        Group(new Vector2(480, 2), TopScale, _timerPlate, _stagePlate, _orderPlate, _clock, _timer, _stage, _order);
        Group(new Vector2(956, 4), SideScale, _chargePlate, _chainPlate, _goalsPlate, _chargeIcon, _chainIcon, _scoreIcon,
            _chargeBack, _meltBack, _charge, _chain, _score, _goals, _net);
        Group(new Vector2(6, 280), SideScale, _chimePlate, _chimeIcon, _chime);
        Group(new Vector2(480, 478), SideScale, _specialPlate, _special);
        _flavors = new FlavorPicker();
        AddChild(_flavors);
        _flavors.Position = new Vector2(480 - _flavors.Size.X / 2f, 478 - _flavors.Size.Y);
        Group(new Vector2(480, 138), TopScale, _bannerPlate, _banner);
        BuildRoleCard();
        _messages.Changed += ShowMessage;
        RefreshHelp();
    }

    /// <summary>Verkleinerung je Bereich (1 = Originalgröße der Tafeln).</summary>
    public const float GaugeScale = 0.8f, TopScale = 0.82f, SideScale = 0.85f;

    /// <summary>Knoten in eine Gruppe hängen, die um <paramref name="pivot"/> verkleinert wird (Reihenfolge = Zeichenreihenfolge).</summary>
    private void Group(Vector2 pivot, float scale, params CanvasItem[] nodes)
    {
        // Verkleinerte Schrift linear filtern, sonst zerbröseln die Buchstaben (Projekt-Standard ist „Nearest“);
        // die Pixel-Symbole setzen „Nearest“ selbst und bleiben scharf.
        var g = new Control { Size = new Vector2(960, 540), PivotOffset = pivot, Scale = Vector2.One * scale, MouseFilter = Control.MouseFilterEnum.Ignore, TextureFilter = CanvasItem.TextureFilterEnum.Linear };
        AddChild(g);
        foreach (var n in nodes)
        {
            RemoveChild(n);
            g.AddChild(n);
        }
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
        // Nur eine große Meldung in der Mitte: Steht eine, wartet der Tipp (ShiftHints hält seine Zeit an).
        _hintBox.Visible = on && !EndShown && !MessageShowing;
        // Unter Förderband und Boss-Tafel rücken, damit nichts übereinanderliegt.
        float y = 76f;
        if (_band is { Visible: true }) y = 128f;
        if (_boss is { Visible: true }) y = _boss.Position.Y + BossPlateHeight * TopScale + 4f;
        _hintBox.Position = new Vector2(338, y);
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
        // Direkt unter der Uhr; eine laufende Bestellung oder das Förderband schiebt die Tafel darunter.
        _boss.Position = new Vector2(480f - _boss.Size.X / 2f, belowBand ? 130f : _order.Text.Length > 0 ? 68f : 45f);
        _bossName.Text = name;
        _bossName.Modulate = enraged ? new Color(1f, 0.45f, 0.35f) : new Color(1f, 0.9f, 0.6f);
        _bossFill.Size = new Vector2((BossBar - 4f) * Mathf.Clamp(hp01, 0f, 1f), 12f);
        _bossFill.Color = enraged ? new Color(1f, 0.2f + 0.15f * Mathf.Sin((float)_pulse * 8f), 0.15f) : new Color(0.95f, 0.3f, 0.25f);
        _bossGauge.Visible = gauge >= 0f;
        _bossGauge.Size = new Vector2((BossBar - 4f) * Mathf.Clamp(gauge, 0f, 1f), 4f);
        _bossGauge.Color = gaugeColor;
        _bossNote.Text = note;
    }

    /// <summary>Für Tests: Name im Boss-Balken, leer wenn keiner zu sehen ist.</summary>
    public string BossBarText => _boss is { Visible: true } ? _bossName.Text : "";

    private const float BossBar = 320f, BossPlateHeight = 43f;

    private void BuildBoss()
    {
        // Gestaltet 10.12.2026: eine Tafel mit Totenkopf, Name, Balken mit Glanzkante, Zweitbalken und Hinweis.
        // Schmaler und flacher seit 30.12.2026 (der Hinweis steht im Balken), damit der Boss selbst zu sehen ist.
        _boss = new Control { Size = new Vector2(BossBar + 40, BossPlateHeight), MouseFilter = Control.MouseFilterEnum.Ignore };
        _boss.PivotOffset = new Vector2(_boss.Size.X / 2f, 0f);
        _boss.Scale = Vector2.One * TopScale;
        _boss.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
        AddChild(_boss);
        HudStyle.Panel(_boss, new Vector2(0, -4), new Vector2(BossBar + 40, BossPlateHeight), HudStyle.PlateBox(HudStyle.Red, shadow: 3));
        _boss.AddChild(PixelIcons.Rect("skull", 2, new Vector2(6, 5)));
        _bossName = new Label { Position = new Vector2(34, -3), Size = new Vector2(BossBar, 18), HorizontalAlignment = HorizontalAlignment.Center };
        _bossName.AddThemeFontSizeOverride("font_size", 14);
        _bossName.AddThemeColorOverride("font_outline_color", HudStyle.Ink);
        _bossName.AddThemeConstantOverride("outline_size", 4);
        _boss.AddChild(_bossName);
        var frame = new StyleBoxFlat { BgColor = new Color(0.05f, 0.02f, 0.05f, 0.9f), BorderColor = HudStyle.Ink, AntiAliasing = false };
        frame.SetBorderWidthAll(2);
        var back = new Panel { Position = new Vector2(34, 15), Size = new Vector2(BossBar, 16), MouseFilter = Control.MouseFilterEnum.Ignore };
        back.AddThemeStyleboxOverride("panel", frame);
        _boss.AddChild(back);
        _bossFill = new ColorRect { Position = new Vector2(2, 2), Size = new Vector2(BossBar - 4, 12), MouseFilter = Control.MouseFilterEnum.Ignore };
        back.AddChild(_bossFill);
        back.AddChild(new ColorRect { Position = new Vector2(2, 2), Size = new Vector2(BossBar - 4, 3), Color = new Color(1f, 1f, 1f, 0.25f), MouseFilter = Control.MouseFilterEnum.Ignore });
        _bossGauge = new ColorRect { Position = new Vector2(36, 32), Size = new Vector2(BossBar - 4, 4), MouseFilter = Control.MouseFilterEnum.Ignore };
        _boss.AddChild(_bossGauge);
        _bossNote = new Label { Position = new Vector2(34, 15), Size = new Vector2(BossBar, 16), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        _bossNote.AddThemeFontSizeOverride("font_size", 11);
        _bossNote.AddThemeColorOverride("font_outline_color", HudStyle.Ink);
        _bossNote.AddThemeConstantOverride("outline_size", 5);
        _boss.AddChild(_bossNote);
    }

    /// <summary>Ladebalken der eingebauten Sonderwaffe. Voll: Balken und Text pulsieren.</summary>
    public void SetSpecialCharge(bool visible, float charge, string text, string icon = "snow")
    {
        _charge.Visible = _chargeBack.Visible = _chargePlate.Visible = _chargeIcon.Visible = visible;
        if (visible && _chargeIcon.Texture != PixelIcons.Get(icon)) _chargeIcon.Texture = PixelIcons.Get(icon);
        if (!visible) return;
        _charge.Text = text;
        _chargeReady = charge >= 1f;
        _chargeFill.Size = new Vector2(172f * Mathf.Clamp(charge, 0f, 1f), 8f);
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
        _meltBack.Visible = _chainPlate.Visible = _chainIcon.Visible = on;
        float f = Mathf.Clamp(cooling01, 0f, 1f);
        _meltFill.Size = new Vector2(172f * f, 6f);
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
        // Helle Schrift mit reinem dunklem Rand (nicht Modulate, das würde den Rand mitfärben).
        _radio.AddThemeColorOverride("font_color", mood switch
        {
            ZweiAmSteuer.Core.Run.ChefMood.Pleased => new Color(0.82f, 1f, 0.6f),
            ZweiAmSteuer.Core.Run.ChefMood.Angry => new Color(1f, 0.62f, 0.55f),
            _ => new Color(1f, 0.9f, 0.62f),
        });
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

    private Panel Plate(StyleBox style)
    {
        var p = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        p.AddThemeStyleboxOverride("panel", style);
        AddChild(p);
        return p;
    }

    private TextureRect Icon(string name, int scale, Vector2 pos)
    {
        var r = PixelIcons.Rect(name, scale, pos);
        AddChild(r);
        return r;
    }

    private TextureRect _clock = null!;

    /// <summary>Wagen-Tafel oben links: Leben, Tank, XP, Erledigt, Gegner, Tempo, Dachsprung, Sitzplätze.</summary>
    public void SetGauges(in GaugeData data) => _gauges.Set(data);

    /// <summary>Genommene Karten als Mini-Karten unter der Wagen-Tafel.</summary>
    public void SetCards(System.Collections.Generic.IReadOnlyList<TakenCard> cards) => _gauges.SetCards(cards);

    /// <summary>Technik-Zeile (nur Entwickler-Builds), leer = aus.</summary>
    public void SetTech(string text) => _gauges.SetTech(text);

    /// <summary>Für Tests: die Wagen-Tafel.</summary>
    public VehicleGauges Gauges => _gauges;

    /// <summary>Wo der Text eines Labels tatsächlich steht (nach Ausrichtung und Umbruch).</summary>
    private static Rect2 TextRect(Label l)
    {
        var font = l.GetThemeFont("font");
        int size = l.GetThemeFontSize("font_size");
        bool wrap = l.AutowrapMode != TextServer.AutowrapMode.Off;
        // Breite: längste Zeile; Höhe: so, wie das Label die Zeilen setzt (Zeilenhöhe × Zeilen), dazu der Umriss.
        float outline = l.GetThemeConstant("outline_size");
        float w = 0f;
        if (wrap)
            w = font.GetMultilineStringSize(l.Text, HorizontalAlignment.Left, l.Size.X, size, -1, TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.WordBound).X;
        else
            foreach (var line in l.Text.Split('\n')) w = Mathf.Max(w, font.GetStringSize(line, HorizontalAlignment.Left, -1, size).X);
        int lines = Mathf.Max(1, l.GetLineCount());
        float h = lines * l.GetLineHeight() + (lines - 1) * l.GetThemeConstant("line_spacing");
        w = Mathf.Min(w + outline, l.Size.X);
        float x = l.HorizontalAlignment switch
        {
            HorizontalAlignment.Center => l.Position.X + (l.Size.X - w) / 2f,
            HorizontalAlignment.Right => l.Position.X + l.Size.X - w,
            _ => l.Position.X,
        };
        float y = l.VerticalAlignment switch
        {
            VerticalAlignment.Center => l.Position.Y + (l.Size.Y - h) / 2f,
            VerticalAlignment.Bottom => l.Position.Y + l.Size.Y - h,
            _ => l.Position.Y,
        };
        return new Rect2(x, y, w, h);
    }

    private readonly System.Collections.Generic.Dictionary<Label, string> _fitted = new();

    /// <summary>Tafel um den Text legen (und ein Symbol links davor). Leerer oder unsichtbarer Text: Tafel weg.</summary>
    private void FitPlate(Panel plate, Label l, TextureRect? icon = null, float padX = 7f, float padY = 2f)
    {
        bool on = l.Visible && l.Text.Length > 0;
        plate.Visible = on;
        if (icon != null) icon.Visible = on;
        if (!on) { _fitted.Remove(l); return; }
        string key = l.Text + l.Size;
        if (_fitted.TryGetValue(l, out var last) && last == key) return;
        _fitted[l] = key;
        var r = TextRect(l);
        float iconW = icon == null ? 0f : icon.Size.X + 5f;
        if (icon != null) icon.Position = new Vector2(r.Position.X - iconW, r.Position.Y + (r.Size.Y - icon.Size.Y) / 2f);
        plate.Position = new Vector2(r.Position.X - padX - iconW, r.Position.Y - padY);
        plate.Size = new Vector2(r.Size.X + 2f * padX + iconW, r.Size.Y + 2f * padY);
    }

    /// <summary>Tafeln an die aktuellen Texte anpassen (einmal je Bild, misst nur bei geänderten Texten neu).</summary>
    private void SyncPlates()
    {
        FitPlate(_timerPlate, _timer, _clock, 10f, 0f);
        FitPlate(_bannerPlate, _banner, null, 14f, 4f);
        FitPlate(_stagePlate, _stage, null, 8f, 0f);
        FitPlate(_orderPlate, _order, null, 8f, 1f);
        _radioIcon.Visible = _radio.Text.Length > 0;
        FitPlate(_chimePlate, _chime, _chimeIcon, 6f, 1f);
        FitPlate(_specialPlate, _special, null, 10f, 4f);
        FitPlate(_goalsPlate, _goals, null, 6f, 2f);
        _scoreIcon.Visible = _score.Text.Length > 0;
        if (_scoreIcon.Visible) _scoreIcon.Position = new Vector2(TextRect(_score).Position.X - 16f, _score.Position.Y + 3f);
        // Sonderwaffe und Kette: feste Tafeln rechts (Text, Balken und Symbol).
        _chargePlate.Position = new Vector2(744, 42);
        _chargePlate.Size = new Vector2(212, 40);
        _chargeIcon.Position = new Vector2(750, 50);
        _chainPlate.Position = new Vector2(744, 82);
        _chainPlate.Size = new Vector2(212, 42);
        _chainIcon.Position = new Vector2(750, 90);
    }

    private const int BannerFont = 22, BannerFontBoss = 18;
    /// <summary>Unterkante der Meldung während eines Bosskampfs: knapp über der Sortenwahl.</summary>
    private const float BossBannerBottom = 426f;
    private bool _bannerLow;

    /// <summary>
    /// Während eines Bosskampfs steht die Meldung unter der Bildmitte, kleiner und zwischen Funk und Minikarte
    /// (30.12.2026): Oben verdeckte sie den Boss. Sonst bleibt sie im oberen Drittel.
    /// </summary>
    private void PlaceBanner()
    {
        if (EndShown) return;
        bool low = _boss is { Visible: true };
        if (low != _bannerLow) SetBannerLow(low);
        float screenY = 138f;
        if (low)
        {
            float height = _roleCard.Visible ? _roleCard.Size.Y : _banner.GetLineCount() * _banner.GetLineHeight() + 8f;
            screenY = BossBannerBottom - height * TopScale;
        }
        // Das Banner hängt in einer um (480, 138) verkleinerten Gruppe: Bildschirm-Y in Gruppen-Y umrechnen.
        float y = 138f + (screenY - 138f) / TopScale;
        if (Mathf.IsEqualApprox(y, _bannerY)) return;
        _bannerY = y;
        _banner.Position = new Vector2(480f - _banner.Size.X / 2f, y);
        _roleCard.Position = new Vector2(480f - RoleCardW / 2f, y);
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
    /// <summary>Tastenzeile unten zeigen (im Zombiemeister liegt dort der Katalog).</summary>
    public bool HelpShown { set => _help.Visible = value; }

    public void RefreshHelp() => _help.Text = $"\n{Loc.T("HELP_SHORT")}\n{Loc.T("HELP_3")}";

    public void SetTimer(string time, string stage, bool urgent)
    {
        _timer.Text = time;
        _timer.Modulate = urgent ? new Color(1f, 0.4f, 0.3f) : Colors.White;
        _stage.Text = stage;
        Clips.StreamOverlay.Set("zeit", time);
        Clips.StreamOverlay.Set("abschnitt", stage);
    }

    public void SetSpecial(string text) => _special.Text = text;

    private FlavorPicker _flavors = null!;

    /// <summary>Sortenwahl als drei Kugeln (Eiswagen, Limousine). Der Sondertext rückt dann darüber.</summary>
    public void SetFlavors(bool visible, ZweiAmSteuer.Core.Combat.IceFlavor active, ZweiAmSteuer.Core.Combat.IceFlavor ordered)
    {
        _flavors.Set(visible && !EndShown, active, ordered);
        _special.Position = new Vector2(0, _flavors.Visible ? 278 - _flavors.Size.Y - 4 : 278);
    }

    /// <summary>Für Tests: die Sortenwahl.</summary>
    public FlavorPicker Flavors => _flavors;
    /// <summary>Für Tests: Sondertext mit Sorte, Korb oder Gabe und dem nächsten Kunden.</summary>
    public string SpecialText => _special.Text;

    public void SetNet(string text) => _net.Text = Clips.ClipSettings.Clean(text);

    /// <summary>Text in der Mitte: Endbildschirm, sonst die laufende Meldung (bei der Rollenkarte deren Kurzfassung).</summary>
    public string BannerText => EndShown ? _banner.Text : _messages.Text;

    /// <summary>Rang der Meldung, die gerade in der Mitte steht (für Tests).</summary>
    public MessagePriority? BannerPriority => _messages.Current?.Priority;

    /// <summary>In der Mitte steht eine große Meldung (Einsteiger-Tipps warten so lange).</summary>
    public bool MessageShowing => _messages.Current != null;

    /// <summary>Für Tests: Meldungen, die auf eine freie Mitte warten.</summary>
    public int MessagesWaiting => _messages.WaitingCount;

    /// <summary>
    /// Große Meldung in der Mitte. Es steht immer nur eine: Gleich- oder höherrangige ersetzen die laufende, niedrigere
    /// warten (<see cref="CenterMessages"/>). Leerer Text räumt die Mitte.
    /// </summary>
    public void Flash(string text, double seconds = 1.5, MessagePriority priority = MessagePriority.Info)
    {
        // Nach Rundenende bleibt der Endbildschirm stehen. Vorher überschrieben spätere Banner
        // (Level, Bestellung, Final-Sprint, F7) den Endtext, und nach ihrer Zeit war das Banner leer (Bot-Test 05.12.2026).
        if (EndShown) return;
        if (text.Length == 0) { _messages.Clear(); return; }
        _messages.Post(Clips.ClipSettings.Clean(text), (float)seconds, priority);
    }

    /// <summary>Meldung zurückziehen, wenn sie sich erledigt hat (die nächste wartende rückt nach).</summary>
    public void Withdraw(string text) => _messages.Withdraw(Clips.ClipSettings.Clean(text));

    private void SetBannerLow(bool low)
    {
        _bannerLow = low;
        _banner.AddThemeFontSizeOverride("font_size", low ? BannerFontBoss : BannerFont);
        _banner.Size = new Vector2(low ? 710f : 900f, 80f);
        _bannerY = float.NaN; // Lage neu setzen
    }

    /// <summary>Für Tests: Fläche von Boss-Tafel und großer Meldung auf dem Bildschirm (960 × 540).</summary>
    public (Rect2 Boss, Rect2 Message) BossAndMessageRects =>
        (_boss is { Visible: true } ? _boss.GetGlobalRect() : default, _bannerPlate.Visible ? _bannerPlate.GetGlobalRect() : default);

    private void ShowMessage(CenterMessage? msg)
    {
        if (EndShown) return;
        bool card = msg is { Card: RoleCardId };
        _roleCard.Visible = card;
        if (card) _roleCardPop = 1f;
        _banner.Text = card ? "" : msg?.Text ?? "";
        if (msg is not { } m || card) return;
        _banner.Modulate = BannerColor(m.Priority);
        _bannerPlate.AddThemeStyleboxOverride("panel", BannerBox(m.Priority));
    }

    // Rollenkarte nach dem Dachsprung (Gutachten 18.12.2026, Punkt 20): wer fährt, wer schießt, in Spielerfarben,
    // darunter die Tasten der neuen Aufgabe. Belegt die eine große Meldung in der Mitte (Rang Gefahr, kurz).
    private const int RoleCardId = 1;
    /// <summary>So lange steht die Rollenkarte.</summary>
    public const float RoleCardSeconds = 1.8f;
    private const float RoleCardW = 460f, RoleRowH = 28f;
    private Control _roleCard = null!;
    private readonly (TextureRect Icon, Label Name, Label Keys)[] _roleRows = new (TextureRect, Label, Label)[2];
    private float _roleCardPop;

    /// <summary>Eine Zeile der Rollenkarte: Spieler, Rolle, Name („Spieler 2 fährt“ / „Du fährst jetzt“), Tasten oder leer.</summary>
    public readonly record struct RoleLine(int Peer, bool Drives, string Name, string Keys);

    private void BuildRoleCard()
    {
        _roleCard = new Control { Size = new Vector2(RoleCardW, 2 * RoleRowH + 8f), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _roleCard.PivotOffset = _roleCard.Size / 2f;
        _roleCard.Position = new Vector2(480f - RoleCardW / 2f, _bannerY);
        HudStyle.Panel(_roleCard, Vector2.Zero, _roleCard.Size, BannerBox(MessagePriority.Order));
        for (int i = 0; i < 2; i++)
        {
            // Eine Zeile je Rolle, flach gehalten, damit die Karte den Wagen in der Bildmitte nicht verdeckt.
            float y = 4f + i * RoleRowH;
            var icon = PixelIcons.Rect(i == 0 ? "wheel" : "crosshair", 2, new Vector2(10, y + 2));
            _roleCard.AddChild(icon);
            var name = HudStyle.Label(_roleCard, new Vector2(42, y), new Vector2(170, RoleRowH), 17, Colors.White, HorizontalAlignment.Left, 5);
            var keys = HudStyle.Label(_roleCard, new Vector2(214, y + 1), new Vector2(RoleCardW - 222, RoleRowH), 11, HudStyle.Cream, HorizontalAlignment.Right, 3);
            name.TextOverrunBehavior = keys.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            _roleRows[i] = (icon, name, keys);
        }
        // In dieselbe verkleinerte Gruppe wie das Banner, damit beide gleich groß wirken.
        _banner.GetParent().AddChild(_roleCard);
    }

    /// <summary>Rollenkarte zeigen: oben der Fahrer, unten der Schütze, jeweils in der Farbe des Spielers.</summary>
    public void ShowRoles(RoleLine driver, RoleLine gunner)
    {
        if (EndShown) return;
        int k = 0;
        foreach (var line in new[] { driver, gunner })
        {
            var row = _roleRows[k++];
            row.Icon.Texture = PixelIcons.Get(line.Drives ? "wheel" : "crosshair");
            row.Name.Text = line.Name;
            row.Name.AddThemeColorOverride("font_color", line.Peer == 2 ? HudStyle.P2 : HudStyle.P1);
            row.Keys.Text = line.Keys;
        }
        _messages.Post($"{driver.Name} · {gunner.Name}", RoleCardSeconds, MessagePriority.Danger, RoleCardId);
    }

    /// <summary>Für Tests: die Rollenkarte steht und zeigt diese Namen (Fahrer zuerst).</summary>
    public (bool Visible, string Driver, string Gunner) RoleCard => (_roleCard.Visible, _roleRows[0].Name.Text, _roleRows[1].Name.Text);

    /// <summary>Farbe je Rang: Gefahr rot, Bestellung gold, Hinweis creme, Tipp hellblau, System weiß.</summary>
    public static Color BannerColor(MessagePriority p) => p switch
    {
        MessagePriority.Danger => new Color(1f, 0.55f, 0.45f),
        MessagePriority.Order => new Color(1f, 0.9f, 0.3f),
        MessagePriority.Tip => new Color(0.75f, 0.92f, 1f),
        MessagePriority.System => Colors.White,
        _ => new Color(1f, 0.95f, 0.7f),
    };

    private static readonly System.Collections.Generic.Dictionary<MessagePriority, StyleBox> BannerBoxes = new();

    private static StyleBox BannerBox(MessagePriority p)
    {
        if (BannerBoxes.TryGetValue(p, out var box)) return box;
        var border = p switch
        {
            MessagePriority.Danger => HudStyle.Red,
            MessagePriority.Tip => HudStyle.Sky,
            MessagePriority.System => HudStyle.Dim,
            _ => HudStyle.Gold,
        };
        return BannerBoxes[p] = HudStyle.PlateBox(border, new Color(0.11f, 0.08f, 0.17f, 0.86f));
    }

    /// <summary>True, sobald der Endbildschirm steht. Danach ändern Flash-Aufrufe das Banner nicht mehr.</summary>
    public bool EndShown { get; private set; }

    /// <summary>Endbildschirm (Feierabend oder Wrack) mit Statistik. Bleibt bis zum Neustart (Szene lädt neu) stehen.</summary>
    public void ShowEnd(string text)
    {
        _messages.Clear();
        _roleCard.Visible = false;
        EndShown = true;
        _banner.Text = text;
        _banner.Modulate = BannerColor(MessagePriority.Order);
        _bannerPlate.AddThemeStyleboxOverride("panel", BannerBox(MessagePriority.Info));
        SetBannerLow(false);
        _banner.Position = new Vector2(30, 138);
    }

    public override void _Process(double delta)
    {
        SyncPlates();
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
        _messages.Tick((float)delta);
        PlaceBanner();
        if (_roleCardPop > 0f)
        {
            _roleCardPop = Mathf.Max(0f, _roleCardPop - (float)delta * 5f);
            _roleCard.Scale = Vector2.One * (1f + 0.2f * _roleCardPop);
        }
    }
}
