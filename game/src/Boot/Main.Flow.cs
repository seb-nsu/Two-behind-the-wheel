using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.World;
using CVec2 = System.Numerics.Vector2;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Flow-Field der Horde (09.12.2026): Mittlere und schwere Props der Arena (Hecken, Buden, Wohnwagen, Container,
/// Gebäude) sperren Zellen, damit Gegner außen herum laufen. Zerbricht ein Prop oder packt es der Haken, wird der
/// Weg frei. Nur wer rechnet (lokal oder Host), braucht das Feld.
/// </summary>
public partial class Main
{
    private readonly Dictionary<BreakableProp, (CVec2 Center, CVec2 Half, float Yaw)> _flowBoxes = new();

    private void InitFlow()
    {
        _flowBoxes.Clear();
        if (_arena == null) return;
        var flow = new FlowField(_arena.Half + 25f);
        foreach (var node in GetTree().GetNodesInGroup(BreakableProp.Group))
        {
            if (node is not BreakableProp p || p.IsBroken || p.Tier == CollisionTier.Light || p.Size.Y < 0.5f) continue;
            if (!_arena.IsAncestorOf(p)) continue;
            var t = p.GlobalTransform;
            var scale = t.Basis.Scale;
            var box = (new CVec2(t.Origin.X, t.Origin.Z), new CVec2(p.Size.X * scale.X / 2f, p.Size.Z * scale.Z / 2f), p.GlobalRotation.Y);
            flow.AddBox(box.Item1, box.Item2, box.Item3);
            _flowBoxes[p] = box;
        }
        _combat.Enemies.Flow = flow;
    }

    private void ForgetFlowObstacle(BreakableProp prop)
    {
        if (_flowBoxes.Remove(prop, out var b)) _combat.Enemies.Flow?.RemoveBox(b.Center, b.Half, b.Yaw);
    }

    /// <summary>Gesperrte Zellen im Flow-Field (Spieltest).</summary>
    internal int FlowBlockedCells => _combat.Enemies.Flow?.BlockedCells ?? 0;
}
