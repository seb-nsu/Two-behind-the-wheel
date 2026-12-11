using Godot;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.UI;

/// <summary>
/// Pings im Bild (11.12.2026): Symbol mit kurzem Wort über dem Wagen (Spieler 1 links, Spieler 2 rechts, in der
/// Spielerfarbe) und eine Marke am Ziel (Symbol über einem pulsierenden Ring am Boden). Die Minikarte zeichnet
/// dieselben Pings. Läuft auf Host und Gast gleich, der Gast bekommt die Pings als Ereignis.
/// </summary>
public partial class PingView : Node3D
{
    private readonly Sprite3D[] _above = new Sprite3D[PingBoard.Players];
    private readonly Label3D[] _words = new Label3D[PingBoard.Players];
    private readonly Sprite3D[] _marks = new Sprite3D[PingBoard.Players];
    private readonly MeshInstance3D[] _rings = new MeshInstance3D[PingBoard.Players];
    private float _time;

    public static Color PlayerColor(int player) => player == 0 ? HudStyle.P1 : HudStyle.P2;

    public static string Icon(PingKind k) => k switch
    {
        PingKind.Danger => "ping_danger",
        PingKind.Fuel => "fuel",
        _ => "ping_here",
    };

    public static string WordKey(PingKind k) => k switch
    {
        PingKind.Danger => "PING_DANGER",
        PingKind.Fuel => "PING_FUEL",
        _ => "PING_HERE",
    };

    /// <summary>Für Tests: sichtbare Pings über dem Wagen.</summary>
    public int Shown { get; private set; }

    public override void _Ready()
    {
        Name = "Pings";
        for (int p = 0; p < PingBoard.Players; p++)
        {
            _above[p] = Sprite(0.12f);
            _marks[p] = Sprite(0.2f);
            _words[p] = new Label3D
            {
                FontSize = 40, PixelSize = 0.02f, OutlineSize = 10, NoDepthTest = true, RenderPriority = 5, Visible = false,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, OutlineModulate = HudStyle.Ink,
            };
            AddChild(_words[p]);
            var mat = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = PlayerColor(p) with { A = 0.5f } };
            _rings[p] = new MeshInstance3D
            {
                Mesh = new TorusMesh { InnerRadius = 2.2f, OuterRadius = 2.8f, Rings = 16, RingSegments = 4 },
                MaterialOverride = mat, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(_rings[p]);
        }
    }

    private Sprite3D Sprite(float pixel)
    {
        var s = new Sprite3D
        {
            PixelSize = pixel, Visible = false, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest, NoDepthTest = true, RenderPriority = 5, Shaded = false,
        };
        AddChild(s);
        return s;
    }

    public void Show(PingBoard board, Vector3 vehicle, float top, float dt)
    {
        _time += dt;
        Shown = 0;
        for (int p = 0; p < PingBoard.Players; p++)
        {
            var g = board.Of(p);
            bool on = g != null;
            _above[p].Visible = _marks[p].Visible = _words[p].Visible = _rings[p].Visible = on;
            if (g is not { } ping) continue;
            Shown++;
            float fade = Mathf.Clamp((PingBoard.Lifetime - ping.Age) / 0.5f, 0f, 1f);
            // Ankunft: kurz größer, dann ruhig.
            float pop = 1f + 0.5f * Mathf.Clamp(1f - ping.Age / 0.25f, 0f, 1f);
            var color = PlayerColor(p);
            var tex = PixelIcons.Get(Icon(ping.Kind));
            var tint = ping.Kind == PingKind.Here ? color : Colors.White;
            float side = p == 0 ? -2.4f : 2.4f;
            _above[p].Texture = tex;
            _above[p].Modulate = tint with { A = fade };
            _above[p].PixelSize = 0.1f * pop;
            _above[p].GlobalPosition = vehicle + new Vector3(side, top + 3.4f, 0f);
            _words[p].Text = Loc.T(WordKey(ping.Kind));
            _words[p].Modulate = color with { A = fade };
            _words[p].OutlineModulate = HudStyle.Ink with { A = fade };
            _words[p].GlobalPosition = vehicle + new Vector3(side, top + 2.3f, 0f);
            var at = new Vector3(ping.Pos.X, 0f, ping.Pos.Y);
            float bob = 0.3f * Mathf.Sin(_time * 5f);
            _marks[p].Texture = tex;
            _marks[p].Modulate = tint with { A = fade };
            _marks[p].PixelSize = 0.2f * pop;
            _marks[p].GlobalPosition = at + new Vector3(0f, 4f + bob, 0f);
            float ring = 1f + 0.25f * Mathf.Abs(Mathf.Sin(_time * 6f));
            _rings[p].GlobalPosition = at + new Vector3(0f, 0.15f, 0f);
            _rings[p].Scale = new Vector3(ring, 1f, ring);
            ((StandardMaterial3D)_rings[p].MaterialOverride).AlbedoColor = color with { A = 0.55f * fade };
        }
    }
}
