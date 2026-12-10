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

    private void WriteHints(System.Collections.Generic.Dictionary<string, int> v)
    {
        v["tipps_gesehen"] = HintsSeen;
        v["tipps_aus"] = HintsOff ? 1 : 0;
    }

    private void ReadHints(System.Func<string, int> get)
    {
        HintsSeen = get("tipps_gesehen");
        HintsOff = get("tipps_aus") != 0;
    }
}
