using System;
using ZweiAmSteuer.Core.Input;

namespace ZweiAmSteuer.Core.Cards;

/// <summary>Wie eine Kartenwahl entschieden wurde (für Banner und Tests).</summary>
public enum DraftResolution : byte
{
    /// <summary>Beide wählen dieselbe Karte: rastet sofort ein, +10 % Bonus-XP.</summary>
    TeamSpirit,
    /// <summary>Uneinig nach 6 s: das Kapitäns-Token entscheidet und wechselt zum Partner.</summary>
    Captain,
    /// <summary>Nur einer hat gewählt.</summary>
    SingleVote,
    /// <summary>Keiner hat gewählt: Karte unter dem Cursor des Kapitäns.</summary>
    Timeout,
    /// <summary>Solo-Doppelsteuerung: eine Stimme reicht.</summary>
    Solo,
}

public readonly record struct DraftResult(int CardIndex, DraftResolution Resolution, int DecidedBy);

/// <summary>Kanten-Eingaben eines Spielers in der Kartenwahl.</summary>
public readonly record struct DraftInput(bool Left, bool Right, bool Confirm, bool Veto)
{
    public const float StickThreshold = 0.5f;

    /// <summary>
    /// Aus zwei aufeinanderfolgenden neutralen Paketen: Stick/A-D bewegt den Cursor, Drift-Taste (A/LB bzw. Leertaste)
    /// wählt, Sonderwaffen-Taste (Y bzw. Q) legt das Veto ein. Läuft auf dem Host, deshalb online wie lokal gleich.
    /// </summary>
    public static DraftInput FromPackets(in PlayerInputPacket previous, in PlayerInputPacket current)
    {
        bool leftNow = current.StickLeft.X <= -StickThreshold, leftBefore = previous.StickLeft.X <= -StickThreshold;
        bool rightNow = current.StickLeft.X >= StickThreshold, rightBefore = previous.StickLeft.X >= StickThreshold;
        return new DraftInput(
            leftNow && !leftBefore,
            rightNow && !rightBefore,
            current.Has(InputButtons.Drift) && !previous.Has(InputButtons.Drift),
            current.Has(InputButtons.Special) && !previous.Has(InputButtons.Special));
    }
}

/// <summary>
/// Kartenwahl beim gemeinsamen Level-up (GDD 7.2): 6 s Bullet-Time (einstellbar 12 s oder ohne Uhr, die erste Wahl immer ohne), drei Karten, Einigkeit gibt „Teamgeist!“,
/// sonst entscheidet das Kapitäns-Token, das danach zum Partner wechselt. Jeder Spieler hat ein Veto pro Run.
/// Spieler sind 0 und 1 (Peer 1 und 2). Rein logisch, der Host rechnet sie, der Gast zeigt sie nur an.
/// </summary>
public sealed class CardDraft
{
    public const float Duration = 6f;
    /// <summary>Längere Bedenkzeit aus den Einstellungen (KI-Gutachten 11.12.2026: 6 s reichen nicht zum Lesen und Verhandeln).</summary>
    public const float LongDuration = 12f;
    /// <summary>90 % Zeitlupe während der Wahl.</summary>
    public const float TimeScale = 0.1f;
    public const float TeamSpiritXpBonus = 0.10f;
    public const int NoVote = -1;

    private readonly int[] _offer = { -1, -1, -1 };
    private readonly int[] _cursor = new int[2];
    private readonly int[] _vote = { NoVote, NoVote };
    private readonly bool[] _vetoAvailable = { true, true };

    public bool Active { get; private set; }
    public bool Solo { get; private set; }
    public float TimeLeft { get; private set; }

    /// <summary>Bedenkzeit je Wahl in Sekunden; 0 = ohne Uhr (Spiel pausiert, bis beide gewählt haben).</summary>
    public float Limit { get; set; } = Duration;

    /// <summary>Die erste Wahl jeder Schicht läuft immer ohne Uhr, damit man die Karten in Ruhe lesen kann.</summary>
    public bool FirstWithoutTimer { get; set; }

    /// <summary>Diese Wahl läuft ohne Uhr: Das Spiel steht, bis beide gewählt haben (bei Uneinigkeit entscheidet der Kapitän).</summary>
    public bool Untimed { get; private set; }

    /// <summary>Zeitfaktor fürs Spiel während der Wahl: Zeitlupe mit Uhr, Stillstand ohne.</summary>
    public float CurrentTimeScale => Untimed ? 0f : TimeScale;

    /// <summary>Volle Bedenkzeit dieser Wahl (für den Balken), 0 ohne Uhr.</summary>
    public float CurrentLimit => Untimed ? 0f : Limit;
    /// <summary>Wie oft die gewählte Karte zählt: 2 = Doppel-Aufwertung (<see cref="DraftPacer"/>, Gutachten 18.12.2026, Punkt 17).</summary>
    public int Multiplier { get; private set; } = 1;
    /// <summary>Spieler (0/1), der gerade das Kapitäns-Token hat.</summary>
    public int Captain { get; private set; }
    /// <summary>Wie viele Wahlen schon entschieden wurden (für Anzeige-Wechsel beim Gast).</summary>
    public int Round { get; private set; }
    /// <summary>Ergebnis der letzten Wahl (Banner und Ton auf Host und Gast).</summary>
    public int LastCard { get; private set; } = -1;
    public DraftResolution LastResolution { get; private set; }
    public int LastDecidedBy { get; private set; }

    /// <summary>Karten-Index je Platz, -1 = leer oder per Veto gestrichen.</summary>
    public ReadOnlySpan<int> Offer => _offer;
    public int CursorOf(int player) => _cursor[player];
    public int VoteOf(int player) => _vote[player];
    public bool VetoAvailable(int player) => _vetoAvailable[player];

    public int RemainingCards
    {
        get
        {
            int n = 0;
            foreach (int c in _offer) if (c >= 0) n++;
            return n;
        }
    }

    public event Action<int, int>? Vetoed; // Spieler, Platz

    public void ResetRun()
    {
        Active = false;
        Captain = 0;
        Round = 0;
        _vetoAvailable[0] = _vetoAvailable[1] = true;
    }

    public void Begin(ReadOnlySpan<int> offer, bool solo, int multiplier = 1)
    {
        if (offer.Length == 0) throw new ArgumentException("Keine Karten im Angebot", nameof(offer));
        Multiplier = Math.Clamp(multiplier, 1, DraftPacer.MaxMultiplier);
        for (int s = 0; s < _offer.Length; s++) _offer[s] = s < offer.Length ? offer[s] : -1;
        Active = true;
        Solo = solo;
        Untimed = Limit <= 0f || (FirstWithoutTimer && Round == 0);
        TimeLeft = Untimed ? 0f : Limit;
        for (int p = 0; p < 2; p++)
        {
            _vote[p] = NoVote;
            _cursor[p] = FirstSlot();
        }
    }

    /// <summary>Eingabe eines Spielers. Gibt ein Ergebnis zurück, wenn die Wahl dadurch entschieden ist.</summary>
    public DraftResult? Input(int player, DraftInput input)
    {
        if (!Active) return null;
        if (input.Left) _cursor[player] = Step(_cursor[player], -1);
        if (input.Right) _cursor[player] = Step(_cursor[player], +1);

        if (input.Veto && TryVeto(player)) return null;

        if (input.Confirm && _offer[_cursor[player]] >= 0)
        {
            _vote[player] = _cursor[player];
            if (Solo) return Finish(_vote[player], DraftResolution.Solo, player);
            if (_vote[0] != NoVote && _vote[0] == _vote[1]) return Finish(_vote[0], DraftResolution.TeamSpirit, player);
        }
        return null;
    }

    /// <summary>Zeit läuft in echter Zeit (nicht in Zeitlupe).</summary>
    public DraftResult? Update(float realDt)
    {
        if (!Active) return null;
        int cap = Captain, partner = 1 - Captain;
        if (Untimed)
        {
            // Ohne Uhr: warten, bis beide gewählt haben; uneinig entscheidet der Kapitän sofort.
            if (Solo || _vote[0] == NoVote || _vote[1] == NoVote) return null;
            var u = Finish(_vote[cap], DraftResolution.Captain, cap);
            Captain = partner;
            return u;
        }
        TimeLeft -= realDt;
        if (TimeLeft > 0f) return null;
        TimeLeft = 0f;

        if (Solo) return Finish(_vote[cap] != NoVote ? _vote[cap] : _cursor[cap], DraftResolution.Solo, cap);
        bool capVoted = _vote[cap] != NoVote, partnerVoted = _vote[partner] != NoVote;
        if (capVoted && partnerVoted)
        {
            // Uneinig (gleich wäre schon eingerastet): Kapitän bekommt seinen Wunsch, Token wechselt.
            var r = Finish(_vote[cap], DraftResolution.Captain, cap);
            Captain = partner;
            return r;
        }
        if (capVoted) return Finish(_vote[cap], DraftResolution.SingleVote, cap);
        if (partnerVoted) return Finish(_vote[partner], DraftResolution.SingleVote, partner);
        int slot = _offer[_cursor[cap]] >= 0 ? _cursor[cap] : FirstSlot();
        return Finish(slot, DraftResolution.Timeout, cap);
    }

    private bool TryVeto(int player)
    {
        int slot = _cursor[player];
        if (!_vetoAvailable[player] || _offer[slot] < 0 || RemainingCards <= 1) return false;
        _vetoAvailable[player] = false;
        _offer[slot] = -1;
        for (int p = 0; p < 2; p++)
        {
            if (_vote[p] == slot) _vote[p] = NoVote;
            if (_offer[_cursor[p]] < 0) _cursor[p] = Step(_cursor[p], +1);
        }
        Vetoed?.Invoke(player, slot);
        return true;
    }

    private DraftResult Finish(int slot, DraftResolution how, int decidedBy)
    {
        Active = false;
        Round++;
        LastCard = _offer[slot];
        LastResolution = how;
        LastDecidedBy = decidedBy;
        return new DraftResult(_offer[slot], how, decidedBy);
    }

    private int FirstSlot()
    {
        for (int s = 0; s < _offer.Length; s++) if (_offer[s] >= 0) return s;
        return 0;
    }

    private int Step(int slot, int dir)
    {
        for (int k = 1; k <= _offer.Length; k++)
        {
            int s = ((slot + dir * k) % _offer.Length + _offer.Length) % _offer.Length;
            if (_offer[s] >= 0) return s;
        }
        return slot;
    }

    /// <summary>Zustand fürs Netz (Host → Gast).</summary>
    public void Write(Net.ByteWriter w)
    {
        byte flags = (byte)((Active ? 1 : 0) | (Solo ? 2 : 0) | (_vetoAvailable[0] ? 4 : 0) | (_vetoAvailable[1] ? 8 : 0) | (Captain == 1 ? 16 : 0) | (Untimed ? 32 : 0) | (Multiplier >= 2 ? 64 : 0));
        w.Byte(flags);
        w.Byte((byte)Round);
        w.Half(TimeLeft);
        for (int s = 0; s < 3; s++) w.Byte((byte)(_offer[s] + 1));
        for (int p = 0; p < 2; p++)
        {
            w.Byte((byte)_cursor[p]);
            w.Byte((byte)(_vote[p] + 1));
        }
        w.Byte((byte)(LastCard + 1));
        w.Byte((byte)((byte)LastResolution | LastDecidedBy << 4));
    }

    public void Read(ref Net.ByteReader r)
    {
        byte flags = r.Byte();
        Active = (flags & 1) != 0;
        Solo = (flags & 2) != 0;
        _vetoAvailable[0] = (flags & 4) != 0;
        _vetoAvailable[1] = (flags & 8) != 0;
        Captain = (flags & 16) != 0 ? 1 : 0;
        Untimed = (flags & 32) != 0;
        Multiplier = (flags & 64) != 0 ? 2 : 1;
        Round = r.Byte();
        TimeLeft = r.Half();
        Limit = Untimed ? Limit : Math.Max(Limit, TimeLeft);
        for (int s = 0; s < 3; s++) _offer[s] = r.Byte() - 1;
        for (int p = 0; p < 2; p++)
        {
            _cursor[p] = r.Byte();
            _vote[p] = r.Byte() - 1;
        }
        LastCard = r.Byte() - 1;
        byte last = r.Byte();
        LastResolution = (DraftResolution)(last & 0x0F);
        LastDecidedBy = last >> 4;
    }
}
