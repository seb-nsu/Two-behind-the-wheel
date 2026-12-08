using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Godot;
using Steamworks;
using ZweiAmSteuer.Core.Net;

namespace ZweiAmSteuer.Net;

/// <summary>
/// Steamworks-Anbindung (Aufgabe 1.13): Lobby nur für Freunde, Einladung über das Steam-Overlay, Verbindung über
/// Steam Networking Sockets mit Valves Relay (SDR, keine eigenen Server). Der Prototyp nutzt die öffentliche
/// Test-App-ID 480 („Spacewar“), bis das Partnerkonto eine eigene ID liefert.
/// <para>Ablauf Host: <see cref="Host"/> → Lobby → Overlay „Freunde einladen“ → Gast verbindet sich P2P.
/// Ablauf Gast: Einladung im Steam-Overlay annehmen (Spiel muss laufen) → Lobby beitreten → P2P zum Lobby-Besitzer.</para>
/// </summary>
public sealed class SteamTransport : INetTransport
{
    public const uint TestAppId = 480;

    /// <summary>
    /// App-ID: <c>--steam-app-id=…</c>, sonst <c>steam_appid.txt</c> neben der ausführbaren Datei oder im Projekt,
    /// sonst die Test-ID 480. Sobald das Partnerkonto die eigene ID liefert, kommt sie in <c>game/steam_appid.txt</c>.
    /// </summary>
    public static uint AppId { get; } = ReadAppId();

    private static uint ReadAppId()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
            if (a.StartsWith("--steam-app-id=") && uint.TryParse(a[15..], out var fromArg)) return fromArg;
        string[] candidates =
        {
            System.IO.Path.Combine(System.IO.Path.GetDirectoryName(OS.GetExecutablePath()) ?? "", "steam_appid.txt"),
            ProjectSettings.GlobalizePath("res://steam_appid.txt"),
        };
        foreach (var f in candidates)
        {
            try
            {
                if (System.IO.File.Exists(f) && uint.TryParse(System.IO.File.ReadAllText(f).Trim(), out var id)) return id;
            }
            catch (System.IO.IOException) { }
        }
        return TestAppId;
    }
    private const int VirtualPort = 0;
    private const string LobbyKey = "zwei_am_steuer";

    private static bool s_initialized;
    private static string s_initError = "";

    // Callbacks müssen referenziert bleiben, sonst sammelt der GC sie ein.
    private Callback<SteamNetConnectionStatusChangedCallback_t>? _statusChanged;
    private CallResult<LobbyCreated_t>? _lobbyCreated;
    private CallResult<LobbyEnter_t>? _lobbyEntered;

    private readonly IntPtr[] _messages = new IntPtr[64];
    private HSteamListenSocket _listen = HSteamListenSocket.Invalid;
    private HSteamNetConnection _conn = HSteamNetConnection.Invalid;
    private CSteamID _lobby = CSteamID.Nil;
    private bool _isHost;

    public static bool Available => s_initialized;
    public static string InitError => s_initError;

    /// <summary>Einmal beim Start. Ohne laufenden Steam-Client bleibt Steam aus (ENet geht trotzdem).</summary>
    public static bool TryInit()
    {
        if (s_initialized) return true;
        try
        {
            SteamNative.Register();
            // Statt steam_appid.txt: Steam liest die App-ID beim Init aus der Umgebung.
            System.Environment.SetEnvironmentVariable("SteamAppId", AppId.ToString());
            System.Environment.SetEnvironmentVariable("SteamGameId", AppId.ToString());
            if (!Packsize.Test()) { s_initError = "Packsize falsch (falsche Steamworks.NET-Plattform)"; return false; }
            // Ausgelieferte Fassung mit eigener App-ID: ohne Steam-Start über Steam neu starten lassen.
            if (AppId != TestAppId && OS.HasFeature("template") && SteamAPI.RestartAppIfNecessary(new AppId_t(AppId)))
            {
                s_initError = "Neustart über Steam";
                ((SceneTree)Engine.GetMainLoop()).Quit();
                return false;
            }
            if (!SteamAPI.Init()) { s_initError = "Steam läuft nicht oder ist nicht eingeloggt"; return false; }
            SteamNetworkingUtils.InitRelayNetworkAccess();
            s_initialized = true;
            GD.Print($"Steam bereit: {SteamFriends.GetPersonaName()} (App {SteamUtils.GetAppID()}), Bibliothek {SteamNative.LoadedFrom}");
            return true;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or TypeInitializationException)
        {
            s_initError = $"Steam-Bibliothek fehlt ({e.GetType().Name})";
            return false;
        }
    }

    /// <summary>Pro Frame (auch ohne Verbindung, damit Einladungen ankommen).</summary>
    public static void RunCallbacks()
    {
        if (s_initialized) SteamAPI.RunCallbacks();
    }

    public static void Shutdown()
    {
        if (!s_initialized) return;
        SteamAPI.Shutdown();
        s_initialized = false;
    }

    private SteamTransport() { }

    public TransportState State { get; private set; } = TransportState.Idle;
    public string Description { get; private set; } = "Steam";
    /// <summary>Host: der Gast war verbunden und ist weg (Host wartet weiter).</summary>
    public bool LostPeer { get; set; }
    /// <summary>Für die Anzeige: was gerade passiert (Lobby, Einladung, verbunden mit …).</summary>
    public string Status { get; private set; } = "";

    /// <summary>Host: Lobby anlegen, auf P2P-Verbindungen hören und das Einladungs-Overlay öffnen.</summary>
    public static SteamTransport Host()
    {
        var t = new SteamTransport { _isHost = true, State = TransportState.Connecting, Description = "Steam Host" };
        t.HookCallbacks();
        t._listen = SteamNetworkingSockets.CreateListenSocketP2P(VirtualPort, 0, null);
        t._lobbyCreated = CallResult<LobbyCreated_t>.Create(t.OnLobbyCreated);
        t._lobbyCreated.Set(SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly, 2));
        t.Status = "Lobby wird angelegt …";
        return t;
    }

    /// <summary>Gast: einer Lobby beitreten (aus Einladung oder <c>+connect_lobby</c>).</summary>
    public static SteamTransport Join(ulong lobbyId)
    {
        var t = new SteamTransport { _isHost = false, State = TransportState.Connecting, Description = "Steam Gast" };
        t.HookCallbacks();
        t._lobbyEntered = CallResult<LobbyEnter_t>.Create(t.OnLobbyEntered);
        t._lobbyEntered.Set(SteamMatchmaking.JoinLobby(new CSteamID(lobbyId)));
        t.Status = "Trete Lobby bei …";
        return t;
    }

    /// <summary>Wartet auf Einladungen, solange kein Spiel verbunden ist. Liefert die Lobby, wenn eine angenommen wurde.</summary>
    public sealed class InviteListener : IDisposable
    {
        private readonly Callback<GameLobbyJoinRequested_t> _cb;
        public ulong? AcceptedLobby { get; set; }
        public string? FromFriend { get; private set; }

        public InviteListener()
        {
            _cb = Callback<GameLobbyJoinRequested_t>.Create(r =>
            {
                AcceptedLobby = r.m_steamIDLobby.m_SteamID;
                FromFriend = FriendName(r.m_steamIDFriend);
            });
        }

        public void Dispose() => _cb.Dispose();
    }

    /// <summary>Lobby-Id aus der Kommandozeile, wenn Steam das Spiel über eine Einladung gestartet hat.</summary>
    public static ulong? LobbyFromCommandLine()
    {
        var args = OS.GetCmdlineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "+connect_lobby" && ulong.TryParse(args[i + 1], out var id)) return id;
        return null;
    }

    private void HookCallbacks()
    {
        _statusChanged = Callback<SteamNetConnectionStatusChangedCallback_t>.Create(OnStatusChanged);
    }

    private void OnLobbyCreated(LobbyCreated_t r, bool ioFailure)
    {
        if (ioFailure || r.m_eResult != EResult.k_EResultOK)
        {
            Status = $"Lobby fehlgeschlagen ({r.m_eResult})";
            State = TransportState.Disconnected;
            return;
        }
        _lobby = new CSteamID(r.m_ulSteamIDLobby);
        SteamMatchmaking.SetLobbyData(_lobby, LobbyKey, "1");
        SteamFriends.ActivateGameOverlayInviteDialog(_lobby);
        Status = "Lobby offen – lade im Steam-Overlay einen Freund ein";
    }

    private void OnLobbyEntered(LobbyEnter_t r, bool ioFailure)
    {
        if (ioFailure || r.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
        {
            Status = "Lobby-Beitritt fehlgeschlagen";
            State = TransportState.Disconnected;
            return;
        }
        _lobby = new CSteamID(r.m_ulSteamIDLobby);
        var owner = SteamMatchmaking.GetLobbyOwner(_lobby);
        var identity = new SteamNetworkingIdentity();
        identity.SetSteamID(owner);
        _conn = SteamNetworkingSockets.ConnectP2P(ref identity, VirtualPort, 0, null);
        Status = $"Verbinde mit {FriendName(owner)} über Steam-Relay …";
    }

    /// <summary>Steam-Name eines Freundes; der Streamer-Modus blendet ihn im Bild aus (<see cref="Clips.ClipSettings.PrivateNames"/>).</summary>
    private static string FriendName(CSteamID id)
    {
        string name = SteamFriends.GetFriendPersonaName(id);
        Clips.ClipSettings.PrivateNames.Add(name);
        return name;
    }

    private void OnStatusChanged(SteamNetConnectionStatusChangedCallback_t cb)
    {
        var info = cb.m_info;
        switch (info.m_eState)
        {
            case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connecting:
                if (_isHost && info.m_hListenSocket == _listen)
                {
                    if (_conn != HSteamNetConnection.Invalid)
                    {
                        SteamNetworkingSockets.CloseConnection(cb.m_hConn, 0, "Lobby voll", false);
                        break;
                    }
                    if (SteamNetworkingSockets.AcceptConnection(cb.m_hConn) == EResult.k_EResultOK) _conn = cb.m_hConn;
                }
                break;
            case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected:
                if (cb.m_hConn != _conn) break;
                State = TransportState.Connected;
                // Lobby zu, sobald der Partner da ist: kein Dritter kann mehr beitreten (Review C-14).
                if (_isHost && _lobby != CSteamID.Nil) SteamMatchmaking.SetLobbyJoinable(_lobby, false);
                Status = $"Verbunden mit {FriendName(info.m_identityRemote.GetSteamID())}";
                break;
            case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer:
            case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally:
                if (cb.m_hConn != _conn) break;
                SteamNetworkingSockets.CloseConnection(cb.m_hConn, 0, "", false);
                _conn = HSteamNetConnection.Invalid;
                if (_isHost)
                {
                    // Host wartet weiter auf demselben Listen-Socket; der Gast darf zurück in die Lobby (C-15).
                    if (_lobby != CSteamID.Nil) SteamMatchmaking.SetLobbyJoinable(_lobby, true);
                    State = TransportState.Connecting;
                    LostPeer = true;
                }
                else State = TransportState.Disconnected;
                Status = $"Verbindung getrennt ({info.m_eEndReason})";
                break;
        }
    }

    public void Send(ReadOnlySpan<byte> message, bool reliable)
    {
        if (State != TransportState.Connected) return;
        int flags = (reliable ? Constants.k_nSteamNetworkingSend_Reliable : Constants.k_nSteamNetworkingSend_Unreliable)
                    | Constants.k_nSteamNetworkingSend_NoNagle;
        unsafe
        {
            fixed (byte* p = message)
                SteamNetworkingSockets.SendMessageToConnection(_conn, (IntPtr)p, (uint)message.Length, flags, out _);
        }
    }

    public void Poll(List<byte[]> received)
    {
        if (_conn == HSteamNetConnection.Invalid) return;
        while (true)
        {
            int n = SteamNetworkingSockets.ReceiveMessagesOnConnection(_conn, _messages, _messages.Length);
            if (n <= 0) break;
            for (int i = 0; i < n; i++)
            {
                var msg = Marshal.PtrToStructure<SteamNetworkingMessage_t>(_messages[i]);
                var data = new byte[msg.m_cbSize];
                Marshal.Copy(msg.m_pData, data, 0, msg.m_cbSize);
                received.Add(data);
                SteamNetworkingMessage_t.Release(_messages[i]);
            }
            if (n < _messages.Length) break;
        }
    }

    public void Dispose()
    {
        if (_conn != HSteamNetConnection.Invalid) SteamNetworkingSockets.CloseConnection(_conn, 0, "Tschüss", true);
        if (_listen != HSteamListenSocket.Invalid) SteamNetworkingSockets.CloseListenSocket(_listen);
        if (_lobby != CSteamID.Nil) SteamMatchmaking.LeaveLobby(_lobby);
        _statusChanged?.Dispose();
        _lobbyCreated?.Dispose();
        _lobbyEntered?.Dispose();
        _conn = HSteamNetConnection.Invalid;
        State = TransportState.Disconnected;
    }
}
