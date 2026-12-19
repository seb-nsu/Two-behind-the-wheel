using System;
using System.Collections.Generic;
using System.Linq;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.Core.Run;

/// <summary>Zustand einer Karte im Kartenpool der Firmenzentrale.</summary>
public enum PoolCardState : byte
{
    /// <summary>Im Pool, wird angeboten.</summary>
    InPool,
    /// <summary>Noch nicht freigeschaltet (kostet Trinkgeld).</summary>
    Locked,
    /// <summary>Über die Sperrliste herausgenommen (GDD 7.2), kostenlos wieder hereinzunehmen.</summary>
    Banned,
}

/// <summary>
/// Firmenzentrale, zweite Stufe (Plan 5.5, 07.12.2026): Kartenpool mit Freischaltung und Sperrliste, Biom-Freischaltung
/// durch Lieferstopps und Duo-Statistik (wer wie lange gefahren ist, wer am Steuer saß, als der Wagen zerlegt wurde).
/// </summary>
public sealed partial class MetaProfile
{
    /// <summary>
    /// Karten, die erst freigeschaltet werden müssen: Kompromiss-, Duo- und Sonderkarten, die einen neuen Spielstil
    /// bringen. Der Startpool bleibt so übersichtlich; wer sie kauft, hat später mehr Auswahl.
    /// </summary>
    public static readonly string[] LockedAtStart =
    {
        "frittenfett", "offenes_verdeck", "schwerer_unterboden", "greifhaken_katapult", "geister_abschlepper", "finanzamt_luftschlag",
        // Regelverändernde Familienkarten (Gutachten 18.12.2026, Punkt 16): erst nach dem Kauf im Pool.
        "eisbrecher", "stammkundschaft", "kettenreaktion",
    };
    public const int CardUnlockCost = 80;
    /// <summary>Höchstens so viele Karten auf der Sperrliste (GDD 7.2: gezielt, nicht den halben Pool).</summary>
    public const int MaxBanned = 3;

    /// <summary>Lieferstopps insgesamt, ab denen ein Biom offen ist. Strand ist immer offen.</summary>
    public static int StopsToUnlock(BiomeId b) => b switch
    {
        BiomeId.Camping => 3,
        BiomeId.Garden => 8,
        BiomeId.Harbour => 15,
        BiomeId.Volcano => 25,
        _ => 0,
    };

    private readonly SortedSet<string> _unlocked = new(StringComparer.Ordinal);
    private readonly SortedSet<string> _banned = new(StringComparer.Ordinal);
    private readonly float[] _driveSeconds = new float[2];
    private readonly int[] _driverWrecks = new int[2];

    public IReadOnlyCollection<string> UnlockedCards => _unlocked;
    public IReadOnlyCollection<string> BannedCards => _banned;
    public int BannedCount => _banned.Count;

    public static bool IsLockedAtStart(string id) => Array.IndexOf(LockedAtStart, id) >= 0;

    public PoolCardState CardState(string id) =>
        IsLockedAtStart(id) && !_unlocked.Contains(id) ? PoolCardState.Locked
        : _banned.Contains(id) ? PoolCardState.Banned
        : PoolCardState.InPool;

    /// <summary>Gesperrte Karte für <see cref="CardUnlockCost"/> freischalten.</summary>
    public bool TryUnlockCard(string id)
    {
        if (CardState(id) != PoolCardState.Locked || Tips < CardUnlockCost) return false;
        Tips -= CardUnlockCost;
        _unlocked.Add(id);
        return true;
    }

    /// <summary>Freie Karte auf die Sperrliste setzen oder wieder herunternehmen. False, wenn gesperrt oder Liste voll.</summary>
    public bool ToggleBan(string id)
    {
        switch (CardState(id))
        {
            case PoolCardState.Banned:
                _banned.Remove(id);
                return true;
            case PoolCardState.InPool when _banned.Count < MaxBanned:
                _banned.Add(id);
                return true;
            default:
                return false;
        }
    }

    /// <summary>Karten, die der Pool dieser Runde nicht anbieten soll (noch gesperrt oder auf der Sperrliste).</summary>
    public IEnumerable<string> ExcludedCards() =>
        LockedAtStart.Where(id => !_unlocked.Contains(id)).Concat(_banned).Distinct();

    public bool IsBiomeUnlocked(BiomeId b) => Stops >= StopsToUnlock(b);

    /// <summary>Lieferstopps, die bis zur Freischaltung noch fehlen (0 = offen).</summary>
    public int StopsMissing(BiomeId b) => Math.Max(0, StopsToUnlock(b) - Stops);

    /// <summary>Nächstes offenes Biom in Menü-Reihenfolge; bleibt stehen, wenn nur eins offen ist.</summary>
    public BiomeId NextUnlockedBiome(BiomeId current)
    {
        var b = current;
        for (int i = 0; i < Biomes.Playable.Length; i++)
        {
            b = Biomes.Next(b);
            if (IsBiomeUnlocked(b)) return b;
        }
        return current;
    }

    // ---------- Duo-Statistik ----------

    /// <summary>Sekunden am Steuer je Spieler (0 = Spieler 1, 1 = Spieler 2), nur Runden zu zweit.</summary>
    public float DriveSeconds(int player) => _driveSeconds[player];
    /// <summary>Wie oft der Wagen zerlegt wurde, während dieser Spieler fuhr.</summary>
    public int DriverWrecks(int player) => _driverWrecks[player];
    public int Swaps { get; private set; }

    /// <summary>Anteil am Steuer in Prozent für Spieler 1 (Spieler 2 = Rest); 50, solange niemand gefahren ist.</summary>
    public int DriveSharePercent()
    {
        float total = _driveSeconds[0] + _driveSeconds[1];
        return total <= 0f ? 50 : (int)MathF.Round(_driveSeconds[0] / total * 100f);
    }

    private void BookDuo(in RunSummary s)
    {
        _driveSeconds[0] += MathF.Max(0f, s.DriveSecondsP1);
        _driveSeconds[1] += MathF.Max(0f, s.DriveSecondsP2);
        if (s.Wrecked && s.WreckDriver is 1 or 2) _driverWrecks[s.WreckDriver - 1]++;
        Swaps += Math.Max(0, s.Swaps);
    }

    private void AddDuoValues(Dictionary<string, int> v)
    {
        v["fahrzeit_s1"] = (int)_driveSeconds[0];
        v["fahrzeit_s2"] = (int)_driveSeconds[1];
        v["wracks_s1"] = _driverWrecks[0];
        v["wracks_s2"] = _driverWrecks[1];
        v["tausche"] = Swaps;
    }

    private void ReadDuoValues(Func<string, int> get)
    {
        _driveSeconds[0] = get("fahrzeit_s1");
        _driveSeconds[1] = get("fahrzeit_s2");
        _driverWrecks[0] = get("wracks_s1");
        _driverWrecks[1] = get("wracks_s2");
        Swaps = get("tausche");
    }

    // ---------- Kartenlisten speichern (Text statt Zahl) ----------

    /// <summary>Freigeschaltete und gesperrte Karten als Komma-Listen zum Speichern.</summary>
    public (string Unlocked, string Banned) CardLists() => (string.Join(',', _unlocked), string.Join(',', _banned));

    /// <summary>Kartenlisten laden; Unbekanntes in der Freischalt-Liste wird übergangen, die Sperrliste wird begrenzt.</summary>
    public void ReadCardLists(string? unlocked, string? banned)
    {
        _unlocked.Clear();
        _banned.Clear();
        foreach (string id in Split(unlocked)) if (IsLockedAtStart(id)) _unlocked.Add(id);
        foreach (string id in Split(banned))
            if (_banned.Count < MaxBanned && CardState(id) == PoolCardState.InPool) _banned.Add(id);
    }

    private static IEnumerable<string> Split(string? s) =>
        string.IsNullOrWhiteSpace(s) ? Array.Empty<string>() : s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
