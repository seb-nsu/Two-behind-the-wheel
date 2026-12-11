namespace ZweiAmSteuer.Core.Run;

/// <summary>
/// Solo-Steuerung im Profil (Gutachten 11.12.2026, Punkt 8). „Entspannt“ ist der Standard: Der Spieler fährt nur, der
/// Wagen zielt, feuert und bedient Kunden selbst (<see cref="Combat.AutoGunner"/>). Die Doppelsteuerung (fahren und
/// zielen zugleich, GDD 12) bleibt als Option für Geübte.
/// </summary>
public sealed partial class MetaProfile
{
    /// <summary>Solo mit Doppelsteuerung statt entspannt.</summary>
    public bool SoloDualControl { get; set; }

    public void ToggleSoloStyle() => SoloDualControl = !SoloDualControl;

    private void WriteSoloStyle(System.Collections.Generic.Dictionary<string, int> v) =>
        v["solo_doppelsteuerung"] = SoloDualControl ? 1 : 0;

    private void ReadSoloStyle(System.Func<string, int> get) => SoloDualControl = get("solo_doppelsteuerung") != 0;
}
