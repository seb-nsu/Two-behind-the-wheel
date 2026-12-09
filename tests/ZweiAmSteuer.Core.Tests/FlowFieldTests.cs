using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Combat;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Flow-Field (09.12.2026): Gegner laufen um Hindernisse herum statt sich festzulaufen.</summary>
public class FlowFieldTests
{
    private const float Dt = 1f / 60f;

    [Fact]
    public void Ohne_Hindernisse_ist_es_die_Luftlinie_und_rechnet_nicht()
    {
        var f = new FlowField(100f);
        f.Update(Vector2.Zero, Dt);
        var to = new Vector2(10f, -5f);
        Assert.Equal(Vector2.Normalize(to), f.Steer(new Vector2(-10f, 5f), to, to.Length()));
        Assert.Equal(0, f.Rebuilds);
    }

    [Fact]
    public void Hecke_im_Weg_wird_umlaufen()
    {
        // Querwand 20 m breit zwischen Gegner (Süden) und Ziel (Norden).
        var f = new FlowField(100f);
        f.AddBox(new Vector2(0f, 0f), new Vector2(10f, 0.5f), 0f);
        var target = new Vector2(0f, -15f);
        var pos = new Vector2(0f, 15f);
        bool reached = false;
        for (int i = 0; i < 60 * 30 && !reached; i++)
        {
            f.Update(target, Dt);
            Vector2 to = target - pos;
            float dist = to.Length();
            reached = dist < 1.5f;
            pos += f.Steer(pos, to, dist) * 7f * Dt;
            Assert.False(f.IsBlocked(pos), $"in der Hecke bei {pos}");
        }
        Assert.True(reached, $"steckt fest bei {pos}");
    }

    [Fact]
    public void Freier_Weg_bleibt_gerade_auch_wenn_daneben_etwas_steht()
    {
        var f = new FlowField(100f);
        f.AddBox(new Vector2(20f, 0f), new Vector2(2f, 2f), 0f);
        var target = Vector2.Zero;
        f.Update(target, Dt);
        var pos = new Vector2(-20f, 3f);
        Vector2 to = target - pos;
        Assert.Equal(Vector2.Normalize(to), f.Steer(pos, to, to.Length()));
    }

    [Fact]
    public void Zerbrochenes_Hindernis_gibt_den_Weg_frei()
    {
        var f = new FlowField(100f);
        var c = new Vector2(0f, 0f);
        var h = new Vector2(10f, 0.5f);
        f.AddBox(c, h, 0.3f);
        Assert.True(f.BlockedCells > 0);
        Assert.True(f.IsBlocked(c));
        f.RemoveBox(c, h, 0.3f);
        Assert.Equal(0, f.BlockedCells);
        Assert.False(f.IsBlocked(c));
    }

    [Fact]
    public void Gedrehtes_Rechteck_sperrt_entlang_seiner_Achse()
    {
        var f = new FlowField(100f);
        // 90° gedreht: die lange Seite liegt jetzt längs Z.
        f.AddBox(Vector2.Zero, new Vector2(8f, 0.5f), System.MathF.PI / 2f);
        Assert.True(f.IsBlocked(new Vector2(0f, 7f)));
        Assert.False(f.IsBlocked(new Vector2(7f, 0f)));
    }

    [Fact]
    public void Zwerge_im_Kampf_kommen_um_einen_Container_herum()
    {
        var w = new CombatWorld { SpawningEnabled = false };
        w.Enemies.Flow = new FlowField(100f);
        w.Enemies.Flow.AddBox(new Vector2(0f, 0f), new Vector2(6f, 1.25f), 0f);
        w.Enemies.Spawn(new Vector2(0f, 8f));
        var car = new Vector2(0f, -8f);
        float best = float.MaxValue;
        for (int i = 0; i < 60 * 15; i++)
        {
            w.Enemies.Move(car, Dt);
            best = System.Math.Min(best, Vector2.Distance(w.Enemies[0].Pos, car));
        }
        Assert.True(best < 2f, $"kam nur auf {best:0.0} m heran");
    }
}
