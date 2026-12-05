using System;
using System.Collections.Generic;
using Godot;

namespace ZweiAmSteuer.UI;

/// <summary>
/// Kleines Hauptmenü (Review-Paket C-06): Spielen, Solo, online hosten oder beitreten, Sprache, Retro-Look, Beenden.
/// Bedienbar mit Maus, Tastatur (Pfeile, Enter) und Gamepad (Steuerkreuz oder linker Stick, A). Das Menü entscheidet
/// nichts selbst, es meldet die Wahl über <see cref="Chosen"/>; <c>Main</c> führt sie aus.
/// </summary>
public partial class MainMenu : CanvasLayer
{
    public const string Play = "play";
    public const string Solo = "solo";
    public const string HostSteam = "host_steam";
    public const string HostLan = "host_lan";
    public const string JoinLan = "join_lan";
    public const string Language = "language";
    public const string Retro = "retro";
    public const string Quit = "quit";

    private static readonly string[] Order = { Play, Solo, HostSteam, HostLan, JoinLan, Language, Retro, Quit };

    private readonly Dictionary<string, Button> _buttons = new();
    private Label _title = null!;
    private Label _subtitle = null!;
    private Label _devices = null!;

    /// <summary>Gewählter Eintrag (Konstanten oben).</summary>
    public event Action<string>? Chosen;

    /// <summary>Liefert den Text für Schalter mit Zustand (Solo an/aus, Sprache, Retro-Look an/aus).</summary>
    public Func<string, string>? StateText { get; set; }

    /// <summary>Zeile unter dem Menü: welches Gerät welcher Spieler hat.</summary>
    public Func<string>? DeviceText { get; set; }

    public IReadOnlyDictionary<string, Button> Buttons => _buttons;

    public override void _Ready()
    {
        Layer = 10;
        var dim = new ColorRect { Color = new Color(0.10f, 0.08f, 0.14f, 0.82f) };
        dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(dim);

        var box = new VBoxContainer();
        box.SetAnchorsPreset(Control.LayoutPreset.Center);
        box.GrowHorizontal = Control.GrowDirection.Both;
        box.GrowVertical = Control.GrowDirection.Both;
        box.CustomMinimumSize = new Vector2(360, 0);
        box.AddThemeConstantOverride("separation", 6);
        AddChild(box);

        _title = MakeLabel(34, new Color(1f, 0.62f, 0.72f));
        box.AddChild(_title);
        _subtitle = MakeLabel(13, new Color(1f, 0.98f, 0.94f));
        box.AddChild(_subtitle);
        box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 10) });

        foreach (string id in Order)
        {
            var b = new Button { Name = id, FocusMode = Control.FocusModeEnum.All };
            b.AddThemeFontSizeOverride("font_size", 16);
            b.Pressed += () => Chosen?.Invoke(id);
            box.AddChild(b);
            _buttons[id] = b;
        }

        box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
        _devices = MakeLabel(11, new Color(0.72f, 0.88f, 0.48f));
        box.AddChild(_devices);

        Refresh();
        _buttons[Play].GrabFocus();
    }

    /// <summary>Texte neu setzen (nach Sprachwechsel oder Zustandsänderung).</summary>
    public void Refresh()
    {
        _title.Text = Loc.T("MENU_TITLE");
        _subtitle.Text = Loc.T("MENU_SUBTITLE");
        foreach (var (id, b) in _buttons)
            b.Text = StateText?.Invoke(id) ?? Loc.T("MENU_" + id.ToUpperInvariant());
        _devices.Text = DeviceText?.Invoke() ?? "";
    }

    /// <summary>Der Eintrag mit dem Fokus (für Tests).</summary>
    public string? Focused
    {
        get
        {
            foreach (var (id, b) in _buttons)
                if (b.HasFocus()) return id;
            return null;
        }
    }

    private static Label MakeLabel(int size, Color color)
    {
        var l = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        l.AddThemeColorOverride("font_outline_color", new Color(0.10f, 0.08f, 0.14f));
        l.AddThemeConstantOverride("outline_size", 4);
        return l;
    }
}
