using System;

namespace ZweiAmSteuer.Core.Cards;

/// <summary>
/// Takt der Kartenwahl (zweites ChatGPT-Gutachten 18.12.2026, Punkt 17: alle ~20 s eine Wahl unterbricht zu oft).
/// Level-ups, Lieferstopps und Funk-Aufträge sammeln Aufwertungen. Eine Wahl öffnet frühestens <see cref="MinGap"/>
/// Sekunden Spielzeit nach der letzten; was in der Zwischenzeit dazukommt, wartet. Liegen beim Öffnen zwei oder mehr
/// bereit, wird es eine Doppel-Aufwertung: Die gewählte Karte zählt zweimal. So gibt es seltener, dafür stärkere Wahlen,
/// ohne dass der Wagen über die Runde weniger Aufwertungen bekommt als vorher. Rein logisch, der Host rechnet.
/// </summary>
public sealed class DraftPacer
{
    /// <summary>Mindestabstand zwischen zwei Wahlen in Sekunden Spielzeit (Bot-Messung 19.12.2026: Median 25–30 s).</summary>
    public const float MinGap = 22f;
    /// <summary>Höchstens so viele Aufwertungen in einer Wahl.</summary>
    public const int MaxMultiplier = 2;

    private bool _any;

    /// <summary>Gesammelte, noch nicht gewählte Aufwertungen.</summary>
    public int Pending { get; private set; }

    /// <summary>Sekunden Spielzeit seit der letzten Wahl.</summary>
    public float SinceLast { get; private set; }

    /// <summary>Wahlen bisher (für Tests und Bot-Bericht).</summary>
    public int Opened { get; private set; }

    /// <summary>Aus: jede Aufwertung sofort als eigene Wahl (wie bis 18.12.2026; Bot-Vergleich <c>--wie-vorher</c>).</summary>
    public bool Enabled { get; set; } = true;

    public void Add(int count = 1)
    {
        if (count > 0) Pending += count;
    }

    public void Tick(float dt) => SinceLast += Math.Max(0f, dt);

    /// <summary>Darf jetzt eine Wahl öffnen? Die erste der Runde sofort, danach erst nach <see cref="MinGap"/>.</summary>
    public bool Ready => Pending > 0 && (!Enabled || !_any || SinceLast >= MinGap);

    /// <summary>Öffnet eine Wahl und liefert, wie oft die gewählte Karte zählt (1 oder 2).</summary>
    public int Take()
    {
        if (Pending <= 0) return 0;
        int n = Enabled ? Math.Min(Pending, MaxMultiplier) : 1;
        Pending -= n;
        SinceLast = 0f;
        _any = true;
        Opened++;
        return n;
    }

    /// <summary>Doppel-Aufwertung, aber die Karte lässt sich nur einmal nehmen: der Rest wartet auf die nächste Wahl.</summary>
    public void Refund(int count)
    {
        if (count > 0) Pending += count;
    }

    /// <summary>Wie oft eine Karte bei <paramref name="multiplier"/> wirklich genommen wird (Stufen, die noch frei sind).</summary>
    public static int Times(CardDefinition card, int taken, int multiplier)
    {
        if (card.Kind is CardKind.Special or CardKind.Evolution) return 1;
        return Math.Clamp(Math.Min(multiplier, card.MaxStacks - taken), 1, MaxMultiplier);
    }
}
