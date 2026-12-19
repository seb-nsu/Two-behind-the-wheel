using Godot;
using ZweiAmSteuer.Core.Events;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Vehicle;

/// <summary>
/// Rollenmarken über dem Wagen beim Dachsprung (ChatGPT-Gutachten 18.12.2026, Punkt 20): je Spieler eine Marke in
/// seiner Farbe (S1 rot, S2 blau) mit dem Symbol seiner Rolle, Fahrer über der Front, Schütze über dem Heck. Bei der
/// Anfrage pulsiert die Marke dessen, der tauschen will; im Sprung fliegen beide Marken im Bogen aneinander vorbei auf
/// den neuen Platz, das Symbol wechselt in der Mitte. Nach der Landung bleiben sie kurz stehen. So sehen auch Zuschauer,
/// wer jetzt was macht. Hängt am Wagen selbst (nicht am Modell), rollt also die Fassrolle nicht mit.
/// </summary>
public partial class RoleMarkers : Node3D
{
    /// <summary>So lange bleiben die Marken nach der Landung stehen.</summary>
    public const float HoldAfterLanding = 1.6f;
    // Die Kamera schaut schräg von oben: Höhe und Abstand nach vorn wandern im Bild nach oben, darum flach und eng.
    private const float SeatOffset = 0.9f, Lift = -0.3f, ArcHeight = 0.5f, ArcSide = 1.6f;

    private readonly Marker[] _markers = new Marker[2];
    private float _hold;
    private bool _wasJumping;
    private double _t;

    /// <summary>Für Tests: sichtbar und welches Rollensymbol jede Marke gerade zeigt.</summary>
    public bool Shown => Visible;
    public string IconOf(int peer) => _markers[peer - 1].Icon;

    private sealed class Marker
    {
        public required Node3D Root;
        public required Sprite3D Sprite;
        public required Label3D Label;
        public string Icon = "";
    }

    public override void _Ready()
    {
        Visible = false;
        for (int i = 0; i < 2; i++)
        {
            var color = i == 0 ? HudStyle.P1 : HudStyle.P2;
            var root = new Node3D();
            AddChild(root);
            // Dunkle Scheibe hinter dem Symbol, damit es über hellem Sand und Wasser lesbar bleibt.
            var disc = new Sprite3D
            {
                Texture = Disc(color), PixelSize = 0.05f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest, RenderPriority = 2,
            };
            root.AddChild(disc);
            var sprite = new Sprite3D
            {
                PixelSize = 0.1f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest, RenderPriority = 3, Position = new Vector3(0, 0.12f, 0),
            };
            root.AddChild(sprite);
            var label = new Label3D
            {
                FontSize = 72, PixelSize = 0.02f, Modulate = color, OutlineSize = 18, OutlineModulate = HudStyle.Ink,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, RenderPriority = 4,
                Position = new Vector3(0, -1.4f, 0),
            };
            root.AddChild(label);
            _markers[i] = new Marker { Root = root, Sprite = sprite, Label = label };
        }
    }

    /// <summary>Runde Plakette in Spielerfarbe mit dunklem Rand (Pixelkreis, keine Bilddatei).</summary>
    private static ImageTexture Disc(Color color)
    {
        const int n = 40;
        var img = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        float c = (n - 1) / 2f;
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
            img.SetPixel(x, y, d > c ? Colors.Transparent : d > c - 3f ? HudStyle.Ink : color.Darkened(0.15f));
        }
        return ImageTexture.CreateFromImage(img);
    }

    /// <summary>
    /// Jeden Tick: wer fährt, wie weit der Sprung ist, Oberkante des Wagens. <paramref name="hidden"/> (Solo,
    /// Zombiemeister, Menü) blendet aus. Zu zweit tauscht jeder Sprung die Rollen; das Ende des Sprungs (auch beim Gast,
    /// der nur den Zustand gespiegelt bekommt) hält die Marken noch <see cref="HoldAfterLanding"/> stehen.
    /// </summary>
    public void Tick(float dt, int driverPeer, bool hidden, RoofJumpController jump, float top)
    {
        if (_markers[0] == null) return;
        _t += dt;
        _hold = Mathf.Max(0f, _hold - dt);
        if (_wasJumping && !jump.IsJumping) _hold = HoldAfterLanding;
        _wasJumping = jump.IsJumping;
        bool on = !hidden && (jump.State is RoofJumpState.Requested or RoofJumpState.Jumping || _hold > 0f);
        Visible = on;
        if (!on) return;
        float p = jump.JumpProgress;
        float s = p * p * (3f - 2f * p);
        float arc = Mathf.Sin(Mathf.Pi * p);
        for (int peer = 1; peer <= 2; peer++)
        {
            var m = _markers[peer - 1];
            bool drives = peer == driverPeer;
            float from = drives ? -SeatOffset : SeatOffset; // Front zeigt nach −Z
            float z = Mathf.Lerp(from, -from, s);
            float x = (peer == 1 ? -1f : 1f) * ArcSide * arc;
            m.Root.Position = new Vector3(x, top + Lift + ArcHeight * arc, z);
            // Symbol wechselt in der Mitte des Sprungs auf die neue Rolle.
            bool showDrive = p >= 0.5f ? !drives : drives;
            string icon = showDrive ? "wheel" : "crosshair";
            if (m.Icon != icon)
            {
                m.Icon = icon;
                m.Sprite.Texture = PixelIcons.Get(icon);
            }
            m.Label.Text = Loc.F("HUD_PLAYER_SHORT", peer);
            // Wer tauschen will, pulsiert.
            bool requester = jump.State == RoofJumpState.Requested && jump.Requester == (drives ? SeatRole.Driver : SeatRole.Gunner);
            float pulse = requester ? 1f + 0.18f * Mathf.Sin((float)_t * 12f) : 1f;
            float pop = _hold > 0f ? 1f + 0.25f * Mathf.Max(0f, _hold - (HoldAfterLanding - 0.3f)) / 0.3f : 1f;
            m.Root.Scale = Vector3.One * pulse * pop;
        }
    }
}
