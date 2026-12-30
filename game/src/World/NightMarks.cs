using Godot;
using ZweiAmSteuer.Combat;
using ZweiAmSteuer.Core.Combat;

namespace ZweiAmSteuer.World;

/// <summary>
/// Zeichnet in der Nachtschicht Fadenkreuz und Beute über der Dunkelheit nach, je dunkler die Stelle, desto kräftiger
/// (Grafikrunde 30.12.2026). Vorher verschwand beides außerhalb des hellen Kreises. Gegner bleiben im Dunkeln.
/// </summary>
internal partial class NightMarks : Control
{
    private const int RingPoints = 20;
    private readonly Vector2[] _ring = new Vector2[RingPoints + 1];

    public NightShade Shade { get; init; } = null!;
    public Vector2 Center { get; set; }
    /// <summary>Gezeichnete Beutestücke im letzten Bild (Tests).</summary>
    public int DropsDrawn { get; private set; }

    public override void _Draw()
    {
        DropsDrawn = 0;
        var cam = GetViewport()?.GetCamera3D();
        if (cam == null) return;
        var size = GetViewportRect().Size;
        var view = new Rect2(Vector2.Zero, size).Grow(8f);
        float blink = Time.GetTicksMsec() * 0.008f;
        if (Shade.Drops is { } drops)
            foreach (ref readonly var d in drops.Items)
            {
                var at = new Vector3(d.Pos.X, 0.5f, d.Pos.Y);
                if (cam.IsPositionBehind(at)) continue;
                var p = cam.UnprojectPosition(at);
                if (!view.HasPoint(p)) continue;
                float dark = NightShade.ShadeAt(p, Center, size.Y);
                if (dark < 0.05f) continue;
                bool big = d.Kind is DropKind.Fuel or DropKind.RepairKit or DropKind.XpGold;
                float s = big ? 8f : 5f;
                DrawRect(new Rect2(p - new Vector2(s, s) / 2f, new Vector2(s, s)), CombatRenderer.DropColor(d.Kind, blink) with { A = dark * (big ? 0.95f : 0.7f) });
                DropsDrawn++;
            }
        if (Shade.Aim is not { } aim || !IsInstanceValid(aim) || !aim.IsVisibleInTree() || cam.IsPositionBehind(aim.GlobalPosition)) return;
        float shade = NightShade.ShadeAt(cam.UnprojectPosition(aim.GlobalPosition), Center, size.Y);
        if (shade < 0.05f) return;
        for (int i = 0; i <= RingPoints; i++)
        {
            float a = i * Mathf.Tau / RingPoints;
            _ring[i] = cam.UnprojectPosition(aim.GlobalPosition + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.65f * aim.Scale.X);
        }
        DrawPolyline(_ring, new Color(1f, 0.2f, 0.4f, shade), 4f);
    }
}
