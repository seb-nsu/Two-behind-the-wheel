using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;
using Xunit.Abstractions;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

public class NetworkTests
{
    private readonly ITestOutputHelper _out;
    public NetworkTests(ITestOutputHelper output) => _out = output;

    private const float Dt = 1f / 60f;

    [Fact]
    public void Eingaben_kommen_redundant_und_geordnet_an()
    {
        var buf = new RemoteInputBuffer();
        var w = new ByteWriter();
        var sent = new List<PlayerInputPacket>();
        var got = new List<uint>();
        var drop = new DeterministicRandom(9);
        for (uint t = 1; t <= 300; t++)
        {
            sent.Add(new PlayerInputPacket { Tick = t, Primary = 1f, Buttons = t == 150 ? InputButtons.Swap : InputButtons.None });
            Protocol.WriteInputs(w, sent.TakeLast(Protocol.InputRedundancy).ToArray());
            if (drop.NextFloat() < 0.2f) continue; // 20 % Verlust
            var r = new ByteReader(w.Written);
            Assert.Equal(NetMessage.Inputs, (NetMessage)r.Byte());
            var into = new PlayerInputPacket[Protocol.InputRedundancy];
            int n = Protocol.ReadInputs(ref r, into);
            for (int i = 0; i < n; i++) buf.Add(into[i]);
            var p = buf.Next();
            got.Add(p.Tick);
        }
        // Reihenfolge stimmt, und trotz 20 % Verlust fehlt dank Redundanz kaum etwas.
        Assert.Equal(got.OrderBy(x => x), got);
        Assert.True(buf.Received >= 295, $"empfangen {buf.Received}");
    }

    [Fact]
    public void Puffer_holt_auf_und_verliert_keine_Tasten()
    {
        var buf = new RemoteInputBuffer();
        for (uint t = 1; t <= 10; t++) buf.Add(new PlayerInputPacket { Tick = t, Buttons = t == 2 ? InputButtons.Swap : InputButtons.None });
        var p = buf.Next();
        Assert.True(p.Has(InputButtons.Swap)); // aus übersprungenem Paket übernommen
        Assert.Equal(8u, p.Tick);
        Assert.Equal(7, buf.Skipped);
        buf.Add(new PlayerInputPacket { Tick = 3 }); // zu alt, wird ignoriert
        Assert.Equal(2, buf.Buffered);
    }

    [Fact]
    public void Puffer_nimmt_nach_Reset_wieder_kleine_Ticks()
    {
        var buf = new RemoteInputBuffer();
        for (uint t = 400; t <= 405; t++) buf.Add(new PlayerInputPacket { Tick = t, Primary = 1f });
        buf.Next();
        int before = buf.Buffered;
        buf.Add(new PlayerInputPacket { Tick = 5 }); // Gast neu gestartet, nur 400 Ticks zurück: ohne Reset verworfen
        Assert.Equal(before, buf.Buffered);
        buf.Reset();
        Assert.Equal(0f, buf.Next().Primary); // keine gehaltene Taste aus der alten Verbindung
        buf.Add(new PlayerInputPacket { Tick = 5, Primary = 0.5f });
        Assert.Equal(5u, buf.Next().Tick);
    }

    [Fact]
    public void Latenz_Transport_verzoegert_und_haelt_Reihenfolge()
    {
        double now = 0;
        var (a, b) = LoopbackTransport.CreatePair();
        var slow = new LatencyTransport(a, () => now, oneWayMs: 100, jitterMs: 30, lossPercent: 50);
        var recv = new List<byte[]>();
        for (int i = 0; i < 100; i++) slow.Send(new[] { (byte)i }, reliable: true);
        slow.Send(new byte[] { 200 }, reliable: false);
        slow.Poll(recv);
        b.Poll(recv);
        Assert.Empty(recv);
        now = 0.2;
        slow.Poll(recv);
        b.Poll(recv);
        var reliable = recv.Where(m => m[0] < 200).Select(m => (int)m[0]).ToList();
        Assert.Equal(Enumerable.Range(0, 100), reliable);
    }

    [Fact]
    public void Snapshot_uebersteht_Netz()
    {
        var host = Parts(out _);
        host.Combat.SpawningEnabled = false;
        for (int i = 0; i < 48; i++) host.Combat.Enemies.Spawn(new Vector2(i * 1.5f - 30f, 12f), elite: i % 10 == 0);
        host.Combat.Enemies.SpawnInspector(new Vector2(0f, 20f));
        host.Combat.Enemies.SpawnBoss(new Vector2(5f, 25f), 4000f, 1f);
        host.Combat.Drops.Spawn(new Vector2(3f, 3f), DropKind.XpGold);
        host.Combat.Drops.Spawn(new Vector2(500f, 3f), DropKind.Fuel); // zu weit weg, nicht im Snapshot
        host.Combat.Projectiles.Fire(new Projectile { Pos = new Vector2(1f, 2f), Vel = new Vector2(28f, 0f), Kind = ProjectileKind.SoftServe, Life = 1f });
        host.Combat.Resources.AddXp(15);
        host.Combat.AddSpecialCharge(0.5f);
        host.Combat.Customers.Spawn(new Vector2(20f, 5f), IceFlavor.Blueberry, heard: true);
        host.Combat.Chime(Vector2.Zero);
        host.Seats.Swap();
        host.Pool.Take(host.Pool.IndexOf("softeis_stufe"), host.Combat.Stats);
        host.Draft.Begin(new[] { 0, 1, 2 }, solo: false);
        var v = new VehicleNetState { Position = new Vector3(4f, 0.5f, -9f), Heading = 1.2f, Velocity = new Vector2(3f, -4f), Drifting = true, Aim = new Vector2(10f, 11f) };

        var w = new ByteWriter();
        SessionSnapshot.Write(w, 600, 590, 0, v, host);
        _out.WriteLine($"Snapshot mit 50 Gegnern: {w.Length} Bytes");
        Assert.InRange(w.Length, 300, 1200);

        var guest = Parts(out _);
        var replica = new CombatReplica();
        var h = SessionSnapshot.Read(w.Written, out var gv, guest, replica);
        Assert.Equal(600u, h.HostTick);
        Assert.Equal(590u, h.AckGuestTick);
        Assert.Equal(v.Position, gv.Position);
        Assert.True(gv.Drifting);
        Assert.Equal(2, guest.Seats.DriverPeer);
        Assert.Equal(host.Combat.Resources.Level, guest.Combat.Resources.Level);
        Assert.Equal(host.Combat.Resources.Xp, guest.Combat.Resources.Xp);
        Assert.Equal(0.5f, guest.Combat.SpecialCharge, 2); // Ladeanzeige der Eiskugel auch beim Gast
        // Bimmel: Zähler für den Ton, Pause für die Anzeige, Noten über dem Kunden.
        Assert.Equal(host.Combat.ChimeSeq, guest.Combat.ChimeSeq);
        Assert.Equal(CombatWorld.ChimeCooldown, guest.Combat.ChimeCooldownLeft, 1);
        Assert.True(guest.Combat.ChimeTime > 0f);
        Assert.True(guest.Combat.Customers[0].Heard);
        Assert.Equal(IceFlavor.Blueberry, guest.Combat.Customers[0].Wants);
        Assert.Equal(CustomerState.Waiting, guest.Combat.Customers[0].State);
        Assert.Equal(50, guest.Combat.Enemies.Count);
        Assert.Equal(host.Combat.Enemies[10].Id, guest.Combat.Enemies[10].Id);
        Assert.True(guest.Combat.Enemies[10].Elite);
        Assert.Equal(EnemyArchetype.Gnome, guest.Combat.Enemies[11].Type);
        Assert.Equal(EnemyArchetype.Inspector, guest.Combat.Enemies[48].Type);
        Assert.Equal(1.3f, guest.Combat.Enemies[48].Radius, 3);
        Assert.True(guest.Combat.Enemies[49].Boss);
        Assert.Equal(4000f, guest.Combat.Enemies[49].MaxHp);
        Assert.Equal(EnemyField.BossRadius, guest.Combat.Enemies[49].Radius);
        Assert.Equal(1, guest.Combat.Drops.Count);
        Assert.Equal(1, guest.Combat.Projectiles.Count);
        Assert.True(guest.Draft.Active);
        Assert.Equal(1, guest.Pool.TakenCount(guest.Pool.IndexOf("softeis_stufe")));
        Assert.Equal(1.25f, guest.Combat.Stats[Stats.StatId.SoftServeDamage], 3);

        // Projektil fliegt beim Gast zwischen Snapshots weiter.
        replica.Advance(guest.Combat, 0.1f);
        Assert.Equal(1f + 2.8f, guest.Combat.Projectiles.Items[0].Pos.X, 1);
    }

    private static SessionParts Parts(out GameplayBus bus)
    {
        bus = new GameplayBus();
        return new SessionParts
        {
            Seats = new SeatAssignment(1, 2),
            Combat = new CombatWorld(),
            Director = new RunDirector(),
            Draft = new CardDraft(),
            Special = new SpecialSlot(),
            Pool = CardTests.TestPool(),
        };
    }

    private sealed class GameplayBus { }

    [Fact]
    public void Rewind_trifft_den_Gegner_den_der_Gast_gesehen_hat()
    {
        var field = new EnemyField();
        var lag = new LagCompensation();
        field.Spawn(new Vector2(0f, 0f));
        field.Spawn(new Vector2(8f, 0f));
        var seen = new Dictionary<uint, Vector2>();
        for (uint t = 1; t <= 30; t++)
        {
            for (int i = 0; i < field.Count; i++) field[i].Pos += new Vector2(0f, 6f * Dt); // 6 m/s quer
            lag.Record(t, field);
            seen[t] = field[0].Pos;
        }
        // Gast sah Tick 24 (6 Ticks = 100 ms alt) und zielte genau auf Gegner 0.
        var aim = lag.CompensateAim(seen[24], 24, 30, field);
        Assert.Equal(field[0].Pos.X, aim.X, 3);
        Assert.Equal(field[0].Pos.Y, aim.Y, 3);
        // Älter als 150 ms: nur bis 9 Ticks zurück, Treffer bleibt aus (zu weit weg vom damaligen Gegner?) -> Ziel unverändert oder näher.
        var old = lag.CompensateAim(seen[10], 10, 30, field);
        Assert.True(Vector2.Distance(old, field[0].Pos) < Vector2.Distance(seen[10], field[0].Pos));
        // Ohne Gegner in der Nähe bleibt der Punkt, wo er ist.
        Assert.Equal(new Vector2(50f, 50f), lag.CompensateAim(new Vector2(50f, 50f), 24, 30, field));
    }

    /// <summary>Gegenprobe 29.12.2026: Ohne diesen Test fiel ein Rewind über 500 ms statt 150 ms niemandem auf.</summary>
    [Fact]
    public void Rewind_reicht_hoechstens_150_ms_zurueck()
    {
        var field = new EnemyField();
        var lag = new LagCompensation();
        field.Spawn(Vector2.Zero);
        var seen = new Dictionary<uint, Vector2>();
        for (uint t = 1; t <= 60; t++)
        {
            field[0].Pos += new Vector2(0f, 6f * Dt);
            lag.Record(t, field);
            seen[t] = field[0].Pos;
        }
        // Der Gast sah Tick 40, 20 Ticks (333 ms) her. Geholfen wird ihm nur mit dem Weg der letzten 9 Ticks.
        var aim = lag.CompensateAim(seen[40], 40, 60, field);
        Assert.Equal(9 * 6f * Dt, aim.Y - seen[40].Y, 3);
        Assert.True(field[0].Pos.Y - aim.Y > 1f, "zu alter Schuss trifft trotzdem");
    }

    /// <summary>
    /// Aufgabe 1.15: Gast fährt, Host rechnet autoritativ, beide über eine Leitung mit künstlicher Latenz
    /// (Rundlaufzeit 50/100/200 ms, ±15 % Schwankung, 2 % Verlust). Der Host bremst einmal unerwartet (Aufprall),
    /// die Vorhersage des Gasts muss das schnell einholen.
    /// </summary>
    [Theory]
    [InlineData(50)]
    [InlineData(100)]
    [InlineData(200)]
    public void Vorhersage_bleibt_nah_am_Host(int rttMs)
    {
        double now = 0;
        var (hostEnd, guestEnd) = LoopbackTransport.CreatePair();
        double oneWay = rttMs / 2.0;
        var hostNet = new LatencyTransport(hostEnd, () => now, oneWay, oneWay * 0.15, 2, seed: 11);
        var guestNet = new LatencyTransport(guestEnd, () => now, oneWay, oneWay * 0.15, 2, seed: 12);

        var tuning = DriveTuning.IceCreamTruck;
        var hostCar = new ArcadeDriveModel(tuning);
        var guestCar = new ArcadeDriveModel(tuning);
        Vector3 hostPos = Vector3.Zero, guestPos = Vector3.Zero;
        var buffer = new RemoteInputBuffer();
        var prediction = new ClientPrediction();
        var replay = new DriverControls[ClientPrediction.HistorySize];
        var history = new List<PlayerInputPacket>();
        var hostPosAtGuestTick = new Dictionary<uint, Vector3>();
        var guestPosAtTick = new Dictionary<uint, Vector3>();
        var w = new ByteWriter();
        var gw = new ByteWriter();
        var inbox = new List<byte[]>();
        var into = new PlayerInputPacket[Protocol.InputRedundancy];
        uint ackSeen = 0;
        float maxCorrection = 0f;
        var ackDelay = new List<int>();

        const int ticks = 60 * 12;
        for (uint t = 1; t <= ticks; t++)
        {
            now = t * (double)Dt;

            // --- Gast: Eingabe, Korrektur, Vorhersage, senden
            inbox.Clear();
            guestNet.Poll(inbox);
            foreach (var m in inbox)
            {
                var r = new ByteReader(m);
                if ((NetMessage)r.Byte() != NetMessage.Snapshot) continue;
                r.UInt();
                uint ack = r.UInt();
                int repeats = r.Byte();
                var hv = VehicleNetState.Read(ref r);
                if (ack <= ackSeen) continue;
                ackSeen = ack;
                ackDelay.Add((int)(t - ack));
                // Zurücksetzen auf Host-Stand und alle eigenen Eingaben seit ack nachrechnen.
                int n = prediction.ReplayTicks(ack, repeats, t - 1, replay);
                if (n == 0 && !prediction.Has(ack)) continue;
                var before = guestPos;
                guestCar.Restore(hv.ModelState);
                guestPos = hv.Position;
                for (int k = 0; k < n; k++)
                {
                    guestCar.Step(replay[k], Dt);
                    guestPos += new Vector3(guestCar.Velocity.X, 0f, guestCar.Velocity.Y) * Dt;
                }
                prediction.AddCorrection(before, guestPos);
                maxCorrection = MathF.Max(maxCorrection, prediction.LastCorrection);
            }
            prediction.StepSmoothing();

            float steer = MathF.Sin(t * 0.03f) * 0.8f;
            var packet = new PlayerInputPacket
            {
                Tick = t,
                StickLeft = new Vector2(steer, 0f),
                Primary = 1f,
                Buttons = (t / 120) % 3 == 1 ? InputButtons.Drift : InputButtons.None,
            };
            history.Add(packet);
            var controls = ControlInterpreter.AsDriver(packet);
            prediction.Record(t, controls);
            guestCar.Step(controls, Dt);
            guestPos += new Vector3(guestCar.Velocity.X, 0f, guestCar.Velocity.Y) * Dt;
            guestPosAtTick[t] = guestPos;
            Protocol.WriteInputs(gw, history.Count > 4 ? history.GetRange(history.Count - 4, 4).ToArray() : history.ToArray());
            guestNet.Send(gw.Written, reliable: false);

            // --- Host: Eingaben puffern, einen Tick rechnen, alle 2 Ticks Snapshot
            inbox.Clear();
            hostNet.Poll(inbox);
            foreach (var m in inbox)
            {
                var r = new ByteReader(m);
                if ((NetMessage)r.Byte() != NetMessage.Inputs) continue;
                int n = Protocol.ReadInputs(ref r, into);
                for (int i = 0; i < n; i++) buffer.Add(into[i]);
            }
            var p = buffer.Next();
            hostCar.Step(ControlInterpreter.AsDriver(p), Dt);
            if (t == 300) hostCar.Velocity *= 0.3f; // Aufprall, den der Gast nicht vorhersieht
            hostPos += new Vector3(hostCar.Velocity.X, 0f, hostCar.Velocity.Y) * Dt;
            if (buffer.HasReceived) hostPosAtGuestTick[buffer.LastConsumedTick] = hostPos;
            if (t % Protocol.SnapshotEveryTicks == 0)
            {
                w.Clear();
                w.Byte((byte)NetMessage.Snapshot);
                w.UInt(t);
                w.UInt(buffer.LastConsumedTick);
                w.Byte((byte)buffer.RepeatsSinceConsume);
                VehicleNetState.From(hostPos, 0f, hostCar.Capture()).Write(w);
                hostNet.Send(w.Written, reliable: false);
            }
        }

        // Vergleich: Vorhersage des Gasts für Tick k gegen das, was der Host mit derselben Eingabe errechnet hat
        // (nach dem unerwarteten Aufprall bei Tick 300, ab Sekunde 8).
        var errors = hostPosAtGuestTick
            .Where(kv => kv.Key > 60 * 8 && guestPosAtTick.ContainsKey(kv.Key))
            .Select(kv => Vector3.Distance(kv.Value, guestPosAtTick[kv.Key]))
            .ToList();
        double mean = errors.Average(), max = errors.Max();
        double avgDelay = ackDelay.Skip(10).Average() * Dt * 1000;
        _out.WriteLine($"RTT {rttMs} ms: Fehler Ø {mean:0.000} m, max {max:0.000} m, Bestätigung nach Ø {avgDelay:0} ms, " +
                       $"empfangen {buffer.Received}/{ticks}, wiederholt {buffer.Repeated}, übersprungen {buffer.Skipped}, nachgerechnet {prediction.Replays}x, größte Korrektur (Aufprall) {maxCorrection:0.00} m, harte Korrekturen {prediction.Snaps}");

        Assert.True(buffer.Received >= ticks - 15, $"Eingaben empfangen: {buffer.Received}");
        Assert.True(mean < 0.05, $"mittlerer Vorhersagefehler {mean:0.000} m");
        Assert.True(max < 0.5, $"größter Vorhersagefehler {max:0.000} m");
        Assert.InRange(avgDelay, rttMs * 0.8, rttMs + 120);
        Assert.True(maxCorrection > 0.05f, "der Aufprall muss beim Gast als Korrektur ankommen");
    }
}
