using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Automatischer Testlauf, der einen Run steuert und am Ende mit „… OK“ oder „… FEHLER“ und Exit-Code 0/1 endet
/// (Review-Paket C-06). Die Skripte selbst liegen in <c>game/src/Testing/</c> und werden nur mit dem Build-Schalter
/// <c>TESTSKRIPTE</c> mitgebaut (Standard: an, damit CI und EXE-Smoke-Test sie nutzen). <see cref="Main"/> kennt nur
/// diese Basisklasse und ruft ihre Haken an festen Stellen im Tick auf; alles ist standardmäßig wirkungslos.
/// </summary>
public abstract class RunScript
{
    protected RunScript(Main main) => Main = main;

    protected Main Main { get; }

    /// <summary>Feste Geräte (Pad 0 und Pad 1), keine Gerätesuche und kein An-/Abstecken.</summary>
    public virtual bool FixedPads => true;

    /// <summary>Direkt in die Arena: kein Hauptmenü, kein Hof (das Skript startet den Hof bei Bedarf selbst).</summary>
    public virtual bool SkipsHof => true;

    /// <summary>Der Schütze zielt fest zehn Meter rechts vom Wagen.</summary>
    public virtual bool AimsAhead => false;

    /// <summary>Sprache, wenn weder <c>--lang=</c> noch ein früherer Run sie vorgibt (null: Systemsprache).</summary>
    public virtual string? DefaultLanguage => null;

    /// <summary>Einmal am Ende von <c>Main._Ready</c>, wenn Kampf, Karten und Fahrzeug stehen.</summary>
    public virtual void Prepare() { }

    /// <summary>Jedes Physik-Bild vor allem anderen, auch im Hauptmenü (Simulation steht dann).</summary>
    public virtual void Frame() { }

    /// <summary>Vor dem Handshake im lokalen Modus (Netztests verbinden neu oder geben auf).</summary>
    public virtual void Lobby() { }

    /// <summary>Eingaben beider Spieler für diesen Tick setzen. False: Main liest die echten Geräte.</summary>
    public virtual bool Fill(uint tick, PlayerInputPacket[] packets) => false;

    /// <summary>Eingabe dieses Rechners in Online-Sitzungen (Host und Gast). Null: echtes Gerät.</summary>
    public virtual PlayerInputPacket? LocalPacket(uint tick) => null;

    /// <summary>Rechenzeit des Kampf-Ticks in Millisekunden (Benchmark).</summary>
    public virtual void Record(double ms) { }

    /// <summary>Nach jedem Tick prüfen, auch nach Rundenende; beendet das Programm, wenn das Ergebnis feststeht.</summary>
    public virtual void Check(uint tick) { }

    /// <summary>Gast vor dem Empfang: Test für Verbindungsabbruch und Wiederverbinden.</summary>
    public virtual void BeforeGuestReceive(uint tick) { }

    /// <summary>Host, bevor ein Snapshot rausgeht: Der Netztest hält den Zustand für den Vergleich fest.</summary>
    public virtual void SnapshotSent(uint hostTick, in Core.Net.VehicleNetState vehicle) { }

    /// <summary>Gast, gleich nach dem Übernehmen eines Snapshots und vor der eigenen Vorhersage.</summary>
    public virtual void SnapshotApplied(uint hostTick, in Core.Net.VehicleNetState vehicle) { }

    /// <summary>Die Gegenseite ist weg oder hat beendet.</summary>
    public virtual void PeerGone(string why) { }
}
