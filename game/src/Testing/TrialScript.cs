using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.Net;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Vergleichsbilder für die Bildversuche (<c>--versuch-bilder=ordner</c>, mit und ohne <c>--versuch=…</c>): Meute mit Turbo,
/// Explosion in drei Phasen (Einschlag, Ring, Nachwirkung) und am Campingplatz und im Hafen das Wasser.
/// Der Ablauf hängt nur am Tick, zwei Läufe zeigen also dieselbe Szene.
/// </summary>
internal sealed class TrialScript : RunScript
{
    private readonly string _dir;

    public TrialScript(Main main, string dir) : base(main) => _dir = dir;

    public override string? DefaultLanguage => "de";

    public override void Prepare()
    {
        Main.Combat.GodMode = true;
        Main.Combat.SpawningEnabled = false;
        System.IO.Directory.CreateDirectory(_dir);
    }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        packets[0] = new PlayerInputPacket { Tick = t, Primary = t is > 60 and < 150 ? 1f : 0f };
        packets[1] = new PlayerInputPacket { Tick = t };
        return true;
    }

    public override void Check(uint t)
    {
        var c = Main.Combat;
        c.Drops.Clear();
        var v = Main.VehicleSnapForTest();
        switch (t)
        {
            case 40:
                for (int k = 0; k < 40; k++)
                {
                    float a = k * 2.4f, r = 8f + k * 0.35f;
                    c.Enemies.Spawn(v.Pos + v.Forward * 10f + new System.Numerics.Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, k % 6 == 0 ? EnemyArchetype.Elite : EnemyArchetype.Gnome, IceFlavor.Pistachio);
                }
                break;
            case 70: Main.Vehicle.Model.StartTurbo(1.5f); break;
            case 110: Shot("turbo"); c.Enemies.Clear(); break;
            case 200: Main.ExplosionForTest(new Vector3(v.Pos.X + 7f, 0.3f, v.Pos.Y - 4f), 6f); break;
            case 202: Shot("explosion_1_einschlag"); break;
            case 210: Shot("explosion_2_ring"); break;
            case 226: Shot("explosion_3_nachwirkung"); break;
            case 260:
                if (NetSession.Biome == BiomeId.Camping) Main.Vehicle.Teleport(new Vector3(100f, 0.3f, 60f), 0f, 0f);
                else if (NetSession.Biome == BiomeId.Harbour) Main.Vehicle.Teleport(new Vector3(60f, 0.6f, -60f), -1.57f, 0f);
                break;
            case 320:
                if (NetSession.Biome is BiomeId.Camping or BiomeId.Harbour) Shot("wasser");
                GD.Print($"VERSUCH-BILDER OK: {_dir}");
                Main.GetTree().Quit(0);
                break;
        }
    }

    private void Shot(string name) => Main.GetViewport().GetTexture().GetImage().SavePng($"{_dir}/{name}.png");
}
