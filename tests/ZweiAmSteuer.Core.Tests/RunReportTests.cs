using System.Numerics;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using Xunit;

namespace ZweiAmSteuer.Core.Tests;

public class RunReportTests
{
    private const float Dt = 1f / 60f;

    [Fact]
    public void Kill_wird_der_Quelle_zugeordnet()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Enemies.Spawn(new Vector2(0f, -2.5f));
        var drift = new VehicleSnapshot(Vector2.Zero, 0f, new Vector2(0f, -16f), 2.2f, true, false, false, 1f);
        w.Tick(drift, Vector2.Zero, false, Dt);
        Assert.Equal(1, w.Report.KillsBy(DamageSource.Ram));

        w.Enemies.Spawn(new Vector2(30f, 0f));
        w.Enemies.RebuildGrid();
        w.Explode(new Vector2(30f, 0f), 3f, 999f, 0f);
        w.FlushDeaths();
        Assert.Equal(1, w.Report.KillsBy(DamageSource.Explosion));
        Assert.Equal(2, w.Report.TotalKills);
        Assert.Equal(0.5f, w.Report.RamShare, 3);
    }

    [Fact]
    public void Kontaktschaden_wird_gezaehlt()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Enemies.Spawn(new Vector2(1.5f, 0f));
        w.Enemies[0].Hp = 1000f;
        w.Tick(new VehicleSnapshot(Vector2.Zero, 0f, Vector2.Zero, 2.2f, false, false, false, 0f), Vector2.Zero, false, Dt);
        Assert.Equal(EnemyArchetypes.Get(EnemyArchetype.Gnome).ContactDamage, w.Report.DamageTaken, 3);
    }

    [Fact]
    public void Bericht_uebersteht_das_Netz()
    {
        var a = new RunReport { Delivered = 2, Missed = 1, Swaps = 7, TeamSpirit = 3, CaptainDecisions = 4, Vetos = 1, SpecialsFired = 2, DamageTaken = 55, Seconds = 812 };
        a.AddKill(DamageSource.Ram);
        a.AddKill(DamageSource.SoftServe);
        a.AddKill(DamageSource.SoftServe);
        var w = new ByteWriter();
        a.Write(w);
        var b = new RunReport();
        var r = new ByteReader(w.Written);
        b.Read(ref r);
        Assert.Equal(2, b.KillsBy(DamageSource.SoftServe));
        Assert.Equal(7, b.Swaps);
        Assert.Equal(812f, b.Seconds);
        Assert.Equal(0, r.Remaining);
    }
}
