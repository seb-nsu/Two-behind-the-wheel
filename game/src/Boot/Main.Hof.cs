using System.Linq;
using Godot;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Boot;

public partial class Main
{
    /// <summary>
    /// Durchspiel-Test fürs Onboarding (Aufgabe 3.12): <c>godot --headless --path game -- --hof-test</c>.
    /// Fahrer driftet durch die Kartons, Schütze schleudert ein Fass auf den Schalter, beide hupen, ab durchs Tor.
    /// </summary>
    private sealed class HofScript
    {
        private const uint End = 600;
        private readonly Main _main;
        private bool _gateClosedOk, _timeStoodOk, _leftOk;
        private uint _leftTick;
        private readonly string? _captureDir;

        public HofScript(Main main)
        {
            _main = main;
            _captureDir = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?.Substring("--capture=".Length);
        }

        private static System.Numerics.Vector2 Local(float x, float z) => Courtyard.Center + new System.Numerics.Vector2(x, z);

        public void Fill(uint t, PlayerInputPacket[] packets)
        {
            var hof = _main._director.Hof;
            var v = _main.Vehicle;
            if (t == 1) { _main.UpdateSolo(); _main.StartHof(); }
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
                if (_ram)
                {
                    // Variante --hof-ramme: Fass an die Stoßstange (Haken halten), dann auf den Schalter fahren.
                    var hook = _main._hookSystem.Controller;
                    if (!hook.HasBumperBomb && !_bumperPlaced)
                    {
                        p2.Secondary = 1f;
                        p2.AimWorldXZ = NearestBarrel(v.GlobalPosition);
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
                    _holdTicks++;
                    if (_holdTicks < 14) p2.Secondary = 1f; else _pulling = true;
                    if (_holdTicks > 60) { _holdTicks = 0; _pulling = false; }
                    p2.AimWorldXZ = _pulling ? sw : NearestBarrel(v.GlobalPosition);
                }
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
        }

        private bool _shotOk, _bumperPlaced;
        private readonly bool _ram = OS.GetCmdlineUserArgs().Contains("--hof-ramme");
        private int _holdTicks;
        private bool _pulling, _placed;
        private uint _gateTick;

        private System.Numerics.Vector2 NearestBarrel(Vector3 from)
        {
            var best = new System.Numerics.Vector2(from.X, from.Z);
            float bd = float.MaxValue;
            foreach (var n in _main.GetTree().GetNodesInGroup(ZweiAmSteuer.World.BreakableProp.HookableGroup))
                if (n is ZweiAmSteuer.World.BreakableProp { IsBroken: false } p && p.GlobalPosition.Z > 300f)
                {
                    float d = p.GlobalPosition.DistanceTo(from);
                    if (d < bd) { bd = d; best = new System.Numerics.Vector2(p.GlobalPosition.X, p.GlobalPosition.Z); }
                }
            return best;
        }

        public void Check(uint t)
        {
            var hof = _main._director.Hof;
            var v = _main.Vehicle;
            if (t % 30 == 0)
                GD.Print($"  t={t} pos={v.GlobalPosition.Round()} drift={v.Model.IsDrifting} hof: drift={hof.Drifted} schalter={hof.SwitchHit} hupe={hof.Honked} aktiv={hof.Active} wuerfe={_main._hookSystem.Throws} uhr={_main._director.Time:0.0}");
            if (_captureDir != null && t is 20 or 100 or 230)
                _main.GetViewport().GetTexture().GetImage().SavePng($"{_captureDir}/hof_{t:000}.png");
            if (t == 20) _gateClosedOk = !hof.GateOpen && hof.Active && v.GlobalPosition.Z > Courtyard.GateZ;
            if (hof.Active && _main._combat.Projectiles.Count > 0) _shotOk = true;
            if (hof.Active) _timeStoodOk = _main._director.Time == 0f && _main._combat.Enemies.Count == 0;
            if (!hof.Active && t > 1 && _leftTick == 0) { _leftTick = t; _leftOk = v.GlobalPosition.Length() < 30f; }
            bool done = _leftTick > 0 && t >= _leftTick + 90;
            if (!done && t < End) return;
            bool clockOk = _main._director.Time > 1f;
            bool ok = _gateClosedOk && _timeStoodOk && hof.Drifted && hof.SwitchHit && hof.Honked && _leftOk && clockOk && _shotOk;
            string report = $"tor-zu={_gateClosedOk} uhr-steht={_timeStoodOk} drift={hof.Drifted} schalter={hof.SwitchHit} hupe={hof.Honked} raus={_leftOk} uhr-laeuft={clockOk} schuss={_shotOk} ticks={t}";
            if (ok) GD.Print($"HOF-TEST OK: {report}");
            else GD.PrintErr($"HOF-TEST FEHLER: {report}");
            _main.GetTree().Quit(ok ? 0 : 1);
        }
    }
}
