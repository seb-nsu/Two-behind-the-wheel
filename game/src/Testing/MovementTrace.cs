using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Diagnostics;

namespace ZweiAmSteuer.Testing;

/// <summary>Hängt den Bewegungsprüfer (<see cref="MovementCheck"/>) an die gezeichneten Gegner eines Runs.</summary>
internal sealed class MovementTrace
{
    private Main _main = null!;
    public MovementCheck Check { get; } = new();

    public void Attach(Main main)
    {
        _main = main;
        main.Renderer.Trace = Record;
    }

    private void Record(Enemy e, Transform3D t, float bottom, Node3D? boss)
    {
        var pose = new List<float>(16);
        Add(pose, t.Basis);
        pose.Add(t.Origin.Y);
        if (boss != null)
            foreach (Node child in boss.GetChildren())
                if (child is Node3D part) { Add(pose, part.Basis); pose.Add(part.Position.X); pose.Add(part.Position.Y); pose.Add(part.Position.Z); }
        bool held = e.FrozenTimer > 0f || e.StunTimer > 0f || e.FlipTimer > 0f;
        // Was laut Entwurf in der Luft ist: Flieger, die Krake am Wagen, umgedrehte Krabben auf dem Panzer, der springende Magma-Boss.
        bool air = e.Has(EnemyTraits.Flying) || e.Clinging || e.FlipTimer > 0f || e.Move == BossMove.StompWindUp;
        bool hidden = e.Hidden || e.Type is EnemyArchetype.Kraken;
        // Ansagen, die absichtlich zittern (Anlauf).
        bool shakes = e.State == EnemyState.WindUp;
        Check.Feed(_main.Tick, new MovementSample(e.Id, e.Type.ToString(), new System.Numerics.Vector2(t.Origin.X, t.Origin.Z), bottom, pose.ToArray(), held, air, hidden, shakes));
    }

    private static void Add(List<float> pose, Basis b)
    {
        for (int i = 0; i < 3; i++) { pose.Add(b[i].X); pose.Add(b[i].Y); pose.Add(b[i].Z); }
    }

    public void Print(string who)
    {
        Check.Finish();
        var list = Check.ToList();
        GD.Print($"BEWEGUNG [{who}] {Check.Samples} Lagen von {Check.SamplesByKind.Count} Arten, {Check.Findings.Count} Funde");
        foreach (string line in list) GD.Print("  " + line);
        if (list.Count == 0) GD.Print("  nichts gefunden");
    }
}
