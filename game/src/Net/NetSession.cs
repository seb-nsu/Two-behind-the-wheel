using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.Core.Net;

namespace ZweiAmSteuer.Net;

public enum SessionMode
{
    /// <summary>Couch-Koop oder Solo auf einem Rechner.</summary>
    Local,
    /// <summary>Online: dieser Rechner rechnet (Peer 1), der Gast schickt Eingaben.</summary>
    Host,
    /// <summary>Online: dieser Rechner zeigt an und schickt Eingaben (Peer 2).</summary>
    Guest,
}

/// <summary>
/// Hält die Verbindung über Szenen-Neustarts hinweg (statisch). Ablauf: Host lauscht (F9 Steam / F10 ENet),
/// Gast verbindet (Steam-Einladung / F11 ENet) und schickt Hello; Host antwortet Welcome; beide starten die Runde
/// neu im Modus Host bzw. Gast. Kommandozeile: <c>--host</c>, <c>--join=IP</c>, <c>--steam-host</c>, <c>--net-latency=ms</c>.
/// </summary>
public static class NetSession
{
    public static SessionMode Mode { get; private set; } = SessionMode.Local;
    public static INetTransport? Transport { get; private set; }
    public static uint Seed { get; private set; } = 2026;

    /// <summary>
    /// Biom der Runde (C-38). Lokal aus Menü oder <c>--biom=camping</c>; der Gast übernimmt es aus dem Welcome des
    /// Hosts, damit beide dieselbe Arena bauen. Überlebt Neustarts und das Trennen.
    /// </summary>
    public static BiomeId Biome { get; set; } = BiomeFromArgs();

    /// <summary>Gewählter Wagen (Menü „Wagen“ oder <c>--wagen=muell</c>); online gilt der des Hosts.</summary>
    public static ZweiAmSteuer.Core.Vehicle.VehicleKind Vehicle { get; set; } = VehicleFromArgs();

    /// <summary>
    /// Schicht der Runde (Schwierigkeitsstufen, Plan 7.3). Lokal aus dem Menü (gespeichert im Profil) oder
    /// <c>--schicht=N</c>; online gilt die des Hosts aus dem Welcome.
    /// </summary>
    public static ZweiAmSteuer.Core.Run.ShiftLevel Shift { get; set; } = ShiftFromArgs() ?? ZweiAmSteuer.Core.Run.ShiftLevel.Early;

    /// <summary><c>--schicht=N</c> auf der Kommandozeile: dann gilt sie statt der Wahl im Profil (Tests, Bilder).</summary>
    public static bool ShiftForcedByArgs { get; } = ShiftFromArgs() != null;

    private static ZweiAmSteuer.Core.Run.ShiftLevel? ShiftFromArgs()
    {
        foreach (string a in OS.GetCmdlineUserArgs())
            if (a.StartsWith("--schicht=") && int.TryParse(a["--schicht=".Length..], out int n)) return ZweiAmSteuer.Core.Run.ShiftRules.Clamp(n);
        return null;
    }

    private static ZweiAmSteuer.Core.Vehicle.VehicleKind VehicleFromArgs()
    {
        foreach (string a in OS.GetCmdlineUserArgs())
            if (a.StartsWith("--wagen=")) return ZweiAmSteuer.Core.Vehicle.Vehicles.Parse(a["--wagen=".Length..]);
        return ZweiAmSteuer.Core.Vehicle.VehicleKind.IceCreamTruck;
    }

    private static BiomeId BiomeFromArgs()
    {
        foreach (string a in OS.GetCmdlineUserArgs())
            if (a.StartsWith("--biom=")) return Biomes.Parse(a["--biom=".Length..]);
        return BiomeId.Beach;
    }
    /// <summary>
    /// Spielmodus, den der Host im Welcome mitschickt (Protokoll 27): Koop, Zombiemeister oder Duell. Lokal setzt ihn
    /// das Menü; der Gast übernimmt ihn samt <see cref="ModeArg"/> (Zombiemeister-Runde bzw. Wagen des Gasts im Duell).
    /// </summary>
    public static NetGameMode GameMode { get; set; } = NetGameMode.Coop;
    public static byte ModeArg { get; set; }

    /// <summary>
    /// Einstiegsstufe (<see cref="ZweiAmSteuer.Core.Run.OnboardingRules.ToByte"/>, Protokoll 31). Der Host trägt hier die
    /// Stufe aus seinem Profil ein (Main.ApplyOnboarding) und schickt sie im Welcome; der Gast übernimmt sie. 0 = alles an.
    /// </summary>
    public static byte Onboarding { get; set; }

    public static string Status { get; private set; } = "";
    /// <summary>Wurde gerade verbunden bzw. getrennt: Main zeigt das einmal an.</summary>
    public static string? PendingBanner { get; set; }
    /// <summary>Fertiger Hinweistext für den nächsten Run (Hosten aus dem Menü eines Spielmodus).</summary>
    public static string? PendingText { get; set; }
    public static SteamTransport.InviteListener? Invites { get; private set; }
    public static double SimulatedLatencyMs { get; set; }

    private static bool s_helloSent;
    private static readonly ByteWriter s_writer = new(64);
    private static readonly List<byte[]> s_inbox = new();
    private static bool s_cmdlineHandled;

    public static bool InLobby => Mode == SessionMode.Local && Transport != null;

    private static double Now() => Time.GetTicksUsec() / 1_000_000.0;

    private static INetTransport Wrap(INetTransport t) =>
        SimulatedLatencyMs > 0 ? new LatencyTransport(t, Now, SimulatedLatencyMs / 2.0, SimulatedLatencyMs * 0.1) : t;

    // ---------- Neustart der Runde ----------

    /// <summary>Host: Nummer der laufenden Runde, geht mit jedem Snapshot mit.</summary>
    public static byte Round { get; private set; }

    /// <summary>Gast: Älteste Runde, deren Snapshots zählen; null = die erste, die ankommt (frisch verbunden).</summary>
    public static byte? FirstRound { get; private set; }

    /// <summary>Runde neu starten und der Gegenseite Bescheid geben. <paramref name="order"/>: nur beim Gast wichtig.</summary>
    public static void SendRestart(INetTransport t, SnapshotOrder order)
    {
        if (Mode == SessionMode.Host) unchecked { Round++; }
        else FirstRound = order.NextRound;
        t.Send(new[] { (byte)NetMessage.Restart, Round }, reliable: true);
        if (t is LatencyTransport lt) lt.Flush(all: true);
    }

    /// <summary>Die Gegenseite hat neu gestartet. Nur der Host zählt; seine Nachricht nennt dem Gast die neue Runde.</summary>
    public static void ReceiveRestart(byte[] message)
    {
        if (Mode == SessionMode.Host) unchecked { Round++; }
        else FirstRound = message.Length > 1 ? message[1] : null;
    }

    /// <summary>Einmal pro Programmstart: Steam versuchen, Kommandozeile auswerten.</summary>
    public static void Boot()
    {
        if (s_cmdlineHandled) return;
        s_cmdlineHandled = true;
        var args = OS.GetCmdlineUserArgs();
        string? lat = args.FirstOrDefault(a => a.StartsWith("--net-latency="));
        if (lat != null && double.TryParse(lat["--net-latency=".Length..], out var ms)) SimulatedLatencyMs = ms;

        bool wantsSteam = !args.Contains("--no-steam") && !args.Contains("--smoke-test") && !args.Contains("--benchmark")
                          && !args.Any(a => a.StartsWith("--net-smoke"));
        if (wantsSteam && SteamTransport.TryInit()) Invites = new SteamTransport.InviteListener();

        int port = EnetTransport.DefaultPort;
        string? portArg = args.FirstOrDefault(a => a.StartsWith("--port="));
        if (portArg != null) int.TryParse(portArg["--port=".Length..], out port);
        string? join = args.FirstOrDefault(a => a.StartsWith("--join="));
        if (args.Contains("--host")) HostEnet(port);
        else if (join != null) JoinEnet(join["--join=".Length..], port);
        else if (args.Contains("--steam-host")) HostSteam();
        else if (SteamTransport.Available && SteamTransport.LobbyFromCommandLine() is { } lobby) JoinSteam(lobby);
    }

    public static string? HostEnet(int port = EnetTransport.DefaultPort)
    {
        try { Start(EnetTransport.Listen(port), host: true); return null; }
        catch (Exception e) { return e.Message; }
    }

    public static string? JoinEnet(string address, int port = EnetTransport.DefaultPort)
    {
        try
        {
            Start(EnetTransport.Connect(address, port), host: false);
            s_rejoin = () => EnetTransport.Connect(address, port);
            return null;
        }
        catch (Exception e) { return e.Message; }
    }

    public static string? HostSteam()
    {
        if (!SteamTransport.Available) return SteamTransport.InitError;
        Start(SteamTransport.Host(), host: true);
        return null;
    }

    public static void JoinSteam(ulong lobby)
    {
        if (!SteamTransport.Available) return;
        Start(SteamTransport.Join(lobby), host: false);
        s_rejoin = () => SteamTransport.Join(lobby);
    }

    // ---------- Wiederverbinden (Review-Paket C-15) ----------

    /// <summary>So lange wartet der Host pausiert auf den Gast, und so lange versucht der Gast es erneut.</summary>
    public const float ReconnectSeconds = 60f;

    private static Func<INetTransport>? s_rejoin;

    /// <summary>Host: der Gast war verbunden und ist weg; die Verbindung lauscht weiter.</summary>
    public static bool PeerLost => s_raw is EnetTransport { LostPeer: true } || s_raw is SteamTransport { LostPeer: true };

    /// <summary>Host: Gast ist wieder da (Hello empfangen).</summary>
    public static void PeerBack()
    {
        if (s_raw is EnetTransport e) e.LostPeer = false;
        if (s_raw is SteamTransport st) st.LostPeer = false;
    }

    /// <summary>Gast: weiß, wohin er zurück kann.</summary>
    public static bool CanRejoin => s_rejoin != null;

    /// <summary>Gast: alte Verbindung weg, neue zum selben Host aufbauen. Modus und Seed bleiben.</summary>
    public static void Rejoin()
    {
        if (s_rejoin == null) return;
        Transport?.Dispose();
        try
        {
            s_raw = s_rejoin();
            Transport = Wrap(s_raw);
        }
        catch (Exception)
        {
            s_raw = null;
            Transport = null;
        }
        s_helloSent = false;
    }

    /// <summary>Nur für den Netz-Smoke-Test: Verbindung hart kappen, ohne die Sitzung zu beenden.</summary>
    public static void DropForTest()
    {
        Transport?.Dispose();
    }

    public enum RejoinResult { Waiting, SameRun, NewRun, WrongVersion }

    /// <summary>
    /// Gast beim Wiederverbinden: Verbindung pumpen, Hello schicken, auf Welcome warten. Andere Nachrichten werden
    /// verworfen, bis der Host bestätigt hat; danach kommen wieder volle Snapshots. Anderer Seed = Host hat eine neue
    /// Runde, dann lädt der Gast neu.
    /// </summary>
    public static RejoinResult PumpRejoin()
    {
        if (Transport == null) return RejoinResult.Waiting;
        s_inbox.Clear();
        Transport.Poll(s_inbox);
        if (Transport.State == TransportState.Connected && !s_helloSent)
        {
            Protocol.WriteHello(s_writer);
            Transport.Send(s_writer.Written, reliable: true);
            s_helloSent = true;
        }
        foreach (var m in s_inbox)
        {
            if (m.Length < 3 || (NetMessage)m[0] != NetMessage.Welcome) continue;
            var r = new ByteReader(m);
            r.Byte();
            if (r.UShort() != Protocol.Version) return RejoinResult.WrongVersion;
            var (seed, biome, vehicle, shift, mode, arg, onboarding) = Protocol.ReadWelcome(ref r);
            FirstRound = null;
            Onboarding = onboarding;
            var kind = ZweiAmSteuer.Core.Vehicle.Vehicles.FromByte(vehicle);
            var level = ZweiAmSteuer.Core.Run.ShiftRules.Clamp(shift);
            if (seed == Seed && Biomes.FromByte(biome) == Biome && kind == Vehicle && level == Shift && mode == GameMode) return RejoinResult.SameRun;
            Seed = seed;
            Shift = level;
            Biome = Biomes.FromByte(biome);
            Vehicle = kind;
            GameMode = mode;
            ModeArg = arg;
            return RejoinResult.NewRun;
        }
        return RejoinResult.Waiting;
    }

    private static INetTransport? s_raw;
    private static bool s_isHost;

    /// <summary>Dieser Rechner hat die Verbindung geöffnet (Host-Seite).</summary>
    public static bool IsHostSide => s_isHost;

    private static void Start(INetTransport t, bool host)
    {
        // Vor Close: Der Host behält seinen gewählten Modus. Danach gesetzt, warf Close ihn beim ersten Lauschen auf
        // Koop zurück, und der Gast eines Duells oder Rennens landete in der Koop-Schicht (Befund 30.12.2026).
        s_isHost = host;
        Close(silent: true);
        s_raw = t;
        Transport = Wrap(t);
        s_helloSent = false;
        Status = t.Description;
    }

    /// <summary>
    /// Lobby-Phase (noch lokal spielen): Verbindung pumpen, Handshake. Gibt true zurück, wenn die Szene im neuen
    /// Modus neu starten soll.
    /// </summary>
    public static bool PumpLobby()
    {
        if (Invites?.AcceptedLobby is { } lobby && Mode == SessionMode.Local)
        {
            PendingBanner = $"NET_INVITE|{Invites.FromFriend}";
            Invites.AcceptedLobby = null;
            JoinSteam(lobby);
        }
        if (Transport == null) return false;

        s_inbox.Clear();
        Transport.Poll(s_inbox);
        if (Transport.State == TransportState.Disconnected)
        {
            Close(silent: false);
            return false;
        }
        Status = (s_raw as SteamTransport)?.Status is { Length: > 0 } st ? st : Transport.Description;

        // Gast: sobald verbunden, Hello schicken.
        bool isHostSide = s_isHost;
        if (!isHostSide && Transport.State == TransportState.Connected && !s_helloSent)
        {
            Protocol.WriteHello(s_writer);
            Transport.Send(s_writer.Written, reliable: true);
            s_helloSent = true;
        }

        foreach (var m in s_inbox)
        {
            if (m.Length < 3) continue;
            var r = new ByteReader(m);
            var type = (NetMessage)r.Byte();
            ushort version = r.UShort();
            if (version != Protocol.Version)
            {
                PendingBanner = "NET_VERSION";
                Close(silent: true);
                return false;
            }
            if (type == NetMessage.Hello && isHostSide)
            {
                Seed = (uint)(Time.GetTicksUsec() & 0x7FFFFFFF) | 1u;
                Protocol.WriteWelcome(s_writer, Seed, (byte)Biome, (byte)Vehicle, (byte)Shift, GameMode, ModeArg, Onboarding);
                Transport.Send(s_writer.Written, reliable: true);
                Mode = SessionMode.Host;
                PendingBanner = "NET_CONNECTED";
                return true;
            }
            if (type == NetMessage.Welcome && !isHostSide)
            {
                var (seed, biome, vehicle, shift, mode, arg, onboarding) = Protocol.ReadWelcome(ref r);
                Seed = seed;
                FirstRound = null;
                Onboarding = onboarding;
                Shift = ZweiAmSteuer.Core.Run.ShiftRules.Clamp(shift);
                Biome = Biomes.FromByte(biome);
                Vehicle = ZweiAmSteuer.Core.Vehicle.Vehicles.FromByte(vehicle);
                GameMode = mode;
                ModeArg = arg;
                Mode = SessionMode.Guest;
                PendingBanner = "NET_CONNECTED";
                return true;
            }
        }
        return false;
    }

    /// <summary>Im Spiel: Verbindung verloren oder F12. Zurück zu lokal.</summary>
    public static void Close(bool silent)
    {
        if (Transport != null)
        {
            // Absichtlich beendet: Gegenseite soll nicht 60 s aufs Wiederverbinden warten.
            if (Transport.State == TransportState.Connected)
            {
                Transport.Send(new[] { (byte)NetMessage.Bye }, reliable: true);
                if (Transport is LatencyTransport lt) lt.Flush(all: true);
            }
            Transport.Dispose();
            Transport = null;
            s_raw = null;
            if (!silent) PendingBanner = "NET_LOST";
        }
        // Der Gast spielt nach dem Trennen wieder seinen eigenen Modus, der Host behält seine Wahl.
        if (!s_isHost) { GameMode = NetGameMode.Coop; ModeArg = 0; Onboarding = 0; }
        Mode = SessionMode.Local;
        Status = "";
        Seed = 2026;
        s_rejoin = null;
    }
}
