using Godot;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Vehicle;
using ZweiAmSteuer.Net;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Bilder zur Lesbarkeit im Kampf (11.12.2026): <c>--lesbar-bilder=ordner</c> (braucht ein Fenster, z. B. xvfb-run).
/// Eiswagen bzw. Limousine: Kunden mit Bestellblasen, Zwerge mit Mützen je Sorte, Sortenwahl unten, Sorte über der
/// Klappe, zwei Pings; danach die Krabbe mit Fadenkreuz am Rücken. Müllwagen (<c>--wagen=muell</c>): offene Tonne und
/// Teile am Wagen statt der Leiste.
/// </summary>
internal sealed class LesbarBilderScript : RunScript
{
    private readonly string _dir;
    private uint _bossAt;

    public LesbarBilderScript(Main main, string dir) : base(main) => _dir = dir;

    public override string? DefaultLanguage => "de";

    public override void Prepare()
    {
        Main.Combat.SpawningEnabled = false;
        Main.Combat.GodMode = true;
        System.IO.Directory.CreateDirectory(ProjectSettings.GlobalizePath(_dir));
        ZweiAmSteuer.UI.HudPresenter.ShowTech = false;
    }

    public override bool Fill(uint tick, PlayerInputPacket[] packets)
    {
        var at = Main.Vehicle.GlobalPosition;
        packets[0] = new PlayerInputPacket { Tick = tick };
        packets[1] = new PlayerInputPacket { Tick = tick, AimWorldXZ = new System.Numerics.Vector2(at.X - 9f, at.Z - 6f) };
        // Fahrer „Hier lang“, Schütze „Achtung“ auf seinen Zielpunkt; Schütze feuert kurz.
        if (tick is 100 or 101) packets[0].Buttons |= InputButtons.Ping;
        if (tick is 104 or 105) packets[1].Buttons |= InputButtons.PingDanger;
        if (tick is > 60 and < 140) packets[1].Primary = 1f;
        return true;
    }

    public override void Check(uint t)
    {
        var m = Main;
        var c = m.Combat;
        var at = new System.Numerics.Vector2(m.Vehicle.GlobalPosition.X, m.Vehicle.GlobalPosition.Z);
        bool garbage = NetSession.Vehicle == VehicleKind.GarbageTruck;
        if (t == 10)
        {
            c.Flavor = IceFlavor.Pistachio;
            c.Customers.Spawn(at + new System.Numerics.Vector2(10f, -6f), IceFlavor.Pistachio);
            c.Customers.Spawn(at + new System.Numerics.Vector2(-12f, 4f), IceFlavor.Strawberry);
            c.Customers.Spawn(at + new System.Numerics.Vector2(4f, 11f), IceFlavor.Blueberry);
            for (int i = 0; i < 12; i++)
                c.Enemies.Spawn(at + new System.Numerics.Vector2(-14f + (i % 6) * 2.2f, -12f - (i / 6) * 2.4f), cap: i % 4 == 3 ? IceFlavor.None : IceFlavors.FromIndex(i));
            if (garbage)
                c.SetReplicaBand(new[] { IceFlavor.Pistachio, IceFlavor.Blueberry, IceFlavor.Strawberry, IceFlavor.Pistachio }, 7, 1);
        }
        if (garbage && t is > 10 and < 126)
            c.SetReplicaBand(new[] { IceFlavor.Pistachio, IceFlavor.Blueberry, IceFlavor.Strawberry, IceFlavor.Pistachio }, 7, 1);
        if (t == 125) Save(garbage ? "01_muell_tonne" : $"01_sorten_pings_{NetSession.Vehicle}");
        if (t == 130 && garbage) { Done(); return; }
        if (t == 130)
        {
            c.Enemies.Clear();
            c.Customers.Clear();
            _bossAt = t;
            c.SpawnBoss(1, m.VehicleSnapForTest());
        }
        // Krabbe ins Bild rücken, Rücken zur Kamera: dort sitzt das Fadenkreuz.
        if (_bossAt > 0 && c.MainBossIndex() is >= 0 and var b)
        {
            ref var e = ref c.Enemies[b];
            e.Pos = at + new System.Numerics.Vector2(-2f, -8f);
            e.Heading = 0f;
        }
        if (_bossAt > 0 && t == _bossAt + 200)
        {
            Save($"02_boss_krabbe_{NetSession.Vehicle}");
            Done();
        }
    }

    private void Done()
    {
        GD.Print($"LESBAR-BILDER OK: ordner={ProjectSettings.GlobalizePath(_dir)}");
        Main.GetTree().Quit();
    }

    private void Save(string name) => Main.GetViewport().GetTexture().GetImage().SavePng($"{ProjectSettings.GlobalizePath(_dir)}/{name}.png");
}
