using Godot;

namespace ZweiAmSteuer.UI;

/// <summary>Text-HUD für den Prototyp: Rollen, Tempo, Drift/Turbo, Dachsprung, Tastenhilfe.</summary>
public partial class PrototypeHud : CanvasLayer
{
    private Label _status = null!;
    private Label _help = null!;
    private Label _banner = null!;
    private double _bannerTime;

    public override void _Ready()
    {
        _status = MakeLabel(new Vector2(8, 6), 14);
        _help = MakeLabel(new Vector2(8, 470), 11);
        _banner = MakeLabel(new Vector2(0, 130), 24);
        _banner.HorizontalAlignment = HorizontalAlignment.Center;
        _banner.Size = new Vector2(960, 40);
        _banner.Modulate = new Color(1f, 0.9f, 0.3f);
        _help.Text =
            "Gamepad: L-Stick lenken · RT Gas · LT Bremse · A/LB Drift · B Tauschen · R-Stick zielen\n" +
            "Maus+Tastatur: WASD · Leertaste Drift · Tab Tauschen · Maus zielen\n" +
            "F1 Kamera schräg/steil · F2 Solo-Doppelsteuerung · F3 Fahrwerte neu laden · F4 Geräte tauschen · Rücktaste/Start Neustart";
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

    public void SetStatus(string text) => _status.Text = text;

    public void Flash(string text, double seconds = 1.5)
    {
        _banner.Text = text;
        _bannerTime = seconds;
    }

    public override void _Process(double delta)
    {
        if (_bannerTime > 0)
        {
            _bannerTime -= delta;
            if (_bannerTime <= 0) _banner.Text = "";
        }
    }
}
