namespace ZweiAmSteuer.World;

/// <summary>
/// Physik-Ebenen des Prototyps (Bitmasken). Namen stehen auch in project.godot.
/// Leichte Props liegen nie in der Maske des Fahrzeugs: der Sensor zerlegt sie, bevor es sie berührt.
/// Mittlere Props sind in der Maske, außer im Drift, Turbo oder Dachsprung (GDD 5.4).
/// </summary>
public static class PhysicsLayers
{
    public const uint World = 1 << 0;
    public const uint Vehicle = 1 << 1;
    public const uint PropLight = 1 << 2;
    public const uint PropMedium = 1 << 3;
    public const uint PropHeavy = 1 << 4;
    /// <summary>Frei (früher Ramm-Puppen; Gegner sind seit Woche 2 kein Physik-Objekt mehr).</summary>
    public const uint Unused6 = 1 << 5;
    public const uint Debris = 1 << 6;
}
