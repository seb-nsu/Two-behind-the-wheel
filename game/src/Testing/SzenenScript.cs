using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.Net;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Vergleichsbilder ganzer Szenen (<c>--szenen-bilder=ordner</c>, Grafikrunde 30.12.2026) für die Bildbewertung in
/// <c>docs/BILDVERSUCHE.md</c>: tagsüber Rammen in der Meute, leere Arenamitte und Boss mit Meldung, mit
/// <c>--schicht=3</c> zwei Orte des Bioms bei Nacht. Der Ablauf hängt nur am Tick, zwei Läufe zeigen dieselbe Szene.
/// Braucht ein Fenster.
/// </summary>
internal sealed class SzenenScript : RunScript
{
    private readonly string _dir;

    public SzenenScript(Main main, string dir) : base(main) => _dir = dir;

    public override string? DefaultLanguage => "de";

    private bool Night => Main.ShiftRules.Dark;

    /// <summary>Zwei Orte je Biom, an denen nachts etwas zu sehen sein soll.</summary>
    private static (Vector3 A, Vector3 B) NightPlaces(BiomeId b) => b switch
    {
        BiomeId.Camping => (new(CampingLayout.BarbecueSite.X, 0.3f, CampingLayout.BarbecueSite.Y + 14f), new(50f, 0.3f, 62f)),
        BiomeId.Garden => (new(0f, 0.3f, 40f), new(50f, 0.3f, 0f)),
        BiomeId.Harbour => (new(HarbourLayout.FishMarket.X, 0.6f, HarbourLayout.FishMarket.Y + 16f), new(0f, 0.6f, 20f)),
        BiomeId.Volcano => (new(62f, 0.3f, 30f), new(0f, 0.3f, 60f)),
        _ => (new(BeachLayout.PromenadeX + 8f, 0.3f, 20f), new(BeachLayout.BeachBar.X, 0.3f, BeachLayout.BeachBar.Y + 14f)),
    };

    public override void Prepare()
    {
        Main.Combat.GodMode = true;
        Main.Combat.SpawningEnabled = false;
        System.IO.Directory.CreateDirectory(_dir);
    }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        bool drive = t is > 60 and < 165;
        packets[0] = new PlayerInputPacket { Tick = t, Primary = drive ? 1f : 0f };
        var v = Main.VehicleSnapForTest();
        packets[1] = new PlayerInputPacket { Tick = t, AimWorldXZ = v.Pos + v.Forward * 12f + new System.Numerics.Vector2(-11f, 0f) };
        return true;
    }

    public override void Check(uint t)
    {
        var c = Main.Combat;
        if (!Night || t < 200) c.Drops.Clear();
        var v = Main.VehicleSnapForTest();
        switch (t)
        {
            case 20: Main.Vehicle.Teleport(new Vector3(0f, 0.6f, 20f), 0f, 0f); break;
            case 40:
                for (int k = 0; k < 90; k++)
                    c.Enemies.Spawn(v.Pos + v.Forward * (14f + k / 9 * 2.2f) + new System.Numerics.Vector2((k % 9 - 4) * 1.6f, 0f),
                        k % 17 == 0 ? EnemyArchetype.Elite : k % 5 == 0 ? EnemyArchetype.Spitter : EnemyArchetype.Gnome, IceFlavor.Pistachio);
                break;
            case 130: Main.Hud.Flash(""); break;
            case 138: Shot("meute_1"); break;
            case 148: Shot("meute_2"); break;
            case 160: Shot("meute_3"); break;
            case 175: c.Enemies.Clear(); break;
            case 200:
                Main.Vehicle.Teleport(Night ? NightPlaces(NetSession.Biome).A : new Vector3(0f, 0.3f, -60f), 0f, 0f);
                if (Night) SpreadDrops(c);
                break;
            case 270: Shot(Night ? "nacht_1" : "mitte_1"); break;
            case 280:
                Main.Vehicle.Teleport(Night ? NightPlaces(NetSession.Biome).B : new Vector3(20f, 0.3f, 40f), 0f, 0f);
                if (Night) SpreadDrops(c);
                break;
            case 350: Shot(Night ? "nacht_2" : "mitte_2"); if (Night) Quit(); break;
            case 360: c.SpawnFinalBoss(EnemyArchetype.GrillKing, v, v.Pos + v.Forward * 12f); break;
            case 500: Main.Hud.Flash(ZweiAmSteuer.UI.Loc.T("BOSS_SPAWN"), 3.0, ZweiAmSteuer.Core.Run.MessagePriority.Danger); break;
            case 520: Shot("boss"); Quit(); break;
        }
        if (t is > 480 and <= 520 && c.MainBossIndex() is >= 0 and var i)
            c.Enemies[i].Pos = v.Pos + v.Forward * 8f + new System.Numerics.Vector2(3f, 0f);
    }

    private void SpreadDrops(CombatWorld c)
    {
        c.Drops.Clear();
        var at = Main.VehicleSnapForTest().Pos;
        for (int k = 0; k < 14; k++)
        {
            float a = k * 2.4f, r = 13f + k * 0.7f;
            c.Drops.Spawn(at + new System.Numerics.Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, k % 5 == 0 ? DropKind.Fuel : k % 3 == 0 ? DropKind.XpGreen : DropKind.XpBlue);
        }
    }

    private void Quit()
    {
        GD.Print($"SZENEN-BILDER OK: {_dir}");
        Main.GetTree().Quit(0);
    }

    private void Shot(string name) => Main.GetViewport().GetTexture().GetImage().SavePng($"{_dir}/{name}.png");
}
