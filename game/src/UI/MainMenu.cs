using System;
using System.Collections.Generic;
using Godot;

namespace ZweiAmSteuer.UI;

/// <summary>
/// Kleines Hauptmenü (Review-Paket C-06). Erste Seite wählt die Spielart (Einzelspieler, zu zweit an einem Rechner,
/// online zu zweit), dazu Biom (Strandpromenade oder Campingplatz), Sprache, Retro-Look, Musik- und Effekt-Lautstärke (Enter weiter im Kreis, Links/Rechts
/// in 10er-Schritten) und Beenden. „Online“ öffnet eine zweite Seite (Steam hosten,
/// LAN hosten, LAN beitreten, zurück). Bedienbar mit Maus, Tastatur (Pfeile, Enter, Esc) und Gamepad
/// (Steuerkreuz oder linker Stick, A, B). Das Menü entscheidet nichts selbst, es meldet die Wahl über
/// <see cref="Chosen"/>; <c>Main</c> führt sie aus. Der Rennmodus (GDD 12.2) hat einen eigenen Eintrag; weitere Spielarten
/// (Zombiemeister, Duell) kommen ebenso auf die erste Seite.
/// </summary>
public partial class MainMenu : CanvasLayer
{
    public const string Single = "single";
    public const string Couch = "couch";
    public const string Online = "online";
    public const string Race = "race";
    public const string HostSteam = "host_steam";
    public const string HostLan = "host_lan";
    public const string JoinLan = "join_lan";
    public const string Back = "back";
    public const string Biome = "biome";
    public const string Language = "language";
    public const string Retro = "retro";
    public const string Music = "music";
    public const string Sfx = "sfx";
    public const string Quit = "quit";

    private static readonly string[] MainPage = { Single, Couch, Online, Race, Biome, Language, Retro, Music, Sfx, Quit };
    private static readonly string[] OnlinePage = { HostSteam, HostLan, JoinLan, Back };

    private readonly Dictionary<string, Button> _buttons = new();
    private VBoxContainer _list = null!;
    private Label _title = null!;
    private Label _subtitle = null!;
    private Label _devices = null!;

    /// <summary>Gewählter Eintrag (Konstanten oben).</summary>
    public event Action<string>? Chosen;

    /// <summary>Links/Rechts auf einem Lautstärke-Eintrag: Eintrag und Richtung (−1 oder +1).</summary>
    public event Action<string, int>? Adjusted;

    /// <summary>Liefert den Text für Schalter mit Zustand (Sprache, Retro-Look an/aus).</summary>
    public Func<string, string>? StateText { get; set; }

    /// <summary>Zeile unter dem Menü: welches Gerät welcher Spieler hat.</summary>
    public Func<string>? DeviceText { get; set; }

    /// <summary>Eintrag, der beim Öffnen den Fokus bekommt (nach dem Biom-Wechsel lädt der Run neu).</summary>
    public string? InitialFocus { get; set; }

    /// <summary>Gerade die Online-Seite offen.</summary>
    public bool OnlineOpen { get; private set; }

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
        box.CustomMinimumSize = new Vector2(380, 0);
        box.AddThemeConstantOverride("separation", 6);
        AddChild(box);

        _title = MakeLabel(34, new Color(1f, 0.62f, 0.72f));
        box.AddChild(_title);
        _subtitle = MakeLabel(13, new Color(1f, 0.98f, 0.94f));
        box.AddChild(_subtitle);
        box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 10) });

        _list = new VBoxContainer();
        _list.AddThemeConstantOverride("separation", 6);
        box.AddChild(_list);

        box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
        _devices = MakeLabel(11, new Color(0.72f, 0.88f, 0.48f));
        box.AddChild(_devices);

        ShowPage(online: false, focus: InitialFocus);
    }

    /// <summary>Hauptseite oder Online-Seite zeigen; der Fokus springt auf den passenden Eintrag.</summary>
    public void ShowPage(bool online, string? focus = null)
    {
        OnlineOpen = online;
        foreach (var b in _buttons.Values)
        {
            _list.RemoveChild(b);
            b.QueueFree();
        }
        _buttons.Clear();
        foreach (string id in online ? OnlinePage : MainPage)
        {
            var b = new Button { Name = id, FocusMode = Control.FocusModeEnum.All };
            b.AddThemeFontSizeOverride("font_size", 16);
            b.Pressed += () => Chosen?.Invoke(id);
            _list.AddChild(b);
            _buttons[id] = b;
        }
        Refresh();
        _buttons[focus ?? (online ? HostSteam : Single)].GrabFocus();
    }

    /// <summary>Esc oder B: auf der Online-Seite zurück. Links/Rechts: Lautstärke.</summary>
    public override void _UnhandledInput(InputEvent e)
    {
        if (!OnlineOpen && Focused is Music or Sfx && (e.IsActionPressed("ui_left") || e.IsActionPressed("ui_right")))
        {
            GetViewport().SetInputAsHandled();
            Adjusted?.Invoke(Focused!, e.IsActionPressed("ui_left") ? -1 : 1);
            Refresh();
            return;
        }
        if (OnlineOpen && e.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            Chosen?.Invoke(Back);
        }
    }

    /// <summary>Texte neu setzen (nach Sprachwechsel oder Zustandsänderung).</summary>
    public void Refresh()
    {
        _title.Text = Loc.T(OnlineOpen ? "MENU_ONLINE_TITLE" : "MENU_TITLE");
        _subtitle.Text = Loc.T(OnlineOpen ? "MENU_ONLINE_SUBTITLE" : "MENU_SUBTITLE");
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
