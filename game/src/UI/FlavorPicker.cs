using Godot;
using ZweiAmSteuer.Core.Combat;

namespace ZweiAmSteuer.UI;

/// <summary>
/// Sortenwahl als drei Kugeln unten mittig (Lesbarkeit 11.12.2026, statt der Textzeile „Sorte: … (E / Mausrad …)“).
/// Jede Sorte hat Farbe und Form (Erdbeere Dreieck, Pistazie Quadrat, Blaubeere Kreis), die aktive ist groß mit
/// goldenem Rand. Über der Sorte, die der nächste Kunde will, steht eine kleine Waffel. Dieselbe Form steht über dem
/// Kunden und über der Klappe des Wagens.
/// </summary>
public partial class FlavorPicker : Control
{
    private const float Slot = 40f;
    private const float Gap = 8f;
    private readonly Panel[] _plates = new Panel[IceFlavors.Count];
    private readonly TextureRect[] _icons = new TextureRect[IceFlavors.Count];
    private readonly StyleBoxFlat _active = HudStyle.PlateBox(HudStyle.Gold, border: 3);
    private readonly StyleBoxFlat _idle = HudStyle.PlateBox(HudStyle.Dim, border: 1, shadow: 2);
    private TextureRect _order = null!;
    private double _time;

    /// <summary>Aktive Sorte (für Tests), <see cref="IceFlavor.None"/> wenn ausgeblendet.</summary>
    public IceFlavor Active { get; private set; }
    /// <summary>Sorte des nächsten wartenden Kunden (für Tests).</summary>
    public IceFlavor Ordered { get; private set; }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new Vector2(IceFlavors.Count * Slot + (IceFlavors.Count - 1) * Gap, Slot + 20f);
        for (int i = 0; i < IceFlavors.Count; i++)
        {
            _plates[i] = HudStyle.Panel(this, new Vector2(i * (Slot + Gap), 18f), new Vector2(Slot, Slot), _idle);
            _icons[i] = PixelIcons.Rect(ZweiAmSteuer.Combat.CombatRenderer.FlavorIcon(IceFlavors.FromIndex(i)), 2, Vector2.Zero);
            _plates[i].AddChild(_icons[i]);
        }
        _order = PixelIcons.Rect("cone", 1, Vector2.Zero);
        AddChild(_order);
        Visible = false;
    }

    /// <summary>Zeigen oder ausblenden; Farben kommen vom Renderer (Müllwagen und Limousine färben anders).</summary>
    public void Set(bool visible, IceFlavor active, IceFlavor ordered)
    {
        Visible = visible;
        Active = visible ? active : IceFlavor.None;
        Ordered = visible ? ordered : IceFlavor.None;
        if (!visible) return;
        for (int i = 0; i < IceFlavors.Count; i++)
        {
            var f = IceFlavors.FromIndex(i);
            bool on = f == active;
            _plates[i].AddThemeStyleboxOverride("panel", on ? _active : _idle);
            // Aktive Kugel groß (3-fach), die anderen klein und gedimmt.
            int scale = on ? 3 : 2;
            float px = PixelIcons.Size * scale;
            _icons[i].Size = new Vector2(px, px);
            _icons[i].Position = new Vector2((Slot - px) / 2f, (Slot - px) / 2f);
            var c = ZweiAmSteuer.Combat.CombatRenderer.FlavorColor(f);
            _icons[i].Modulate = on ? c : new Color(c.R, c.G, c.B, 0.75f);
            _plates[i].Modulate = on ? Colors.White : new Color(1f, 1f, 1f, 0.8f);
        }
        _order.Visible = ordered != IceFlavor.None;
        if (_order.Visible)
        {
            int k = (int)ordered - 1;
            _order.Position = new Vector2(k * (Slot + Gap) + (Slot - PixelIcons.Size) / 2f, 2f + 2f * Mathf.Sin((float)_time * 8f));
        }
    }

    public override void _Process(double delta) => _time += delta;
}
