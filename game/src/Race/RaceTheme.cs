using Godot;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Race;

/// <summary>Farben einer Rennstrecke: Boden neben der Strecke, Banden, Torbögen, Turbo-Spuren und das Wetter im Himmel.</summary>
public sealed record RaceTheme(Color Ground, Color[] Curbs, Color CurbLight, Color Arch, Color ArchBeam, Color Boost, Color SkyTop, Color SkyHorizon, int MusicBiome, SurfacePattern GroundPattern = SurfacePattern.Grass)
{
    public static RaceTheme For(RaceTrackId id) => id switch
    {
        RaceTrackId.WeddingAvenue => new(new Color(0.38f, 0.53f, 0.29f),
            new[] { new Color(0.95f, 0.55f, 0.7f), new Color(0.98f, 0.9f, 0.55f), new Color(0.65f, 0.8f, 0.98f), new Color(0.75f, 0.6f, 0.95f) },
            Colors.White, new Color(1f, 0.75f, 0.85f), Colors.White, new Color(0.85f, 0.12f, 0.2f),
            new Color(0.45f, 0.68f, 0.95f), new Color(0.88f, 0.92f, 0.98f), 1),
        RaceTrackId.Camping => new(new Color(0.32f, 0.5f, 0.23f),
            new[] { new Color(0.2f, 0.55f, 0.3f), new Color(0.95f, 0.55f, 0.15f), new Color(0.25f, 0.5f, 0.85f), new Color(0.9f, 0.25f, 0.2f) },
            new Color(0.95f, 0.92f, 0.8f), new Color(0.55f, 0.4f, 0.25f), new Color(0.95f, 0.85f, 0.6f), new Color(1f, 0.92f, 0.35f),
            new Color(0.4f, 0.68f, 0.95f), new Color(0.82f, 0.9f, 0.95f), 2),
        RaceTrackId.Allotment => new(new Color(0.36f, 0.55f, 0.26f),
            new[] { new Color(0.25f, 0.5f, 0.25f), new Color(0.95f, 0.85f, 0.3f), new Color(0.85f, 0.3f, 0.25f), new Color(0.6f, 0.4f, 0.75f) },
            new Color(0.97f, 0.97f, 0.9f), new Color(0.45f, 0.65f, 0.3f), new Color(0.98f, 0.95f, 0.8f), new Color(1f, 0.92f, 0.35f),
            new Color(0.42f, 0.66f, 0.92f), new Color(0.85f, 0.9f, 0.92f), 3),
        RaceTrackId.Harbour => new(new Color(0.56f, 0.55f, 0.52f),
            new[] { new Color(0.95f, 0.75f, 0.1f), new Color(0.15f, 0.35f, 0.7f), new Color(0.85f, 0.25f, 0.15f), new Color(0.2f, 0.6f, 0.45f) },
            new Color(0.15f, 0.15f, 0.18f), new Color(0.2f, 0.4f, 0.75f), new Color(0.95f, 0.75f, 0.1f), new Color(1f, 0.92f, 0.35f),
            new Color(0.5f, 0.62f, 0.78f), new Color(0.82f, 0.86f, 0.9f), 4, SurfacePattern.Paving),
        RaceTrackId.ThemePark => new(new Color(0.42f, 0.36f, 0.34f),
            new[] { new Color(0.95f, 0.25f, 0.55f), new Color(0.3f, 0.8f, 0.95f), new Color(1f, 0.85f, 0.2f), new Color(0.55f, 0.3f, 0.85f) },
            Colors.White, new Color(0.55f, 0.3f, 0.85f), new Color(1f, 0.85f, 0.2f), new Color(1f, 0.92f, 0.35f),
            new Color(0.55f, 0.45f, 0.8f), new Color(0.98f, 0.78f, 0.62f), 5, SurfacePattern.Basalt),
        _ => new(new Color(0.8f, 0.66f, 0.44f),
            new[] { new Color(0.9f, 0.18f, 0.15f), new Color(0.15f, 0.45f, 0.9f), new Color(0.98f, 0.78f, 0.15f), new Color(0.2f, 0.7f, 0.45f) },
            Colors.White, new Color(1f, 0.62f, 0.72f), new Color(1f, 0.95f, 0.85f), new Color(1f, 0.92f, 0.35f),
            new Color(0.35f, 0.65f, 0.95f), new Color(0.75f, 0.88f, 0.98f), 1, SurfacePattern.Sand),
    };

    /// <summary>Stimmung des Bioms aus dem Hauptspiel; die Standesamt-Allee ist kein Biom und bekommt einen eigenen Sommertag.</summary>
    private static BiomeLook.Mood MoodOf(RaceTrackId id) => id == RaceTrackId.WeddingAvenue
        ? new BiomeLook.Mood(new Color(0.38f, 0.62f, 0.95f), new Color(0.96f, 0.88f, 0.9f), new Color(1f, 0.93f, 0.84f), 1.0f,
            new Color(0.78f, 0.74f, 0.86f), 0.55f, new Color(0.93f, 0.88f, 0.93f), 240f, 600f, new Color(0.4f, 0.56f, 0.3f), SurfacePattern.Grass, 1.08f)
        : BiomeLook.For((BiomeId)For(id).MusicBiome);

    /// <summary>
    /// Himmel, Sonne, Umgebungslicht und Nebel. Der Nebel beginnt früher als in der Schicht: Die Verfolgerkamera schaut
    /// flach bis zum Horizont, dort soll die Strecke im Dunst enden statt an einer harten Kante.
    /// </summary>
    public static void ApplyLight(Godot.Environment env, DirectionalLight3D sun, RaceTrackId id)
    {
        var mood = MoodOf(id);
        if (env.Sky?.SkyMaterial is ProceduralSkyMaterial sky)
        {
            sky.SkyTopColor = mood.SkyTop;
            sky.SkyHorizonColor = mood.Fog;
            sky.GroundHorizonColor = mood.Fog;
            sky.GroundBottomColor = mood.Fog;
            sky.SkyCurve = 0.12f;
        }
        env.AmbientLightColor = mood.Ambient;
        env.AmbientLightEnergy = mood.AmbientEnergy;
        env.FogEnabled = true;
        env.FogMode = Godot.Environment.FogModeEnum.Depth;
        env.FogLightColor = mood.Fog;
        env.FogDensity = 1f;
        env.FogDepthBegin = 70f;
        env.FogDepthEnd = 420f;
        env.FogDepthCurve = 1.5f;
        env.FogSkyAffect = 0f;
        env.AdjustmentEnabled = true;
        env.AdjustmentSaturation = mood.Saturation;
        env.AdjustmentContrast = 1.04f;
        sun.LightColor = mood.SunColor;
        sun.LightEnergy = mood.SunEnergy;
    }
}
