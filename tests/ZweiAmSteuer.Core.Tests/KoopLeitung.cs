using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>
/// Host und Gast in einem Prozess: Der Host rechnet den echten Kampf, dazwischen liegt eine Leitung mit Latenz,
/// Schwankung und Verlust (<see cref="LatencyTransport"/>, virtuelle Uhr), der Gast übernimmt Snapshots wie im Spiel.
/// Nach jedem übernommenen Snapshot vergleicht <see cref="SyncState"/> beide Seiten; <see cref="Schritt"/> verlangt am
/// Ende jedes Schritts, dass alles gleich ist und der Gast nicht hinterherhängt.
/// <para>Die Fehlerfälle (doppelt aufgehoben, doppelt getroffen, wiederbelebter Gegner, eingefrorener Gast) folgen der
/// Liste in cranebeaker/coop-anything, <c>tools/bots/coopbots/fakecoop.py</c>, Commit 0d47b39 (MIT). Neu geschrieben.</para>
/// </summary>
internal sealed class KoopLeitung
{
    public const float Dt = 1f / 60f;
    private double _now;
    private readonly LatencyTransport _hostNet, _guestNet;
    private readonly ByteWriter _w = new();
    private readonly List<byte[]> _inbox = new();
    private readonly List<PlayerInputPacket> _sent = new();
    private readonly PlayerInputPacket[] _into = new PlayerInputPacket[Protocol.InputRedundancy];
    private readonly Dictionary<uint, SyncState> _hostStates = new();
    private SnapshotOrder _order = new();
    private readonly HashSet<ushort> _gone = new();
    private HashSet<ushort> _seen = new();

    public SessionParts Host { get; private set; } = NewParts();
    public SessionParts Guest { get; private set; } = NewParts();
    public CombatReplica Replica { get; private set; } = new();
    public RemoteInputBuffer Remote { get; } = new();
    public VehicleSnapshot Car { get; set; } = new(Vector2.Zero, 0f, Vector2.Zero, 2f, false, false, false, 0f);
    public uint HostTick { get; private set; }
    public uint GuestTick { get; private set; }
    /// <summary>Host-Tick des Snapshots, den der Gast zuletzt übernommen hat.</summary>
    public uint Applied { get; private set; }
    public int Compared { get; private set; }
    public int MaxLag { get; private set; }
    public List<string> Deviations { get; } = new();
    /// <summary>Gegenprobe: absichtlicher Fehler beim Gast, läuft nach dem Übernehmen und vor dem Vergleich.</summary>
    public Action? BreakGuest { get; set; }
    /// <summary>Gegenprobe: Gast übernimmt nichts mehr, die Verbindung steht weiter.</summary>
    public bool FreezeGuest { get; set; }

    public KoopLeitung(double oneWayMs = 60, double jitterMs = 50, double lossPercent = 10)
    {
        var (a, b) = LoopbackTransport.CreatePair();
        _hostNet = new LatencyTransport(a, () => _now, oneWayMs, jitterMs, lossPercent, seed: 21);
        _guestNet = new LatencyTransport(b, () => _now, oneWayMs, jitterMs, lossPercent, seed: 22);
    }

    private static SessionParts NewParts()
    {
        var p = new SessionParts
        {
            Seats = new SeatAssignment(1, 2), Combat = new CombatWorld(), Director = new RunDirector(), Draft = new CardDraft(),
            Special = new SpecialSlot(), Pool = CardTests.TestPool(),
        };
        p.Combat.SpawningEnabled = false;
        return p;
    }

    public byte Round { get; private set; }

    /// <summary>Neue Runde (Tick 0, neuer Kampf), der Gast lädt neu wie im Spiel nach „Restart“. Startet der Host neu, nennt
    /// er dem Gast die Runde; startet der Gast neu, wartet er auf eine neuere als die letzte.</summary>
    public void Restart(bool byGuest = false)
    {
        unchecked { Round++; }
        Host = NewParts();
        HostTick = 0;
        _hostStates.Clear();
        Guest = NewParts();
        Replica = new CombatReplica();
        _order = new SnapshotOrder(byGuest ? _order.NextRound : Round);
        _gone.Clear();
        _seen.Clear();
        Applied = 0;
    }

    /// <summary>Snapshot in die Leitung legen (für Nachzügler auch von Hand).</summary>
    public byte[] SendSnapshot()
    {
        var v = VehicleNetState.From(new Vector3(Car.Pos.X, 0f, Car.Pos.Y), 0f, default);
        SessionSnapshot.Write(_w, HostTick, Remote.LastConsumedTick, Remote.RepeatsSinceConsume, v, Host, Round);
        _hostStates[HostTick] = SyncState.Of(Host, v);
        _hostNet.Send(_w.Written, reliable: false);
        return _w.Written.ToArray();
    }

    public void SendRaw(byte[] message) => _hostNet.Send(message, reliable: false);

    /// <summary>Ein Bild auf beiden Seiten. <paramref name="input"/>: Eingabe des Gasts, <paramref name="host"/>: was der
    /// Host mit der angekommenen Eingabe macht (Standard: Kampf rechnen, Gast schießt).</summary>
    public void Tick(PlayerInputPacket input = default, Action<PlayerInputPacket>? host = null)
    {
        _now += Dt;
        // Gast: empfangen, eigene Eingabe mit den letzten drei zusammen schicken.
        _inbox.Clear();
        _guestNet.Poll(_inbox);
        byte[]? latest = null;
        foreach (var m in _inbox)
        {
            var head = new ByteReader(m);
            var (tick, round) = Protocol.ReadSnapshotHead(ref head);
            if (_order.Accept(tick, round, out _)) latest = m;
        }
        if (latest != null && !FreezeGuest) ApplyOnGuest(latest);
        else Replica.Advance(Guest.Combat, Dt);
        input.Tick = ++GuestTick;
        _sent.Add(input);
        if (_sent.Count > Protocol.InputRedundancy) _sent.RemoveAt(0);
        Protocol.WriteInputs(_w, _sent.ToArray());
        _guestNet.Send(_w.Written, reliable: false);

        // Host: Eingaben annehmen, einen Tick rechnen, jeden zweiten verschicken.
        _inbox.Clear();
        _hostNet.Poll(_inbox);
        foreach (var m in _inbox)
        {
            var r = new ByteReader(m);
            r.Byte();
            int n = Protocol.ReadInputs(ref r, _into);
            for (int i = 0; i < n; i++) Remote.Add(_into[i]);
        }
        var p = Remote.Next();
        HostTick++;
        if (host != null) host(p);
        else Host.Combat.Tick(Car, p.AimWorldXZ, p.Primary > 0.5f, Dt);
        if (HostTick % Protocol.SnapshotEveryTicks == 0) SendSnapshot();
        MaxLag = Math.Max(MaxLag, (int)HostTick - (int)Applied);
    }

    private void ApplyOnGuest(byte[] m)
    {
        var header = SessionSnapshot.Read(m, out var v, Guest, Replica);
        Applied = header.HostTick;
        BreakGuest?.Invoke();
        Compared++;
        if (!_hostStates.TryGetValue(header.HostTick, out var host)) { Deviations.Add($"Stand {header.HostTick} gehört nicht zu dieser Runde"); return; }
        foreach (string line in SyncState.Diff(host, SyncState.Of(Guest, v, Replica))) Deviations.Add($"Tick {header.HostTick}: {line}");
        // Wer beim Gast einmal weg war, darf nicht wiederkommen.
        var now = new HashSet<ushort>();
        foreach (ref readonly var e in Guest.Combat.Enemies.Items) now.Add(e.Id);
        foreach (ushort id in _seen) if (!now.Contains(id)) _gone.Add(id);
        foreach (ushort id in now) if (_gone.Contains(id)) Deviations.Add($"Tick {header.HostTick}: gegner/{id} ist beim Gast wieder da");
        _seen = now;
    }

    /// <summary>
    /// Ein Schritt: <paramref name="ticks"/> Bilder spielen, dann <paramref name="settle"/> Bilder ohne Eingabe warten und
    /// prüfen. Fehlertext nennt Schritt, Tick, Pfad und beide Werte.
    /// </summary>
    public void Schritt(string name, int ticks, PlayerInputPacket input = default, Action<PlayerInputPacket>? host = null, int settle = 30)
    {
        int before = Compared;
        for (int i = 0; i < ticks; i++) Tick(input, host);
        for (int i = 0; i < settle; i++) Tick(default, host);
        if (Compared == before) Deviations.Add("kein einziger Snapshot kam an: Gast eingefroren");
        int lag = (int)HostTick - (int)Applied;
        if (lag > 30) Deviations.Add($"Gast eingefroren: Stand {Applied}, Host ist bei {HostTick}");
        if (Deviations.Count > 0)
            throw new Xunit.Sdk.XunitException($"Schritt \"{name}\": Host und Gast laufen auseinander\n  " + string.Join("\n  ", Deviations.Take(15)));
    }
}
