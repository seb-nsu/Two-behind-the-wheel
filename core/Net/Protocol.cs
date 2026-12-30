using System;
using System.Numerics;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Core.Net;

/// <summary>Erstes Byte jeder Nachricht.</summary>
public enum NetMessage : byte
{
    /// <summary>Gast → Host, verlässlich: Protokollversion.</summary>
    Hello = 1,
    /// <summary>Host → Gast, verlässlich: Version, Seed, Peer-Nummer des Gasts. Danach starten beide die Runde neu.</summary>
    Welcome = 2,
    /// <summary>Gast → Host, unverlässlich, jeden Tick: die letzten Eingabepakete (Redundanz gegen Verlust).</summary>
    Inputs = 3,
    /// <summary>Host → Gast, unverlässlich, 30 Hz: kompletter Anzeige-Zustand.</summary>
    Snapshot = 4,
    /// <summary>Host → Gast, verlässlich: einmalige Ereignisse (Prop zerbrochen, Explosion).</summary>
    Events = 5,
    /// <summary>Beide Richtungen, verlässlich: Runde neu starten (Rücktaste/Start).</summary>
    Restart = 6,
    /// <summary>Beide Richtungen, verlässlich: Spieler beendet die Sitzung absichtlich. Die Gegenseite wartet dann
    /// nicht auf Wiederverbinden (C-15).</summary>
    Bye = 7,
}

public enum NetEvent : byte
{
    PropBroken = 1,
    Explosion = 2,
    /// <summary>Mörser, Fettbrand, Lautsprecher, Zersplittern: Position, Radius, Art.</summary>
    Blast = 3,
    /// <summary>Nachschub-Abwurf: Position, Sorte, Anzahl (seit Version 14).</summary>
    SupplyDrop = 4,
    /// <summary>Ein Teil kommt an Lagerplatz (Index) zurück (seit Version 14).</summary>
    DepotRefill = 5,
    /// <summary>Eiskugel abgefeuert: Zielstelle, für die Flug-Optik beim Gast (seit Version 15).</summary>
    IceBallLaunch = 6,
    /// <summary>Pressladung abgefeuert: Start und Richtung, für den rollenden Block beim Gast (seit Version 18).</summary>
    PressLaunch = 7,
    /// <summary>Heuballen-Walze abgefeuert: Start und Richtung wie <see cref="PressLaunch"/> (seit Version 20, Traktor).</summary>
    HayBaleLaunch = 8,
    /// <summary>Brautstrauß geworfen: Zielstelle (seit Version 20, Limousine). Die Schnittgut-Wolke des Traktors kommt als Blast.</summary>
    BouquetLaunch = 9,
    /// <summary>Familienpizza geworfen: Start und Richtung (seit Version 22, Pizza-Roller). Die Abpraller kommen als Blast.</summary>
    FamilyPizzaLaunch = 10,
    /// <summary>Löschschaum-Flut: Start und Richtung (seit Version 22, Feuerwehr).</summary>
    FoamLaunch = 11,
    /// <summary>Ping eines Spielers: Spieler, Art, Ziel (seit Version 29, Lesbarkeit 11.12.2026).</summary>
    Ping = 12,
    /// <summary>Kleiner Heuballen aus dem Grasfangkorb: Start und Richtung wie <see cref="PressLaunch"/> (seit Version 33).</summary>
    BaleLaunch = 13,
}

/// <summary>Spielmodus der Online-Runde, steht im Welcome (seit Version 27).</summary>
public enum NetGameMode : byte
{
    /// <summary>Koop-Schicht (Fahrer und Schütze in einem Wagen).</summary>
    Coop = 0,
    /// <summary>Zombiemeister: einer fährt solo, der andere schickt Trupps; Runde 2 tauscht die Seiten.</summary>
    ZombieMaster = 1,
    /// <summary>Duell 1:1, jeder in seinem Wagen.</summary>
    Duel = 2,
    /// <summary>Rennen, zwei Wagen oder beide in einem (seit Version 36).</summary>
    Race = 3,
}

public static class Protocol
{
    /// <summary>Bei jeder inkompatiblen Änderung erhöhen; Host lehnt fremde Versionen ab.</summary>
    /// <summary>21: Werkzeugkasten-Abwurf (DropKind.RepairKit) und Sonderkarte Pannendienst (07.12.2026).</summary>
    /// <summary>22: Pizza-Ofen und Wasserdruck (Pizza-Roller, Feuerwehr). 23: Fahrschulwagen, Ansage und Leitkegel im Snapshot (08.12.2026).</summary>
    /// <summary>24: Abschlussbosse je Biom (08.12.2026): Gegnertyp ab 15 mit Zusatzbyte, Boss-Ablauf und Anzeige-Wert.</summary>
    /// <summary>25: Schicht im Welcome (Schwierigkeitsstufen 7.3).</summary>
    /// <summary>26: Finalboss „Der Kunde“ (10.12.2026): Gegnertyp, Boss-Abläufe, Schlussbestellung als Boss, Ankunftszeit.</summary>
    /// <summary>27: Spielmodus im Welcome, Zombiemeister und Duell online (10.12.2026; 26 belegt der Finalboss).</summary>
    /// <summary>28: Duell 2:2 online (Zusatzwert im Welcome trägt das Format, Gast meldet Computer-Schützen).</summary>
    /// <summary>29: Pings (11.12.2026): Ereignis mit Spieler, Art und Ziel; Ping-Tasten im Eingabepaket.</summary>
    /// <summary>30: Lieferstopp-Arten (Durchfahrt, Wahl) im Snapshot des Rundenablaufs (11.12.2026).</summary>
    /// <summary>31: Einstiegsstufe des Hosts im Welcome und im Snapshot des Rundenablaufs (18.12.2026, Gutachten Punkt 5).</summary>
    /// <summary>32: Schichtereignisse (19.12.2026): laufendes Ereignis im Snapshot, VIP-Kunden mit Gängen (31 belegt der Online-Einstieg, PR 75).</summary>
    /// <summary>33: Düse der Feuerwehr und Pressen des Traktors im Snapshot, kleiner Heuballen als Ereignis (19.12.2026; 31 belegt PR 75, 32 PR 77).</summary>
    /// <summary>34: Zwischenbosse je Biom (19.12.2026): neue Gegnertypen, Boss-Abläufe, Netz und Ladestation als Flächen. 31–33 belegen parallele PRs (75, 77, 78).</summary>
    /// <summary>35: Rundennummer im Snapshot (Koop und Duell) und in der Neustart-Nachricht des Hosts (29.12.2026).</summary>
    /// <summary>36: Rennen online (zwei Wagen), Zombiemeister mit Anpeitschen (30.12.2026).</summary>
    public const ushort Version = 36;
    /// <summary>Ein Snapshot beginnt mit Typ (1 Byte), Host-Tick (4) und Runde (1), im Koop wie im Duell.</summary>
    public const int SnapshotHeadSize = 6;
    /// <summary>GDD 15.2: Snapshots mit 30 Hz (jeder zweite 60-Hz-Tick).</summary>
    public const int SnapshotEveryTicks = 2;
    /// <summary>So viele der letzten Eingaben schickt der Gast in jedem Paket mit.</summary>
    public const int InputRedundancy = 4;
    /// <summary>Peer-Nummer des Hosts bzw. Gasts.</summary>
    public const int HostPeer = 1, GuestPeer = 2;

    public static void WriteHello(ByteWriter w)
    {
        w.Clear();
        w.Byte((byte)NetMessage.Hello);
        w.UShort(Version);
    }

    /// <summary>
    /// Welcome: Version, Seed, Peer-Nummer des Gasts, Biom (seit Version 12, Campingplatz C-38), Wagen (seit Version 18,
    /// Müllwagen), Schicht (seit Version 25, Schwierigkeitsstufen 7.3: online gilt die Schicht des Hosts), Spielmodus und
    /// Zusatzwert (seit Version 27: Zombiemeister-Runde bzw. Wagen des Gasts im Duell), Einstiegsstufe (seit Version 31:
    /// online gilt die Stufe aus dem Profil des Hosts, <see cref="Run.OnboardingRules.ToByte"/>; 0 = alles an).
    /// </summary>
    public static void WriteWelcome(ByteWriter w, uint seed, byte biome = 1, byte vehicle = 1, byte shift = 0, NetGameMode mode = NetGameMode.Coop, byte modeArg = 0, byte onboarding = 0)
    {
        w.Clear();
        w.Byte((byte)NetMessage.Welcome);
        w.UShort(Version);
        w.UInt(seed);
        w.Byte(GuestPeer);
        w.Byte(biome);
        w.Byte(vehicle);
        w.Byte(shift);
        w.Byte((byte)mode);
        w.Byte(modeArg);
        w.Byte(onboarding);
    }

    /// <summary>Liest ein Welcome nach dem Typ-Byte und der Version: Seed, Biom, Wagen, Schicht, Modus, Zusatzwert und Einstiegsstufe.</summary>
    public static (uint Seed, byte Biome, byte Vehicle, byte Shift, NetGameMode Mode, byte ModeArg, byte Onboarding) ReadWelcome(scoped ref ByteReader r)
    {
        uint seed = r.UInt();
        r.Byte(); // Peer-Nummer des Gasts, heute immer 2
        byte biome = r.Byte();
        byte vehicle = r.Byte();
        byte shift = r.Byte();
        var mode = (NetGameMode)r.Byte();
        byte modeArg = r.Byte();
        return (seed, biome, vehicle, shift, mode, modeArg, r.Byte());
    }

    public static void WriteSnapshotHead(ByteWriter w, uint hostTick, byte round)
    {
        w.Clear();
        w.Byte((byte)NetMessage.Snapshot);
        w.UInt(hostTick);
        w.Byte(round);
    }

    /// <summary>Liest Typ, Tick und Runde; der Leser steht danach auf dem Inhalt.</summary>
    public static (uint HostTick, byte Round) ReadSnapshotHead(scoped ref ByteReader r)
    {
        if ((NetMessage)r.Byte() != NetMessage.Snapshot) throw new FormatException("Kein Snapshot");
        uint tick = r.UInt();
        return (tick, r.Byte());
    }

    /// <summary>Schreibt die letzten bis zu <see cref="InputRedundancy"/> Pakete, ältestes zuerst.</summary>
    public static void WriteInputs(ByteWriter w, ReadOnlySpan<PlayerInputPacket> newestLast)
    {
        w.Clear();
        w.Byte((byte)NetMessage.Inputs);
        int n = Math.Min(newestLast.Length, InputRedundancy);
        w.Byte((byte)n);
        Span<byte> buf = stackalloc byte[PlayerInputPacket.SerializedSize];
        foreach (var p in newestLast[^n..])
        {
            p.WriteTo(buf);
            w.Bytes(buf);
        }
    }

    public static int ReadInputs(scoped ref ByteReader r, Span<PlayerInputPacket> into)
    {
        int n = r.Byte();
        if (n > into.Length) throw new FormatException("Zu viele Eingaben");
        for (int i = 0; i < n; i++) into[i] = PlayerInputPacket.ReadFrom(r.Bytes(PlayerInputPacket.SerializedSize));
        return n;
    }
}

/// <summary>
/// Fahrzeug-Zustand für Snapshot und Vorhersage. Höhe und Vertikaltempo laufen mit, weil Katapult und Dachsprung
/// das Fahrzeug in die Luft bringen.
/// </summary>
public struct VehicleNetState
{
    public Vector3 Position;
    public Vector2 Velocity;
    public float VerticalVelocity;
    public float Heading;
    public float DriftTime;
    public float TurboTimeLeft;
    public float BoostTimer;
    public float BoostMultiplier;
    public bool Drifting;
    public bool Airborne;
    /// <summary>Dachsprung: Zustand (RoofJumpState als Byte), Fortschritt und Abklingzeit.</summary>
    public byte RoofJumpState;
    public byte RoofJumpRequester;
    public float RoofJumpTime;
    public float RoofJumpCooldown;
    /// <summary>Zielpunkt des Schützen (Turm und Zielring beim Partner).</summary>
    public Vector2 Aim;

    public readonly void Write(ByteWriter w)
    {
        w.Float(Position.X); w.Float(Position.Y); w.Float(Position.Z);
        w.Vec2(Velocity);
        w.Half(VerticalVelocity);
        w.Float(Heading);
        w.Half(DriftTime);
        w.Half(TurboTimeLeft);
        w.Half(BoostTimer);
        w.Half(BoostMultiplier);
        w.Byte((byte)((Drifting ? 1 : 0) | (Airborne ? 2 : 0)));
        w.Byte(RoofJumpState);
        w.Byte(RoofJumpRequester);
        w.Half(RoofJumpTime);
        w.Half(RoofJumpCooldown);
        w.Pos(Aim);
    }

    public static VehicleNetState From(Vector3 position, float verticalVelocity, in Vehicle.ArcadeDriveModel.State m) => new()
    {
        Position = position,
        VerticalVelocity = verticalVelocity,
        Heading = m.Heading,
        Velocity = m.Velocity,
        Drifting = m.Drifting,
        DriftTime = m.DriftTime,
        TurboTimeLeft = m.TurboTimeLeft,
        BoostTimer = m.BoostTimer,
        BoostMultiplier = m.BoostMultiplier,
    };

    public readonly Vehicle.ArcadeDriveModel.State ModelState =>
        new(Heading, Velocity, Drifting, DriftTime, TurboTimeLeft, BoostTimer, BoostMultiplier);

    public static VehicleNetState Read(ref ByteReader r)
    {
        var s = new VehicleNetState
        {
            Position = new Vector3(r.Float(), r.Float(), r.Float()),
            Velocity = r.Vec2(),
            VerticalVelocity = r.Half(),
            Heading = r.Float(),
            DriftTime = r.Half(),
            TurboTimeLeft = r.Half(),
            BoostTimer = r.Half(),
            BoostMultiplier = r.Half(),
        };
        byte f = r.Byte();
        s.Drifting = (f & 1) != 0;
        s.Airborne = (f & 2) != 0;
        s.RoofJumpState = r.Byte();
        s.RoofJumpRequester = r.Byte();
        s.RoofJumpTime = r.Half();
        s.RoofJumpCooldown = r.Half();
        s.Aim = r.Pos();
        return s;
    }
}
