using Godot;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.World;

/// <summary>
/// Stimmung je Biom (Grafikplan Schritt 2, 09.12.2026): Himmel, Sonne, Umgebungslicht, Nebel zum Horizont und ein
/// Umland hinter den Arena-Rändern, damit die Welt nicht im Grau endet. Bisher teilten alle Biome das Licht aus
/// <c>Main.tscn</c>. Nebel beginnt weit hinter dem Spielbereich der Kamera (sie schaut aus rund 30 bis 50 m), er
/// wirkt also nur auf den Horizont und auf Schrägansichten (Rennen, Bilder, Vorschau).
/// </summary>
public static class BiomeLook
{
    /// <summary>Werte einer Stimmung. Farben in sRGB.</summary>
    public sealed record Mood(
        Color SkyTop, Color SkyHorizon, Color SunColor, float SunEnergy, Color Ambient, float AmbientEnergy,
        Color Fog, float FogBegin, float FogEnd, Color OuterGround, SurfacePattern OuterPattern, float Saturation);

    public static Mood For(BiomeId biome) => biome switch
    {
        // Nachmittag am Campingplatz: goldene Sonne, Wald am Horizont.
        BiomeId.Camping => new(new Color(0.36f, 0.6f, 0.9f), new Color(0.88f, 0.9f, 0.82f), new Color(1f, 0.88f, 0.7f), 1.0f,
            new Color(0.7f, 0.78f, 0.72f), 0.55f, new Color(0.8f, 0.86f, 0.8f), 230f, 600f, new Color(0.27f, 0.4f, 0.2f), SurfacePattern.ForestFloor, 1.06f),
        // Mittag im Kleingarten: hell und satt.
        BiomeId.Garden => new(new Color(0.3f, 0.6f, 0.98f), new Color(0.82f, 0.92f, 1f), new Color(1f, 0.97f, 0.88f), 1.05f,
            new Color(0.72f, 0.8f, 0.9f), 0.55f, new Color(0.82f, 0.9f, 0.98f), 240f, 600f, new Color(0.38f, 0.58f, 0.28f), SurfacePattern.Grass, 1.08f),
        // Hafen: etwas diesig und kühler.
        BiomeId.Harbour => new(new Color(0.45f, 0.62f, 0.85f), new Color(0.86f, 0.9f, 0.94f), new Color(0.95f, 0.95f, 1f), 0.9f,
            new Color(0.7f, 0.76f, 0.86f), 0.6f, new Color(0.82f, 0.86f, 0.9f), 200f, 560f, new Color(0.12f, 0.38f, 0.55f), SurfacePattern.Water, 1.0f),
        // Vulkan-Freizeitpark: Rauch macht den Himmel orange-violett, die Sonne glüht.
        BiomeId.Volcano => new(new Color(0.3f, 0.22f, 0.42f), new Color(0.98f, 0.62f, 0.42f), new Color(1f, 0.72f, 0.5f), 0.95f,
            new Color(0.75f, 0.62f, 0.62f), 0.6f, new Color(0.7f, 0.45f, 0.38f), 190f, 540f, new Color(0.3f, 0.27f, 0.27f), SurfacePattern.Basalt, 1.05f),
        // Strand: kräftiges Blau, warme Sonne, Meer bis zum Horizont.
        _ => new(new Color(0.3f, 0.6f, 0.95f), new Color(0.85f, 0.93f, 1f), new Color(1f, 0.97f, 0.9f), 1.0f,
            new Color(0.75f, 0.8f, 0.9f), 0.55f, new Color(0.86f, 0.92f, 0.98f), 240f, 600f, new Color(0.86f, 0.7f, 0.44f), SurfacePattern.Sand, 1.0f),
    };

    /// <summary>Licht und Himmel der Szene umstellen (Knoten <c>WorldEnvironment</c> und <c>Sun</c> neben der Arena).</summary>
    public static void ApplyLight(Node main, BiomeId biome)
    {
        var mood = For(biome);
        if (main.GetNodeOrNull<WorldEnvironment>("WorldEnvironment") is { Environment: { } shared } we)
        {
            // Kopie, damit das geteilte Environment aus Main.tscn nicht zwischen Runs die Stimmung des letzten Bioms behält.
            var env = (Godot.Environment)shared.Duplicate(true);
            if (env.Sky?.SkyMaterial is ProceduralSkyMaterial sky)
            {
                sky.SkyTopColor = mood.SkyTop;
                sky.SkyHorizonColor = mood.SkyHorizon;
                sky.GroundHorizonColor = mood.SkyHorizon;
                // Unter dem Horizont kein Grau mehr (sah am Arena-Rand wie das Ende der Welt aus).
                sky.GroundBottomColor = mood.Fog;
                sky.SunAngleMax = 20f;
            }
            env.AmbientLightColor = mood.Ambient;
            env.AmbientLightEnergy = mood.AmbientEnergy;
            env.FogEnabled = true;
            env.FogMode = Godot.Environment.FogModeEnum.Depth;
            env.FogLightColor = mood.Fog;
            env.FogDensity = 1f;
            env.FogDepthBegin = mood.FogBegin;
            env.FogDepthEnd = mood.FogEnd;
            env.FogDepthCurve = 1.6f;
            env.FogSkyAffect = 0.25f;
            env.AdjustmentEnabled = true;
            env.AdjustmentSaturation = mood.Saturation;
            env.AdjustmentContrast = 1.04f;
            LightEffects.ApplyEnvironment(env);
            we.Environment = env;
        }
        if (main.GetNodeOrNull<DirectionalLight3D>("Sun") is { } sun)
        {
            sun.LightColor = mood.SunColor;
            sun.LightEnergy = mood.SunEnergy;
        }
    }

    /// <summary>
    /// Umland hinter den Rändern: großer Boden in Biomfarbe (Meer östlich von Strand und Hafen) und ein Ring aus flachen
    /// Silhouetten (Dünen, Wald, Häuser, Berge), den der Nebel weich macht. Keine Kollision, rein Kulisse.
    /// </summary>
    public static Node3D BuildSurroundings(BiomeId biome, float arenaHalf, ulong seed)
    {
        var mood = For(biome);
        var root = new Node3D { Name = "Umland" };
        const float size = 2400f;
        float rim = arenaHalf + 20f; // so weit reicht der Arena-Boden
        // Ring aus vier Streifen außerhalb des Arena-Bodens statt einer Riesenfläche: Eine 2400-m-Ebene aus vier
        // Eckpunkten bekommt durch das PS1-Vertex-Einrasten (Ecken hinter der Kamera) kaputte Tiefenwerte und
        // überdeckte die Promenade. Unterteilt und etwas tiefer gelegt bleibt die Tiefe stabil.
        var ground = SurfaceLook.Mat(mood.OuterPattern == SurfacePattern.Water ? SurfacePattern.Paving : mood.OuterPattern,
            biome == BiomeId.Harbour ? new Color(0.62f, 0.62f, 0.6f) : mood.OuterGround);
        float half = size / 2f, band = half - rim;
        const float y = -0.25f;
        bool sea = biome is BiomeId.Beach or BiomeId.Harbour;
        root.AddChild(Plane("UmlandNord", size, band, ground, new Vector3(0, y, -(rim + band / 2f))));
        root.AddChild(Plane("UmlandSued", size, band, ground, new Vector3(0, y, rim + band / 2f)));
        root.AddChild(Plane("UmlandWest", band, rim * 2f, ground, new Vector3(-(rim + band / 2f), y, 0)));
        if (sea)
        {
            var water = SurfaceLook.Mat(SurfacePattern.Water, biome == BiomeId.Harbour ? new Color(0.12f, 0.38f, 0.55f) : new Color(0.1f, 0.4f, 0.7f), unshaded: true);
            root.AddChild(Plane("Meer", band, size, water, new Vector3(rim + band / 2f, y + 0.05f, 0)));
        }
        else
            root.AddChild(Plane("UmlandOst", band, rim * 2f, ground, new Vector3(rim + band / 2f, y, 0)));

        AddSilhouettes(root, biome, Vector3.Zero, arenaHalf + 120f, arenaHalf + 330f, 70, seed + 99, _ => true, arenaHalf);
        return root;
    }

    /// <summary>
    /// Silhouetten in einem Ring um <paramref name="center"/>; auch für die Rennstrecken (dort sagt <paramref name="free"/>,
    /// wo Platz ist, weil die Strecke nicht im Ursprung liegt und das Meer woanders ist).
    /// </summary>
    public static void AddSilhouettes(Node3D root, BiomeId biome, Vector3 center, float from, float to, int count, ulong seed, System.Func<Vector3, bool> free, float arenaHalf = 0f)
    {
        var mood = For(biome);
        bool arena = arenaHalf > 0f;
        if (!arena) arenaHalf = from;
        var rng = new RandomNumberGenerator { Seed = seed };
        Color fade(Color c, float k) => c.Lerp(mood.Fog, k);
        for (int i = 0; i < count; i++)
        {
            float a = rng.RandfRange(0f, Mathf.Tau);
            var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            // Kein Land im Meer.
            if (arena && biome is BiomeId.Beach or BiomeId.Harbour && dir.X > 0.2f) continue;
            float r = rng.RandfRange(from, to);
            var at = center + dir * r;
            if (!free(at)) continue;
            float k = (r - arenaHalf) / 900f; // leicht zum Nebel hin, den Rest macht der Nebel
            switch (biome)
            {
                case BiomeId.Camping:
                    for (int t = 0; t < 4; t++)
                    {
                        float h = rng.RandfRange(14f, 26f);
                        root.AddChild(Cone(rng.RandfRange(4f, 7f), h, fade(new Color(0.18f, 0.4f, 0.2f), k), at + new Vector3(rng.RandfRange(-12f, 12f), h / 2f, rng.RandfRange(-12f, 12f))));
                    }
                    break;
                case BiomeId.Garden:
                    if (rng.Randf() < 0.3f)
                        root.AddChild(BoxAt(new Vector3(10f, 8f, 9f), fade(new Color(0.95f, 0.88f, 0.78f), k), at + new Vector3(0, 4f, 0)));
                    else
                        root.AddChild(Blob(rng.RandfRange(6f, 11f), fade(new Color(0.25f, 0.5f, 0.22f), k), at + new Vector3(0, 6f, 0)));
                    break;
                case BiomeId.Harbour:
                    float bh = rng.RandfRange(10f, 40f);
                    root.AddChild(BoxAt(new Vector3(rng.RandfRange(14f, 30f), bh, rng.RandfRange(14f, 30f)), fade(new Color(0.62f, 0.6f, 0.62f), k), at + new Vector3(0, bh / 2f, 0)));
                    break;
                case BiomeId.Volcano:
                    float mh = rng.RandfRange(40f, 90f);
                    root.AddChild(Cone(rng.RandfRange(50f, 90f), mh, fade(new Color(0.32f, 0.22f, 0.2f), k * 0.7f), at + new Vector3(0, mh / 2f - 2f, 0)));
                    break;
                default:
                    if (dir.X < -0.6f && rng.Randf() < 0.5f)
                    {
                        float hh = rng.RandfRange(8f, 16f);
                        root.AddChild(BoxAt(new Vector3(12f, hh, 10f), fade(new Color(0.98f, 0.9f, 0.75f), k), at + new Vector3(0, hh / 2f, 0)));
                    }
                    else
                        root.AddChild(Blob(rng.RandfRange(10f, 22f), fade(new Color(0.9f, 0.76f, 0.5f), k), at + new Vector3(0, -2f, 0), 0.35f));
                    break;
            }
        }
    }

    private static MeshInstance3D Plane(string name, float w, float d, Material m, Vector3 pos) => new()
    {
        Name = name,
        Mesh = new PlaneMesh
        {
            Size = new Vector2(w, d), Material = m,
            SubdivideWidth = Mathf.Max(0, (int)(w / 60f) - 1), SubdivideDepth = Mathf.Max(0, (int)(d / 60f) - 1),
        },
        Position = pos,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    private static MeshInstance3D BoxAt(Vector3 size, Color c, Vector3 pos)
    {
        var mi = Greybox.Box(size, c, pos);
        mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        return mi;
    }

    private static MeshInstance3D Cone(float radius, float height, Color c, Vector3 pos) => new()
    {
        Mesh = new CylinderMesh { TopRadius = 0f, BottomRadius = radius, Height = height, RadialSegments = 7, Rings = 1, Material = Greybox.Mat(c) },
        Position = pos,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    private static MeshInstance3D Blob(float radius, Color c, Vector3 pos, float flat = 0.7f) => new()
    {
        Mesh = new SphereMesh { Radius = radius, Height = radius * 2f, RadialSegments = 8, Rings = 4, Material = Greybox.Mat(c) },
        Position = pos,
        Scale = new Vector3(1f, flat, 1f),
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };
}
