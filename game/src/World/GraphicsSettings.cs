using Godot;

namespace ZweiAmSteuer.World;

/// <summary>Schattenqualität (Einstellungen). Hoch ist Standard.</summary>
public enum ShadowQuality { High, Low, Off }

/// <summary>
/// Grafik-Einstellungen der Leistungsrunde (10.12.2026), gespeichert wie die Lautstärken in
/// <c>user://einstellungen.cfg</c> (Abschnitt „grafik“).
/// <para>Befund aus <c>tools/leistung.sh</c>: Die Sonne warf mit vier Schattenstufen bis 120 m Schatten, und 1.250 bis
/// 2.500 Mesh-Instanzen je Biom warfen welche, auch Kiesel, Blumen und Splitter. Jede Schattenstufe zeichnet ihre Werfer
/// neu, das kostete mehr Zeichenaufrufe als das Bild selbst. Die Kamera sieht nur etwa 60 m weit.</para>
/// <list type="bullet">
/// <item><b>Hoch:</b> zwei Stufen bis 80 m, Teile unter 0,7 m werfen keinen Schatten.</item>
/// <item><b>Niedrig</b> (Steam Deck, schwache Grafik): eine Stufe bis 50 m, nur Teile ab 2,5 m (Häuser, Bäume, Wagen).</item>
/// <item><b>Aus:</b> keine Schatten.</item>
/// </list>
/// Wagen und Gegner (MultiMesh, ein Zeichenaufruf) behalten ihre Schatten, solange Schatten an sind.
/// </summary>
public static class GraphicsSettings
{
    private const string File = "user://einstellungen.cfg";
    private const string NoShadowMeta = "schatten_vom_bau_aus";
    private static bool s_loaded;

    public static ShadowQuality Shadows { get; private set; } = ShadowQuality.High;

    /// <summary>„Weniger Blitze“: große Explosionen ohne den hellen Kern (für lichtempfindliche Menschen).</summary>
    public static bool FewerFlashes { get; private set; }

    public const float HighDistance = 80f;
    public const float LowDistance = 50f;
    public const float HighMinSize = 0.7f;
    public const float LowMinSize = 2.5f;

    public static void Load()
    {
        if (s_loaded) return;
        s_loaded = true;
        var cfg = new ConfigFile();
        if (cfg.Load(File) != Error.Ok) return;
        int v = (int)cfg.GetValue("grafik", "schatten", (int)Shadows);
        Shadows = v is >= 0 and <= 2 ? (ShadowQuality)v : ShadowQuality.High;
        FewerFlashes = (bool)cfg.GetValue("grafik", "weniger_blitze", FewerFlashes);
    }

    public static void ToggleFewerFlashes()
    {
        FewerFlashes = !FewerFlashes;
        Save();
    }

    /// <summary>Hoch → niedrig → aus → hoch.</summary>
    public static void CycleShadows()
    {
        Shadows = (ShadowQuality)(((int)Shadows + 1) % 3);
        Save();
    }

    /// <summary>Nur für Tests: setzen, ohne zu speichern.</summary>
    internal static void SetForTest(ShadowQuality q) => Shadows = q;
    internal static void SetFewerFlashesForTest(bool on) => FewerFlashes = on;

    private static void Save()
    {
        if (!Audio.AudioSettings.Persist) return;
        var cfg = new ConfigFile();
        cfg.Load(File);
        cfg.SetValue("grafik", "schatten", (int)Shadows);
        cfg.SetValue("grafik", "weniger_blitze", FewerFlashes);
        cfg.Save(File);
    }

    /// <summary>Sonne und Schattenwerfer der Arena (Knoten „Arena“ und „Hof“ unter <paramref name="main"/>) einstellen.</summary>
    public static int ApplyShadows(Node main)
    {
        Load();
        if (main.GetNodeOrNull<DirectionalLight3D>("Sun") is { } sun)
        {
            sun.ShadowEnabled = Shadows != ShadowQuality.Off;
            sun.DirectionalShadowMode = Shadows == ShadowQuality.Low
                ? DirectionalLight3D.ShadowMode.Orthogonal
                : DirectionalLight3D.ShadowMode.Parallel2Splits;
            sun.DirectionalShadowMaxDistance = Shadows == ShadowQuality.Low ? LowDistance : HighDistance;
            sun.DirectionalShadowFadeStart = 0.85f;
        }
        float minSize = Shadows == ShadowQuality.Low ? LowMinSize : HighMinSize;
        int casters = 0;
        foreach (string name in new[] { "Arena", "Hof" })
            if (main.GetNodeOrNull(name) is { } root) casters += Trim(root, minSize);
        return casters;
    }

    /// <summary>Kleine Teile werfen keinen Schatten. Was schon beim Bau ohne Schatten war, bleibt so.</summary>
    private static int Trim(Node root, float minSize)
    {
        int casters = 0;
        var stack = new System.Collections.Generic.Stack<Node>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var n = stack.Pop();
            if (n is GeometryInstance3D g)
            {
                if (!g.HasMeta(NoShadowMeta)) g.SetMeta(NoShadowMeta, g.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off);
                bool builtOff = g.GetMeta(NoShadowMeta).AsBool();
                bool cast = !builtOff && Size(g) >= minSize && !FlatOnGround(g);
                g.CastShadow = cast ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
                if (cast) casters++;
            }
            foreach (var c in n.GetChildren()) stack.Push(c);
        }
        return casters;
    }

    /// <summary>
    /// Flache Bodenteile (Wege, Beete, Rasenflecken, Pflaster: unter 0,2 m hoch und knapp über dem Boden) werfen keinen
    /// Schatten. Ihr Schatten fällt nur auf den Boden direkt darunter, ist also unsichtbar, kostet aber Zeichenaufrufe.
    /// Schlimmer: Die übereinanderliegenden Schichten (wenige Millimeter Abstand) beschatten sich selbst, und dieses
    /// Schatten-Flimmern wandert mit der Kamera (Sebastian, 10.12.2026: „manche Wege/Texturen flackern“).
    /// </summary>
    private static bool FlatOnGround(GeometryInstance3D g)
    {
        var box = g.GlobalTransform * g.GetAabb();
        return box.Size.Y < 0.2f && box.Position.Y < 0.5f;
    }

    /// <summary>Längste Seite in Metern (mit Skalierung).</summary>
    private static float Size(GeometryInstance3D g)
    {
        var size = g.GetAabb().Size * g.GlobalBasis.Scale.Abs();
        return Mathf.Max(size.X, Mathf.Max(size.Y, size.Z));
    }
}
