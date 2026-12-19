namespace ZweiAmSteuer.Core.Run;

/// <summary>
/// Einsteiger-Tipps im Profil (Tutorial-Runde 10.12.2026): welche schon gezeigt wurden und ob sie an sind.
/// Wer die Tipps in den Einstellungen wieder einschaltet, bekommt alle noch einmal.
/// </summary>
public sealed partial class MetaProfile
{
    /// <summary>Bitmaske der gezeigten Tipps (siehe <see cref="ShiftHints"/>).</summary>
    public int HintsSeen { get; set; }

    /// <summary>Einsteiger-Tipps abgeschaltet.</summary>
    public bool HintsOff { get; private set; }

    /// <summary>Ein-/Ausschalten. Einschalten setzt die gezeigten Tipps zurück, damit man sie noch einmal sieht.</summary>
    public void ToggleHints()
    {
        HintsOff = !HintsOff;
        if (!HintsOff) HintsSeen = 0;
    }

    /// <summary>Bedenkzeit der Kartenwahl (KI-Gutachten 11.12.2026): 0 = 6 s, 1 = 12 s, 2 = ohne Uhr. Online gilt die des Gastgebers.</summary>
    public int CardTime { get; private set; }

    public const int CardTimeOptions = 3;

    public void CycleCardTime() => CardTime = (CardTime + 1) % CardTimeOptions;

    /// <summary>Sekunden je Kartenwahl für <see cref="Cards.CardDraft.Limit"/>; 0 = ohne Uhr.</summary>
    public float CardTimeSeconds => CardTime switch
    {
        1 => Cards.CardDraft.LongDuration,
        2 => 0f,
        _ => Cards.CardDraft.Duration,
    };

    /// <summary>
    /// Rollentausch am Lieferstopp (KI-Gutachten 18.12.2026, Punkt 12): false = automatisch beim Einfahren
    /// (GDD 5.3), true = frei, getauscht wird nur per Tausch-Taste und Bestätigung. Online gilt die des Gastgebers.
    /// </summary>
    public bool StopSwapOff { get; private set; }

    public void ToggleStopSwap() => StopSwapOff = !StopSwapOff;

    private void WriteHints(System.Collections.Generic.Dictionary<string, int> v)
    {
        v["tipps_gesehen"] = HintsSeen;
        v["tipps_aus"] = HintsOff ? 1 : 0;
        v["kartenwahl_zeit"] = CardTime;
        v["stopp_tausch_aus"] = StopSwapOff ? 1 : 0;
    }

    private void ReadHints(System.Func<string, int> get)
    {
        HintsSeen = get("tipps_gesehen");
        HintsOff = get("tipps_aus") != 0;
        CardTime = System.Math.Min(CardTimeOptions - 1, get("kartenwahl_zeit"));
        StopSwapOff = get("stopp_tausch_aus") != 0;
    }
}
