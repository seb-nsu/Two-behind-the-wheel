using Godot;
using ZweiAmSteuer.Combat;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Vehicle;

/// <summary>
/// Sorte am Wagen statt im HUD-Text (Lesbarkeit 11.12.2026):
/// <list type="bullet">
/// <item>Eiswagen und Limousine: Form und Farbe der aktiven Sorte schweben über der Klappe, genau wie die Bestellblase
/// über dem Kunden. Passen beide, pochen sie.</item>
/// <item>Müllwagen: die offene Tonne an der Beifahrerseite leuchtet (Deckel auf, Glühen in Tonnenfarbe), darüber die
/// Teile vom Förderband in Form und Farbe; das vorderste sinkt, bis es fällt. Ersetzt die Leiste im HUD.</item>
/// </list>
/// Liest nur den Kampfzustand, läuft deshalb auf Host, Gast und lokal gleich.
/// </summary>
public partial class HatchMarker : Node3D
{
    /// <summary>Tonnen im Blockbench-Modell (tools/blockbench/fahrzeug_modelle.py, 16 Einheiten = 1 m): x 25, Deckel oben y 22, z −7,5 + 11 k.</summary>
    private static Vector3 BinTop(int k) => new(25f / 16f, 22f / 16f, (-7.5f + 11f * k) / 16f);

    private Sprite3D _symbol = null!;
    private MeshInstance3D _glow = null!, _lid = null!;
    private readonly Sprite3D[] _pieces = new Sprite3D[CombatWorld.BandCapacity];
    private float _time;

    public VehicleKind Kind { get; set; } = VehicleKind.IceCreamTruck;

    /// <summary>Für Tests: sichtbare Sorte über der Klappe bzw. offene Tonne (None = nichts).</summary>
    public IceFlavor Shown { get; private set; }
    /// <summary>Für Tests: Teile, die über den Tonnen schweben.</summary>
    public int PiecesShown { get; private set; }

    public override void _Ready()
    {
        Name = "Klappe";
        _symbol = Icon(0.11f);
        _glow = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.9f, 1.1f, 0.9f) }, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_glow);
        _lid = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.6f, 0.08f, 0.62f) }, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_lid);
        for (int i = 0; i < _pieces.Length; i++) _pieces[i] = Icon(0.05f);
    }

    private Sprite3D Icon(float pixel)
    {
        var s = new Sprite3D
        {
            Texture = PixelIcons.Get("shape_circle"), PixelSize = pixel, Visible = false,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
            NoDepthTest = true, RenderPriority = 3, Shaded = false,
        };
        AddChild(s);
        return s;
    }

    /// <summary>Über der Klappe (Eiswagen rechts, +X) bzw. über dem Aufsatz des Schützen (Limousine).</summary>
    private Vector3 HatchPoint => Kind == VehicleKind.WeddingLimo ? new Vector3(0f, 3.5f, 0.9f) : new Vector3(1.9f, 3.4f, 0.4f);

    public void Show(CombatWorld w, float dt)
    {
        _time += dt;
        bool garbage = Kind == VehicleKind.GarbageTruck;
        bool hatch = Kind is VehicleKind.IceCreamTruck or VehicleKind.WeddingLimo;
        Shown = garbage || hatch ? w.Flavor : IceFlavor.None;
        _symbol.Visible = Shown != IceFlavor.None;
        _glow.Visible = _lid.Visible = garbage;
        PiecesShown = 0;
        if (!_symbol.Visible)
        {
            foreach (var p in _pieces) p.Visible = false;
            return;
        }
        var color = CombatRenderer.FlavorColor(w.Flavor);
        _symbol.Texture = PixelIcons.Get(CombatRenderer.FlavorIcon(w.Flavor));
        _symbol.Modulate = color;
        bool match = false;
        foreach (var c in w.Customers.Items)
            if (c.State == CustomerState.Waiting && c.Wants == w.Flavor) { match = true; break; }
        float pulse = match ? 1.15f + 0.15f * Mathf.Sin(_time * 10f) : 1f;

        if (!garbage)
        {
            _symbol.Position = HatchPoint;
            _symbol.PixelSize = 0.11f * pulse;
            return;
        }

        // Müllwagen: offene Tonne leuchtet, Deckel klappt nach außen auf, Symbol darüber.
        var top = BinTop((int)w.Flavor - 1);
        float glow = 0.55f + 0.35f * Mathf.Sin(_time * 7f);
        _glow.Position = top + new Vector3(0.05f, -0.3f, 0f);
        _glow.MaterialOverride = Mat(new Color(color.R, color.G, color.B, 0.35f + 0.25f * glow));
        _lid.Position = top + new Vector3(0.38f, 0.28f, 0f);
        _lid.RotationDegrees = new Vector3(0f, 0f, 70f);
        _lid.MaterialOverride = Mat(color.Lightened(0.2f));
        _symbol.Position = top + new Vector3(0.35f, 0.95f, 0f);
        _symbol.PixelSize = 0.08f * pulse;

        // Förderband: vorderstes Teil über der offenen Tonne, sinkt mit dem Takt; die nächsten reihen sich nach hinten.
        var band = w.Band;
        for (int i = 0; i < _pieces.Length; i++)
        {
            var s = _pieces[i];
            s.Visible = i < band.Length;
            if (!s.Visible) continue;
            PiecesShown++;
            s.Texture = PixelIcons.Get(CombatRenderer.FlavorIcon(band[i]));
            s.Modulate = CombatRenderer.FlavorColor(band[i]);
            float drop = i == 0 ? Mathf.Clamp(w.BandProgress, 0f, 1f) : 0f;
            s.PixelSize = i == 0 ? 0.065f : 0.045f;
            s.Position = new Vector3(top.X + 0.35f, 2.9f - 0.9f * drop + 0.05f * i, 0.4f + 0.75f * i);
        }
    }

    private readonly System.Collections.Generic.Dictionary<Color, StandardMaterial3D> _mats = new();
    private StandardMaterial3D Mat(Color c)
    {
        var key = new Color(Mathf.Snapped(c.R, 0.05f), Mathf.Snapped(c.G, 0.05f), Mathf.Snapped(c.B, 0.05f), Mathf.Snapped(c.A, 0.05f));
        if (!_mats.TryGetValue(key, out var m))
        {
            m = new StandardMaterial3D
            {
                AlbedoColor = key, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = key.A < 1f ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
            };
            _mats[key] = m;
        }
        return m;
    }
}
