using System.Linq;
using Godot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Durchspiel-Test fürs Onboarding (Aufgabe 3.12): <c>godot --headless --path game -- --hof-test</c>.
/// Fahrer driftet durch die Kartons, Schütze schleudert ein Fass auf den Schalter, beide bedienen den ersten Kunden
/// (Sorte wechseln, treffen; seit 11.12.2026), beide hupen, ab durchs Tor.
/// </summary>
internal sealed class HofScript : RunScript
{
    private const uint End = 600;
    private bool _gateClosedOk, _timeStoodOk, _leftOk;
    private uint _leftTick;
    private readonly string? _captureDir;

    public HofScript(Main main) : base(main)
    {
        _captureDir = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?.Substring("--capture=".Length);
    }

    private static System.Numerics.Vector2 Local(float x, float z) => Courtyard.Center + new System.Numerics.Vector2(x, z);

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        var hof = Main.Director.Hof;
        var v = Main.Vehicle;
        if (t == 1) { Main.UpdateSoloForTest(); Main.StartHofForTest(); }
        var p1 = new PlayerInputPacket { Tick = t };
        var p2 = new PlayerInputPacket { Tick = t, AimWorldXZ = new System.Numerics.Vector2(v.GlobalPosition.X, v.GlobalPosition.Z - 8f) };

        // Fahrer: anfahren, dann mit Lenkeinschlag durch die Barriere driften.
        if (t < 140 && !hof.Drifted)
        {
            p1.Primary = 1f;
            if (t > 25) { p1.Buttons |= InputButtons.Drift; p1.StickLeft = new System.Numerics.Vector2(0.4f, 0f); }
        }
        // Schütze: übt im Hof mit dem Softeis-Werfer (muss feuern, auch ohne Gegner).
        if (t is >= 30 and < 90) p2.Primary = 1f;
        // Schütze: nächstes Fass packen, auf den Schalter zielen und loslassen.
        if (hof.Drifted && !hof.SwitchHit && t < 400)
        {
            var sw = Courtyard.SwitchPos;
            if (!_placed)
            {
                // Fahrer parkt in Wurfweite zum Schalter (der Test prüft den Wurf, nicht das Einparken).
                _placed = true;
                v.Teleport(new Vector3(Local(8f, -12f).X, 0.3f, Local(8f, -12f).Y), 0f, 0f);
            }
            var hooks = Main.Hooks;
            if (_ram)
            {
                // Variante --hof-ramme: Fass packen, mit Ladung lange halten (Stoßstange), dann auf den Schalter fahren.
                if (!hooks.Controller.HasBumperBomb && !_bumperPlaced)
                {
                    _holdTicks++;
                    if (hooks.CarriedCount == 0)
                    {
                        if (_holdTicks % 40 < 12) p2.Secondary = 1f;
                        p2.AimWorldXZ = NearestBarrel(v.GlobalPosition);
                    }
                    else if (hooks.Controller.State != HookState.Pulling)
                    {
                        p2.Secondary = 1f; // halten, bis das Fass an der Stoßstange sitzt
                        p2.AimWorldXZ = new System.Numerics.Vector2(v.GlobalPosition.X, v.GlobalPosition.Z - 12f);
                    }
                }
                else
                {
                    if (!_bumperPlaced)
                    {
                        _bumperPlaced = true;
                        v.Teleport(new Vector3(sw.X, 0.3f, sw.Y + 12f), 0f, 0f);
                    }
                    p1.Primary = 1f;
                }
            }
            else
            {
                // Erst packen (Fass kommt aufs Dach), dann auf den Schalter zielen und kurz drücken: der Wurf landet dort.
                _holdTicks++;
                bool carrying = hooks.CarriedCount > 0 && hooks.Controller.State != HookState.Pulling;
                p2.AimWorldXZ = carrying ? sw : NearestBarrel(v.GlobalPosition);
                if (_holdTicks % 30 < 8) p2.Secondary = 1f;
            }
        }
        // Erste Bestellung: Wagen vor den Kunden, Schütze wechselt die Sorte und wirft.
        if (hof.SwitchHit && hof.HasOrder && !hof.Served)
        {
            var c = Courtyard.CustomerPos;
            if (!_orderPlaced)
            {
                _orderPlaced = true;
                v.Teleport(new Vector3(c.X, 0.3f, c.Y + 9f), 0f, 0f);
            }
            p2.AimWorldXZ = c;
            if (Main.Combat.Flavor != Main.Combat.PracticeWants) { if (t % 4 == 0) p2.Buttons |= InputButtons.Flavor; }
            else p2.Primary = 1f;
        }
        if (hof.ReadyToHonk && !hof.Honked && t % 30 == 0)
        {
            p1.Buttons |= InputButtons.Horn;
            p2.Buttons |= InputButtons.Horn;
        }
        if (hof.GateOpen && hof.Active && _gateTick == 0)
        {
            _gateTick = t;
            v.Teleport(new Vector3(0f, 0.3f, Courtyard.GateZ + 8f), 0f, 6f);
        }
        if (hof.GateOpen && hof.Active) p1.Primary = 1f;
        packets[0] = p1;
        packets[1] = p2;
        return true;
    }

    private bool _shotOk, _bumperPlaced;
    private readonly bool _ram = OS.GetCmdlineUserArgs().Contains("--hof-ramme");
    private int _holdTicks;
    private bool _placed, _orderPlaced;
    private uint _gateTick;

    private System.Numerics.Vector2 NearestBarrel(Vector3 from)
    {
        var best = new System.Numerics.Vector2(from.X, from.Z);
        float bd = float.MaxValue;
        foreach (var n in Main.GetTree().GetNodesInGroup(ZweiAmSteuer.World.BreakableProp.HookableGroup))
            if (n is ZweiAmSteuer.World.BreakableProp { IsBroken: false } p && p.GlobalPosition.Z > 300f)
            {
                float d = p.GlobalPosition.DistanceTo(from);
                if (d < bd) { bd = d; best = new System.Numerics.Vector2(p.GlobalPosition.X, p.GlobalPosition.Z); }
            }
        return best;
    }

    public override void Check(uint t)
    {
        var hof = Main.Director.Hof;
        var v = Main.Vehicle;
        if (t % 30 == 0)
            GD.Print($"  t={t} pos={v.GlobalPosition.Round()} drift={v.Model.IsDrifting} hof: drift={hof.Drifted} schalter={hof.SwitchHit} bestellung={hof.Served} hupe={hof.Honked} aktiv={hof.Active} wuerfe={Main.Hooks.Throws} uhr={Main.Director.Time:0.0}");
        if (_captureDir != null && t is 20 or 100 or 230)
            Main.GetViewport().GetTexture().GetImage().SavePng($"{_captureDir}/hof_{t:000}.png");
        if (t == 20) _gateClosedOk = !hof.GateOpen && hof.Active && v.GlobalPosition.Z > Courtyard.GateZ;
        if (hof.Active && Main.Combat.Projectiles.Count > 0) _shotOk = true;
        if (hof.Active) _timeStoodOk = Main.Director.Time == 0f && Main.Combat.Enemies.Count == 0;
        if (!hof.Active && t > 1 && _leftTick == 0) { _leftTick = t; _leftOk = (new Vector2(v.GlobalPosition.X, v.GlobalPosition.Z) - StartOf()).Length() < 30f; }
        bool done = _leftTick > 0 && t >= _leftTick + 90;
        if (!done && t < End) return;
        bool clockOk = Main.Director.Time > 1f;
        // Hof-Bestellung: geliefert, aber nicht in der Statistik der Runde, und der Kunde ist weg.
        bool orderOk = hof.HasOrder && hof.Served && Main.Combat.Report.OrdersServed == 0 && Main.Combat.Customers.Count == 0;
        bool ok = _gateClosedOk && _timeStoodOk && hof.Drifted && hof.SwitchHit && orderOk && hof.Honked && _leftOk && clockOk && _shotOk;
        string report = $"tor-zu={_gateClosedOk} uhr-steht={_timeStoodOk} drift={hof.Drifted} schalter={hof.SwitchHit} bestellung={orderOk} hupe={hof.Honked} raus={_leftOk} uhr-laeuft={clockOk} schuss={_shotOk} ticks={t}";
        if (ok) GD.Print($"HOF-TEST OK: {report}");
        else GD.PrintErr($"HOF-TEST FEHLER: {report}");
        Main.GetTree().Quit(ok ? 0 : 1);
    }

    /// <summary>Start der Arena im gebauten Biom (Strand an der Wasserkante).</summary>
    private static Vector2 StartOf()
    {
        var p = ZweiAmSteuer.Core.World.Biomes.ArenaStart(ZweiAmSteuer.Net.NetSession.Biome);
        return new Vector2(p.X, p.Y);
    }
}
