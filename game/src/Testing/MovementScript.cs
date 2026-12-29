using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Bewegungsprüfung (<c>--bewegung-test</c>): Erst laufen alle normalen Gegnerarten zwölf Sekunden hinter dem fahrenden
/// Wagen her, dann kommt jeder Boss vier Sekunden dran. Ausgabe ist eine Liste, kein Urteil: Ob ein Fund stört,
/// entscheidet ein Mensch. Rot wird der Test nur, wenn eine Art gar nicht zu sehen war.
/// </summary>
internal sealed class MovementScript : RunScript
{
    private static readonly EnemyArchetype[] Normal =
        { EnemyArchetype.Gnome, EnemyArchetype.Elite, EnemyArchetype.Inspector, EnemyArchetype.Gull, EnemyArchetype.Crab, EnemyArchetype.Spitter, EnemyArchetype.Kamikaze,
          EnemyArchetype.Bucket, EnemyArchetype.Lifeguard, EnemyArchetype.Mole, EnemyArchetype.Jelly, EnemyArchetype.Octopus };
    private static readonly EnemyArchetype[] Bosses =
        { EnemyArchetype.CrabBoss, EnemyArchetype.GullKing, EnemyArchetype.GrillKing, EnemyArchetype.GnomeKing, EnemyArchetype.Kraken, EnemyArchetype.MagmaMascot,
          EnemyArchetype.Customer, EnemyArchetype.Raccoon, EnemyArchetype.Mower, EnemyArchetype.Fishmonger, EnemyArchetype.Ghost };
    private const uint HordeEnd = 720, EachBoss = 240;
    private readonly MovementTrace _trace = new();

    public MovementScript(Main main) : base(main) { }

    public override void Prepare()
    {
        Main.Combat.GodMode = true;
        Main.Combat.SpawningEnabled = false;
        _trace.Attach(Main);
    }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        // Runden drehen, damit die Meute wirklich läuft.
        packets[0] = new PlayerInputPacket { Tick = t, Primary = t % 240 < 150 ? 0.6f : 0f, StickLeft = new System.Numerics.Vector2(0.5f, 0f) };
        packets[1] = new PlayerInputPacket { Tick = t };
        return true;
    }

    public override void Check(uint t)
    {
        var c = Main.Combat;
        c.Drops.Clear(); // keine Kartenwahl zwischendurch
        c.Resources.AddFuel(1f);
        var v = Main.VehicleSnapForTest();
        if (t < HordeEnd)
        {
            if (t % 180 != 5) return;
            for (int k = 0; k < Normal.Length; k++)
            {
                float a = k * Mathf.Tau / Normal.Length + t;
                c.Enemies.Spawn(v.Pos + new System.Numerics.Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 18f, Normal[k], IceFlavor.Pistachio);
            }
            return;
        }
        uint local = (t - HordeEnd) % EachBoss;
        int b = (int)((t - HordeEnd) / EachBoss);
        if (local != 0) return;
        c.Enemies.Clear();
        c.Hazards.Clear();
        if (b >= Bosses.Length) { Finish(); return; }
        var at = v.Pos + v.Forward * 20f;
        var type = Bosses[b];
        if (type == EnemyArchetype.CrabBoss) c.Enemies.SpawnBoss(at, 4000f, 0f);
        else if (CombatWorld.IsMidBoss(type)) c.SpawnMidBoss(type, v, at);
        else c.SpawnFinalBoss(type, v, at);
    }

    private void Finish()
    {
        _trace.Print("lokal");
        string missing = "";
        foreach (var type in Normal) if (!_trace.Check.SamplesByKind.ContainsKey(type.ToString())) missing += " " + type;
        foreach (var type in Bosses) if (!_trace.Check.SamplesByKind.ContainsKey(type.ToString())) missing += " " + type;
        if (missing == "") GD.Print("BEWEGUNG-TEST OK");
        else GD.PrintErr($"BEWEGUNG-TEST FEHLER: nie zu sehen:{missing}");
        Main.GetTree().Quit(missing == "" ? 0 : 1);
    }
}
