using System.Linq;
using Godot;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Stats;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Boot;

/// <summary>Automatische Testläufe: Smoke-Test (CI), Benchmark (1.11), Netz-Smoke-Test mit zwei Prozessen (1.15).</summary>
public partial class Main
{
    /// <summary>
    /// Fahrskript für den headless Smoke-Test: Gas durch einen Zaun, Drift mit Turbo, Dachsprung mit
    /// Bestätigung durch Spieler 2 (Rollentausch), Fahrt in eine Katapult-Zone; dabei laufen Gegner, Waffen und Drops mit.
    /// Woche 3: Kartenwahl mit Teamgeist, Sonderkarte mit Doppel-Hupe, Lieferstopp mit Rollentausch, Texte DE/EN.
    /// Prüft außerdem Core-Bibliothek und 60-Hz-Takt.
    /// </summary>
    private sealed class SmokeScript
    {
        private const uint End = 760;
        private readonly Main _main;
        private Vector3 _start;
        private bool _turboOk, _jumpOk, _swapOk, _launchOk, _movedOk;
        private bool _draftOpened, _teamSpiritOk, _grenadeOk, _stopSwapOk, _bossOk, _flameOk, _ordersOk, _beachOk;
        private int _tipsBefore;
        private int _driverBeforeStop;
        private float _maxDistance;

        private readonly string? _captureDir;

        public SmokeScript(Main main)
        {
            _main = main;
            // Optional: --capture=<Ordner> speichert Bildschirmfotos (nur mit Grafik, nicht headless).
            string? arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="));
            _captureDir = arg?.Substring("--capture=".Length);
        }

        public void Fill(uint t, PlayerInputPacket[] packets)
        {
            var p1 = new PlayerInputPacket { Tick = t };
            var p2 = new PlayerInputPacket { Tick = t };
            if (t == 1) _start = _main.Vehicle.GlobalPosition;

            if (t < 180) p1.Primary = 1f;
            else if (t < 290) { p1.Primary = 1f; p1.StickLeft = new System.Numerics.Vector2(0.7f, 0f); p1.Buttons |= InputButtons.Drift; }
            else if (t < 330) p1.Primary = 1f;
            else if (t < 335) { p1.Primary = 1f; p1.Buttons |= InputButtons.Swap; }
            else if (t >= 340 && t < 345) { p1.Primary = 1f; p2.Buttons |= InputButtons.Swap; }
            else if (t < 400) p1.Primary = 1f;
            else if (t == 420) _main.Vehicle.Teleport(new Vector3(0f, 0.1f, -150f), 0f, 18f);
            if (t >= 400) p2.Primary = 1f; // Spieler 2 fährt jetzt
            if (t is >= 120 and < 130) p2.Secondary = 1f; // Schütze packt ein Fass (Soft-Lock) und schleudert es
            if (t == 465) { p1.Buttons |= InputButtons.Drift; p2.Buttons |= InputButtons.Drift; } // beide wählen Karte 1
            if (t == 490) p1.Buttons |= InputButtons.Horn;
            if (t == 492) p2.Buttons |= InputButtons.Horn; // Doppel-Hupe zündet die Sonderkarte

            packets[0] = p1;
            packets[1] = p2;
        }

        public void Check(uint t)
        {
            var v = _main.Vehicle;
            if (t % 60 == 0)
                GD.Print($"  t={t} pos={v.GlobalPosition.Round()} tempo={v.Model.Speed * 3.6f:0} km/h drift={v.Model.IsDrifting} turbo={v.Model.IsTurbo} sprung={v.RoofJump.State}");
            if (_captureDir != null && t is 150 or 250 or 300 or 360 or 470 or 520 or 560 or 690 or 750)
                _main.GetViewport().GetTexture().GetImage().SavePng($"{_captureDir}/smoke_{t:000}.png");
            if (t is >= 292 and <= 300 && v.Model.IsTurbo) _turboOk = true;
            if (t is >= 341 and <= 345 && v.RoofJump.IsJumping) _jumpOk = true;
            if (t < 420) _maxDistance = Mathf.Max(_maxDistance, (v.GlobalPosition - _start).Length());
            if (t == 400)
            {
                _swapOk = _main.Seats.DriverPeer == PeerTwo;
                _movedOk = _maxDistance > 30f;
            }
            if (t > 420 && v.Launches > 0) _launchOk = true;

            var m = _main;
            if (t == 450) m._combat.Resources.AddXp(m._combat.Resources.XpToNext); // Level-up erzwingen
            if (t is > 450 and < 465 && m._draft.Active) _draftOpened = true;
            if (t == 470) _teamSpiritOk = !m._draft.Active && m._draft.LastResolution == DraftResolution.TeamSpirit && m._pool.Cards.Where((c, i) => m._pool.TakenCount(i) > 0).Any();
            if (t == 480)
            {
                int grenade = Enumerable.Range(0, m._pool.Count).First(i => m._pool[i].Special == SpecialEffect.HolyGrenade);
                m._special.Load(grenade, SpecialEffect.HolyGrenade);
            }
            if (t == 505)
            {
                // Eissorten und Bestellungen: ein Kunde und ein Trupp farbiger Mützen im Bild.
                var here = new System.Numerics.Vector2(v.GlobalPosition.X, v.GlobalPosition.Z);
                m._combat.Customers.Spawn(here + new System.Numerics.Vector2(-9f, 6f), ZweiAmSteuer.Core.Combat.IceFlavor.Pistachio);
                for (int k = 0; k < 9; k++)
                    m._combat.Enemies.Spawn(here + new System.Numerics.Vector2(-6f + k * 1.4f, -8f), cap: ZweiAmSteuer.Core.Combat.IceFlavors.FromIndex(k / 3));
            }
            if (t == 520)
            {
                // Strandpromenade (3.8): je ein Schirm, Sonnencreme-Fass und Sandburg zerbrechen.
                _tipsBefore = m._director.Tips;
                foreach (var kind in new[] { ZweiAmSteuer.World.PropKind.Umbrella, ZweiAmSteuer.World.PropKind.Sunscreen, ZweiAmSteuer.World.PropKind.Sandcastle })
                    ZweiAmSteuer.World.ArenaBuilder.Props.First(p => IsInstanceValid(p) && !p.IsBroken && p.Kind == kind).Break(new Vector3(12f, 0f, 0f));
                _beachOk = m._combat.Projectiles.Items.ToArray().Any(p => p.Kind == ZweiAmSteuer.Core.Combat.ProjectileKind.Umbrella);
            }
            if (t == 530 && _captureDir != null)
            {
                // Nur fürs Bildschirmfoto: an den Strand, Blick zur Promenade, frische Sonnencreme-Spur.
                v.Teleport(new Vector3(-88f, 0.3f, 52f), Mathf.Pi / 2f, 0f);
                m._combat.SpillSunscreen(new System.Numerics.Vector2(-96f, 50f), new System.Numerics.Vector2(-1f, 0.3f));
            }
            if (t == 522)
                _beachOk &= m._combat.Hazards.Items.ToArray().Any(h => h.Kind == ZweiAmSteuer.Core.Combat.HazardKind.Sunscreen)
                            && m._director.Tips >= _tipsBefore + ZweiAmSteuer.Core.Combat.CombatWorld.SandcastleTips;
            if (t == 495) _grenadeOk = m._special.Running == SpecialEffect.HolyGrenade && m._combat.InvulnerableTime > 0f;
            if (t == 600)
            {
                var pos = new System.Numerics.Vector2(v.GlobalPosition.X, v.GlobalPosition.Z);
                m._director.SkipAhead(170f, pos, m._runRng, m._combat.ArenaHalfExtent); // Lieferstopp 1 öffnet bei 2:45
            }
            if (t == 605)
            {
                _driverBeforeStop = m._seats.DriverPeer;
                v.Teleport(new Vector3(m._director.ZonePos.X, 0.3f, m._director.ZonePos.Y), 0f, 0f);
            }
            if (t == 700) _stopSwapOk = m._director.Phase == StopPhase.Open && m._director.SwappedThisStop && m._seats.DriverPeer != _driverBeforeStop;
            if (t == 680)
            {
                // Phase 3: Boss vor das Fahrzeug, Flammenwaffel über Karten (Evolution) freischalten.
                m._combat.SpawnBoss(1, m.VehicleSnap(0f));
                ref var crab = ref m._combat.Enemies[m._combat.Enemies.Count - 1];
                crab.Pos = new System.Numerics.Vector2(v.GlobalPosition.X + 11f, v.GlobalPosition.Z + 5f); // im Bild, für den Screenshot
                foreach (string id in new[] { "waffelrad_plus", "waffelrad_plus", "waffelrad_plus", "waffelrad_plus", "turbo_modul", "flammenwaffel" })
                    m._pool.Take(m._pool.IndexOf(id), m._combat.Stats);
            }
            if (t == 750)
            {
                _bossOk = m._combat.BossAlive && m._renderer.GetChildren().Any(c => c.Name.ToString().StartsWith("Krabbe"));
                _ordersOk = m._renderer.GetNode<Node3D>("Kunde0").Visible && m._combat.Enemies.Items.ToArray().Any(e => e.Cap != ZweiAmSteuer.Core.Combat.IceFlavor.None);
                _flameOk = m._combat.Hazards.Items.ToArray().Any(h => h.Kind == ZweiAmSteuer.Core.Combat.HazardKind.Fire);
            }
            if (t < End) return;

            var stat = new ModifiableStat(10f);
            stat.AddModifier(new StatModifier(StatModifierKind.PercentAdditive, 1f, "smoke"));
            bool coreOk = Mathf.IsEqualApprox(stat.Value, 20f);
            // GDD 15.1: fester 60-Hz-Takt. Godot-Standard, steht daher nicht in project.godot.
            bool tickOk = Engine.PhysicsTicksPerSecond == 60;

            var combat = _main._combat;
            bool smashOk = v.PropsBroken > 0;
            bool ramOk = combat.TotalRamHits > 0;
            bool hookOk = _main._hookSystem.Throws > 0;
            bool killOk = combat.Resources.Kills > 0 && combat.Resources.Xp + combat.Resources.Level > 1;
            bool cardsOk = _main._pool.Count == 28;
            string de = Loc.T("LANGUAGE");
            Loc.Toggle();
            string en = Loc.T("LANGUAGE");
            Loc.Toggle();
            bool textOk = Loc.Loaded && de != en;
            bool timerOk = _main._director.Time > 170f && _main._director.TimeLeft < RunDirector.RunLength;
            string end = _main.EndText();
            bool reportOk = combat.Report.TotalKills == combat.Resources.Kills && combat.Report.Swaps > 0 && combat.Report.TeamSpirit > 0
                            && end.Contains(combat.Report.TotalKills.ToString()) && !end.Contains('{');
            bool chefOk = _main._chef.LineSeq > 0 && _main.ChefText().Length > 0 && !_main.ChefText().Contains('{');
            bool sfxOk = _main._sfx.LoadedFiles == System.Enum.GetValues<ZweiAmSteuer.Run.SfxId>().Length;
            bool phase3 = _bossOk && _flameOk && _ordersOk && sfxOk && _beachOk;
            bool week3 = phase3 && cardsOk && _draftOpened && _teamSpiritOk && _grenadeOk && _stopSwapOk && textOk && timerOk && reportOk && chefOk;
            bool ok = coreOk && tickOk && _turboOk && _jumpOk && _swapOk && _launchOk && _movedOk && smashOk && ramOk && killOk && hookOk && week3;
            string report = $"core={coreOk} takt60={tickOk} turbo={_turboOk} dachsprung={_jumpOk} tausch={_swapOk} " +
                            $"katapult={_launchOk} gefahren={_movedOk} zerlegt={v.PropsBroken} gerammt={combat.TotalRamHits} " +
                            $"haken-wurf={hookOk} erledigt={combat.Resources.Kills} level={combat.Resources.Level} hp={combat.Resources.Hp:0} gegner={combat.Enemies.Count} " +
                            $"karten={cardsOk} kartenwahl={_draftOpened} teamgeist={_teamSpiritOk} handgranate={_grenadeOk} lieferstopp-tausch={_stopSwapOk} " +
                            $"texte-de-en={textOk} timer={timerOk} endstatistik={reportOk} chefin={chefOk} boss={_bossOk} flammenwaffel={_flameOk} kunden={_ordersOk} sfx={sfxOk} strand={_beachOk} rammanteil={combat.Report.RamShare:P0}";
            if (ok) GD.Print($"SMOKE-TEST OK: {t} Physik-Frames. {report}");
            else GD.PrintErr($"SMOKE-TEST FEHLER: {report}");
            _main.GetTree().Quit(ok ? 0 : 1);
        }
    }

    /// <summary>
    /// Performance-Messung (Aufgabe 1.11): <c>--benchmark</c> hält 300 Gegner, das Fahrzeug fährt Kreise und schießt,
    /// nach 20 s wird die Kampf-Rechenzeit pro Tick und die Bildrate ausgegeben.
    /// </summary>
    private sealed class Benchmark
    {
        private const uint Warmup = 120;
        private const uint End = Warmup + 1200;
        private readonly Main _main;
        private readonly System.Collections.Generic.List<double> _samples = new();
        private double _fpsSum;
        private double _physicsSum;
        private double _physicsMax;
        private int _fpsCount;
        private int _minEnemies = int.MaxValue;

        public Benchmark(Main main) => _main = main;

        public void Fill(uint t, PlayerInputPacket[] packets)
        {
            packets[0] = new PlayerInputPacket { Tick = t, Primary = 0.8f, StickLeft = new System.Numerics.Vector2(0.45f, 0f) };
            packets[1] = new PlayerInputPacket { Tick = t, Primary = 1f };
        }

        public void Record(double ms)
        {
            if (_main._tick <= Warmup) return;
            _samples.Add(ms);
            _minEnemies = System.Math.Min(_minEnemies, _main._combat.Enemies.Count);
            _fpsSum += Engine.GetFramesPerSecond();
            // Ganzer Physik-Frame (Engine-Physik plus alle _PhysicsProcess), zum Vergleich Godot-Physik gegen Jolt.
            double phys = Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0;
            _physicsSum += phys;
            _physicsMax = System.Math.Max(_physicsMax, phys);
            _fpsCount++;
        }

        public void Check(uint t)
        {
            string? cap = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?.Substring("--capture=".Length);
            if (cap != null && t is 400 or 900)
                _main.GetViewport().GetTexture().GetImage().SavePng($"{cap}/bench_{t}.png");
            if (t < End) return;
            _samples.Sort();
            double avg = _samples.Average();
            double p99 = _samples[(int)(_samples.Count * 0.99)];
            double max = _samples[^1];
            GD.Print($"BENCHMARK: {_samples.Count} Ticks, Gegner min {_minEnemies}, Kampf-Tick Ø {avg:0.000} ms, " +
                     $"p99 {p99:0.000} ms, max {max:0.000} ms, Physik-Frame Ø {_physicsSum / System.Math.Max(1, _fpsCount):0.000} ms " +
                     $"(max {_physicsMax:0.00} ms, {ProjectSettings.GetSetting("physics/3d/physics_engine")}), FPS Ø {_fpsSum / System.Math.Max(1, _fpsCount):0}");
            _main.GetTree().Quit(0);
        }
    }

    /// <summary>
    /// Netz-Smoke-Test (Aufgaben 1.13–1.15) mit zwei Prozessen über ENet auf localhost:
    /// <c>godot --headless --path game -- --net-smoke-host --host --port=24690</c> und
    /// <c>godot --headless --path game -- --net-smoke-guest --join=127.0.0.1 --port=24690</c>, optional mit
    /// <c>--net-latency=100</c>. Ablauf: Host fährt, Gast schießt; Gast fragt Tausch an, Host bestätigt; Gast fährt
    /// (Vorhersage); erzwungenes Level-up, beide wählen dieselbe Karte (Teamgeist über das Netz).
    /// Jeder Prozess prüft seine Seite und endet mit 0 (OK) oder 1.
    /// </summary>
    private sealed class NetSmoke
    {
        private const uint End = 560;
        private const uint LobbyTimeoutTicks = 60 * 40;
        private readonly Main _main;
        private readonly bool _host;
        private static uint s_lobbyTicks;
        private bool _finished;
        private bool _sawGuestDriver, _sawDraft, _teamSpirit;
        private Vector3 _posAtGuestStart;
        private float _guestDriveDistance;
        private int _maxReceived;

        /// <summary><c>--net-drop=T</c>: der Gast kappt bei Tick T die Verbindung und muss zurückfinden (C-15).</summary>
        private readonly uint _dropAt;
        private bool _dropped;

        private NetSmoke(Main main, bool host)
        {
            _main = main;
            _host = host;
            string? a = OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--net-drop="));
            if (a != null) uint.TryParse(a["--net-drop=".Length..], out _dropAt);
        }

        public void MaybeDrop(uint t)
        {
            if (_host || _dropAt == 0 || _dropped || t < _dropAt) return;
            _dropped = true;
            GD.Print($"  [Gast] t={t} kappt die Verbindung (Test Wiederverbinden)");
            NetSession.DropForTest();
        }

        public static NetSmoke? Create(Main main, string[] args)
        {
            if (args.Contains("--net-smoke-host")) return new NetSmoke(main, true);
            if (args.Contains("--net-smoke-guest")) return new NetSmoke(main, false);
            return null;
        }

        /// <summary>Vor dem Handshake (lokaler Modus): Gast verbindet erneut, falls der Host noch nicht lauscht.</summary>
        public void Lobby(uint tick)
        {
            if (_main._mode != SessionMode.Local) return;
            s_lobbyTicks++;
            if (!_host && NetSession.Transport == null && s_lobbyTicks % 60 == 0)
                NetSession.JoinEnet(JoinAddress(), PortArg());
            if (s_lobbyTicks > LobbyTimeoutTicks) Finish("keine Verbindung");
        }

        private static int PortArg()
        {
            string? a = OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--port="));
            return a != null && int.TryParse(a["--port=".Length..], out int p) ? p : EnetTransport.DefaultPort;
        }

        public PlayerInputPacket Local(uint t)
        {
            var p = new PlayerInputPacket { Tick = t };
            if (_host)
            {
                if (t < 120) p.Primary = 1f;                            // Host fährt
                if (t is >= 170 and < 174) p.Buttons |= InputButtons.Swap; // bestätigt den Tausch
                if (t >= 230) p.Primary = 1f;                           // jetzt Schütze: feuern
                if (t == 470) p.Buttons |= InputButtons.Drift;          // Karte 1 wählen
            }
            else
            {
                if (t < 120) p.Primary = 1f;                            // Gast schießt
                if (t is >= 140 and < 144) p.Buttons |= InputButtons.Swap; // fragt Tausch an
                if (t is >= 230 and < 430) { p.Primary = 1f; p.StickLeft = new System.Numerics.Vector2(0.3f, 0f); } // Gast fährt
                if (t == 470) p.Buttons |= InputButtons.Drift;          // Karte 1 wählen
            }
            p.AimWorldXZ = new System.Numerics.Vector2(_main._vehicle.GlobalPosition.X + 8f, _main._vehicle.GlobalPosition.Z);
            return p;
        }

        public void Check(uint t)
        {
            if (_finished || _main._mode == SessionMode.Local) return;
            var m = _main;
            if (m._seats.DriverPeer == PeerTwo)
            {
                if (!_sawGuestDriver) _posAtGuestStart = m._vehicle.GlobalPosition;
                _sawGuestDriver = true;
                _guestDriveDistance = Mathf.Max(_guestDriveDistance, (m._vehicle.GlobalPosition - _posAtGuestStart).Length());
            }
            if (m._draft.Active) _sawDraft = true;
            if (m._draft.Round > 0 && m._draft.LastResolution == DraftResolution.TeamSpirit) _teamSpirit = true;
            _maxReceived = System.Math.Max(_maxReceived, _host ? m._remote.Received : m._snapshotsReceived);
            if (_host && t == 440) m._combat.Resources.AddXp(m._combat.Resources.XpToNext); // Level-up erzwingen
            if (t % 60 == 0)
                GD.Print($"  [{(_host ? "Host" : "Gast")}] t={t} fahrer=P{m._seats.DriverPeer} pos={m._vehicle.GlobalPosition.Round()} " +
                         $"empfangen={_maxReceived} kartenwahl={m._draft.Active} {m.NetHudText().Replace('\n', ' ')}");
            if (t >= End) Finish("Ende");
        }

        /// <summary>Auswerten und beenden (am Ende oder wenn die Gegenseite schon fertig ist).</summary>
        public void Finish(string why)
        {
            if (_finished) return;
            _finished = true;
            var m = _main;
            bool receivedOk = _maxReceived > (_host ? 250 : 120);
            bool drove = _sawGuestDriver && _guestDriveDistance > 10f;
            bool predictionOk = _host || m._correctionAvg < 1.0f;
            bool reconnectOk = _dropAt == 0 || m._reconnects == 1;
            bool ok = receivedOk && drove && _sawDraft && _teamSpirit && predictionOk && reconnectOk;
            string report = $"[{(_host ? "Host" : "Gast")}] grund={why} empfangen={_maxReceived} gast-faehrt={_sawGuestDriver} " +
                            $"strecke-gast={_guestDriveDistance:0.0} m kartenwahl={_sawDraft} teamgeist={_teamSpirit} " +
                            $"korrektur-schnitt={m._correctionAvg:0.000} m rewind={m._lag.Compensated} wiederverbunden={m._reconnects}";
            if (ok) GD.Print($"NET-SMOKE OK {report}");
            else GD.PrintErr($"NET-SMOKE FEHLER {report}");
            NetSession.Close(silent: true);
            m.GetTree().Quit(ok ? 0 : 1);
        }
    }

    /// <summary>
    /// Endbildschirm-Test (Bot-Test 05.12.2026): <c>--ende-test</c> spult wie der Fenster-Bot mit F7 bis zum Rundenende,
    /// <c>--ende-test --ende-wrack</c> zerlegt den Wagen im Final-Sprint. Danach kommen weitere F7-Drücke und Banner.
    /// Erwartet: Der Endtext steht auch Sekunden später noch, die Simulation steht, die Physik läuft weiter.
    /// </summary>
    private sealed class EndScript
    {
        private const uint SkipFrom = 30, SkipEvery = 10, Skips = 16, Settle = 300;
        private readonly Main _main;
        private readonly bool _wreck;
        private uint _endTick;
        private float _timeAtEnd;
        private int _f7Sent;

        public EndScript(Main main, bool wreck)
        {
            _main = main;
            _wreck = wreck;
        }

        public void Fill(uint t, PlayerInputPacket[] packets)
        {
            // Niemand fährt, wie im Bot-Lauf.
            packets[0] = new PlayerInputPacket { Tick = t };
            packets[1] = new PlayerInputPacket { Tick = t };
        }

        private void PressF7()
        {
            var down = new InputEventKey { PhysicalKeycode = Key.F7, Pressed = true };
            _main._UnhandledInput(down);
            _f7Sent++;
        }

        public void Check(uint t)
        {
            var m = _main;
            // Variante Feierabend: unverwundbar, damit die Runde über die Zeit endet und nicht vorher als Wrack.
            if (t == 1) m._combat.GodMode = !_wreck;
            // F7 wie im Bot: 16 Minuten vorspulen, auch noch nach Rundenende.
            if (t >= SkipFrom && (t - SkipFrom) % SkipEvery == 0 && _f7Sent < Skips)
            {
                // Variante Wrack: im Final-Sprint vor dem Rundenende auf HP 0.
                if (_wreck && m._director.FinalSprint && !m._combat.Resources.IsWrecked)
                    m._combat.Resources.TakeDamage(m._combat.Resources.MaxHp * 10f);
                PressF7();
            }
            if (_endTick == 0 && m._endAnnounced)
            {
                _endTick = t;
                _timeAtEnd = m._director.Time;
            }
            // Nach dem Ende: Banner aus anderen Quellen (wie Level, Bestellung, F7) dürfen den Endtext nicht ersetzen.
            if (_endTick != 0 && t == _endTick + 5) m._hud.Flash("Störbanner", 1.0);

            uint limit = SkipFrom + SkipEvery * Skips + Settle + 60;
            bool done = _endTick != 0 && _f7Sent >= Skips && t >= _endTick + Settle && t >= SkipFrom + SkipEvery * Skips + Settle;
            if (!done && t < limit) return;

            string head = _wreck ? Loc.T("WRECK") : Loc.F("RUN_DONE", m._director.Delivered);
            string banner = m._hud.BannerText;
            bool endedOk = _endTick != 0 && (_wreck ? m._combat.Resources.IsWrecked : m._director.Finished);
            bool bannerOk = banner.StartsWith(head) && banner == m.EndText();
            bool frozenOk = _endTick != 0 && m._director.Time == _timeAtEnd; // Simulation steht nach dem Ende (gewollt)
            bool aliveOk = t > _endTick + 200; // Physik-Takt läuft weiter, kein Hänger
            bool ok = endedOk && bannerOk && frozenOk && aliveOk;
            string report = $"variante={(_wreck ? "wrack" : "feierabend")} ende={endedOk} endtext={bannerOk} sim-steht={frozenOk} takt={aliveOk} " +
                            $"f7={_f7Sent} hp={m._combat.Resources.Hp:0} zeit={m._director.Time:0} banner=\"{banner.Split('\n')[0]}\"";
            if (ok) GD.Print($"ENDE-TEST OK: {t} Ticks. {report}");
            else GD.PrintErr($"ENDE-TEST FEHLER: {report}");
            m.GetTree().Quit(ok ? 0 : 1);
        }
    }

    /// <summary>
    /// Gamepad-Test (Bot-Test 05.12.2026): <c>--gamepad-test</c> steckt zwei virtuelle Gamepads an und spielt über den
    /// normalen Eingabeweg (<see cref="LocalInputReader"/>): Gas mit RT, Schießen mit RT des Schützen, Rollentausch mit B,
    /// Pause mit Start, Neustart nur nach Bestätigung, fremdes Pad wirkungslos, dann Gamepad 2 abstecken und wieder
    /// anstecken (beides pausiert mit Hinweis, Start setzt fort).
    /// </summary>
    private sealed class GamepadScript
    {
        private const uint End = 420;
        private readonly Main _main;
        private readonly VirtualPads _pads = new();
        private bool _assignOk, _driveOk, _fireOk, _swapOk, _pauseOk, _restartOk, _foreignOk, _unplugOk, _replugOk, _secondDriverOk;
        private Vector3 _start, _afterSwap;
        private int _shotsBefore;

        public GamepadScript(Main main) => _main = main;

        public void Check(uint t)
        {
            var m = _main;
            if (t == 1)
            {
                _pads.Connect(0);
                _pads.Connect(1);
                Pads.Source = _pads;
                m.AssignDevices();
                _assignOk = m._devices[0] == InputDevice.Pad(0) && m._devices[1] == InputDevice.Pad(1) && !m._solo && m._seats.DriverPeer == PeerOne;
                _start = m.Vehicle.GlobalPosition;
                _shotsBefore = m._combat.SoftServeShots;
            }
            // Fahrer (Gamepad 1) gibt Gas, Schütze (Gamepad 2) feuert.
            _pads.SetAxis(0, JoyAxis.TriggerRight, t is >= 5 and < 200 ? 1f : 0f);
            // Ab Tick 260 fährt Gamepad 2 (nach dem Tausch), ebenfalls mit RT.
            _pads.SetAxis(1, JoyAxis.TriggerRight, t is >= 20 and < 80 or >= 260 and < 330 ? 1f : 0f);
            if (t == 120)
            {
                _driveOk = (m.Vehicle.GlobalPosition - _start).Length() > 10f;
                _fireOk = m._combat.SoftServeShots > _shotsBefore;
            }
            // Rollentausch: Fahrer bittet mit B, Schütze bestätigt mit B (Dachsprung).
            _pads.SetButton(0, JoyButton.B, t is >= 130 and < 135);
            _pads.SetButton(1, JoyButton.B, t is >= 140 and < 145);
            if (t == 260)
            {
                _swapOk = m._seats.DriverPeer == PeerTwo;
                _afterSwap = m.Vehicle.GlobalPosition;
            }
            if (t == 330) _secondDriverOk = (m.Vehicle.GlobalPosition - _afterSwap).Length() > 5f;
            if (t == 335)
            {
                // Start pausiert und setzt fort.
                var start = new InputEventJoypadButton { ButtonIndex = JoyButton.Start, Pressed = true, Device = 0 };
                m._UnhandledInput(start);
                bool paused = m._paused;
                m._UnhandledInput(start);
                _pauseOk = paused && !m._paused;
                // Ein drittes, nicht zugeordnetes Pad pausiert nicht.
                m._UnhandledInput(new InputEventJoypadButton { ButtonIndex = JoyButton.Start, Pressed = true, Device = 5 });
                _foreignOk = !m._paused;
                // Select einmal: nur Rückfrage, kein Neustart (die Szene liefe sonst neu und der Test bräche ab).
                m._UnhandledInput(new InputEventJoypadButton { ButtonIndex = JoyButton.Back, Pressed = true, Device = 0 });
                _restartOk = m._restartArmedUntilMs > 0 && m._hud.BannerText == Loc.T("RESTART_CONFIRM");
                m._restartArmedUntilMs = 0;
            }
            if (t == 340)
            {
                _pads.Disconnect(1);
                m.OnJoyConnectionChanged(1, false);
                _unplugOk = m._devices[0] == InputDevice.Pad(0) && m._devices[1] == InputDevice.KeyboardMouse
                            && m._hud.BannerText.StartsWith("Gamepad 2 getrennt") && m._paused;
                Resume(m);
            }
            if (t == 360)
            {
                _pads.Connect(1);
                m.OnJoyConnectionChanged(1, true);
                _replugOk = m._devices[1] == InputDevice.Pad(1) && !m._solo && m._hud.BannerText.StartsWith("Gamepad 2 verbunden")
                            && m._paused;
                Resume(m);
            }
            if (t < End) return;

            Pads.Source = Pads.Real;
            bool ok = _assignOk && _driveOk && _fireOk && _swapOk && _secondDriverOk && _pauseOk && _foreignOk && _restartOk
                      && _unplugOk && _replugOk;
            string report = $"zuordnung={_assignOk} gas={_driveOk} schuss={_fireOk} tausch={_swapOk} fahrer2={_secondDriverOk} " +
                            $"pause={_pauseOk} fremdpad={_foreignOk} neustart-rueckfrage={_restartOk} " +
                            $"abstecken={_unplugOk} anstecken={_replugOk} schuesse={m._combat.SoftServeShots - _shotsBefore}";
            if (ok) GD.Print($"GAMEPAD-TEST OK: {t} Ticks. {report}");
            else GD.PrintErr($"GAMEPAD-TEST FEHLER: {report}");
            m.GetTree().Quit(ok ? 0 : 1);
        }

        /// <summary>Pause per Start von Gamepad 1 aufheben; während der Pause läuft dieses Skript nicht weiter.</summary>
        private static void Resume(Main m)
        {
            if (m._paused) m._UnhandledInput(new InputEventJoypadButton { ButtonIndex = JoyButton.Start, Pressed = true, Device = 0 });
        }
    }
}
