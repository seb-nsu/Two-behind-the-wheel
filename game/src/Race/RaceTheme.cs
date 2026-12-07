using Godot;
using ZweiAmSteuer.Core.Race;

namespace ZweiAmSteuer.Race;

/// <summary>Farben einer Rennstrecke: Boden neben der Strecke, Banden, Torbögen, Turbo-Spuren und das Wetter im Himmel.</summary>
public sealed record RaceTheme(Color Ground, Color[] Curbs, Color CurbLight, Color Arch, Color ArchBeam, Color Boost, Color SkyTop, Color SkyHorizon, int MusicBiome)
{
    public static RaceTheme For(RaceTrackId id) => id switch
    {
        RaceTrackId.WeddingAvenue => new(new Color(0.46f, 0.62f, 0.36f),
            new[] { new Color(0.95f, 0.55f, 0.7f), new Color(0.98f, 0.9f, 0.55f), new Color(0.65f, 0.8f, 0.98f), new Color(0.75f, 0.6f, 0.95f) },
            Colors.White, new Color(1f, 0.75f, 0.85f), Colors.White, new Color(0.85f, 0.12f, 0.2f),
            new Color(0.45f, 0.68f, 0.95f), new Color(0.88f, 0.92f, 0.98f), 1),
        RaceTrackId.Camping => new(new Color(0.42f, 0.66f, 0.32f),
            new[] { new Color(0.2f, 0.55f, 0.3f), new Color(0.95f, 0.55f, 0.15f), new Color(0.25f, 0.5f, 0.85f), new Color(0.9f, 0.25f, 0.2f) },
            new Color(0.95f, 0.92f, 0.8f), new Color(0.55f, 0.4f, 0.25f), new Color(0.95f, 0.85f, 0.6f), new Color(1f, 0.92f, 0.35f),
            new Color(0.4f, 0.68f, 0.95f), new Color(0.82f, 0.9f, 0.95f), 2),
        RaceTrackId.Allotment => new(new Color(0.4f, 0.62f, 0.3f),
            new[] { new Color(0.25f, 0.5f, 0.25f), new Color(0.95f, 0.85f, 0.3f), new Color(0.85f, 0.3f, 0.25f), new Color(0.6f, 0.4f, 0.75f) },
            new Color(0.97f, 0.97f, 0.9f), new Color(0.45f, 0.65f, 0.3f), new Color(0.98f, 0.95f, 0.8f), new Color(1f, 0.92f, 0.35f),
            new Color(0.42f, 0.66f, 0.92f), new Color(0.85f, 0.9f, 0.92f), 3),
        RaceTrackId.Harbour => new(new Color(0.36f, 0.37f, 0.4f),
            new[] { new Color(0.95f, 0.75f, 0.1f), new Color(0.15f, 0.35f, 0.7f), new Color(0.85f, 0.25f, 0.15f), new Color(0.2f, 0.6f, 0.45f) },
            new Color(0.15f, 0.15f, 0.18f), new Color(0.2f, 0.4f, 0.75f), new Color(0.95f, 0.75f, 0.1f), new Color(1f, 0.92f, 0.35f),
            new Color(0.5f, 0.62f, 0.78f), new Color(0.82f, 0.86f, 0.9f), 4),
        RaceTrackId.ThemePark => new(new Color(0.55f, 0.46f, 0.4f),
            new[] { new Color(0.95f, 0.25f, 0.55f), new Color(0.3f, 0.8f, 0.95f), new Color(1f, 0.85f, 0.2f), new Color(0.55f, 0.3f, 0.85f) },
            Colors.White, new Color(0.55f, 0.3f, 0.85f), new Color(1f, 0.85f, 0.2f), new Color(1f, 0.92f, 0.35f),
            new Color(0.55f, 0.45f, 0.8f), new Color(0.98f, 0.78f, 0.62f), 5),
        _ => new(new Color(0.9f, 0.8f, 0.58f),
            new[] { new Color(0.9f, 0.18f, 0.15f), new Color(0.15f, 0.45f, 0.9f), new Color(0.98f, 0.78f, 0.15f), new Color(0.2f, 0.7f, 0.45f) },
            Colors.White, new Color(1f, 0.62f, 0.72f), new Color(1f, 0.95f, 0.85f), new Color(1f, 0.92f, 0.35f),
            new Color(0.35f, 0.65f, 0.95f), new Color(0.75f, 0.88f, 0.98f), 1),
    };
}
