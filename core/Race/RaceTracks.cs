using System.Numerics;

namespace ZweiAmSteuer.Core.Race;

/// <summary>
/// Strecken des Rennmodus (GDD 12.2). Gebaut ist die Strandpromenade; die übrigen Biome folgen mit eigenem Layout.
/// </summary>
public static class RaceTracks
{
    /// <summary>Strecken, die heute fahrbar sind.</summary>
    public static readonly RaceTrackId[] Playable = { RaceTrackId.Promenade };

    public static bool IsPlayable(RaceTrackId id) => System.Array.IndexOf(Playable, id) >= 0;

    public static RaceTrack Create(RaceTrackId id) => id switch
    {
        _ => Promenade(),
    };

    public static string NameKey(RaceTrackId id) => "RACE_TRACK_" + id.ToString().ToUpperInvariant();

    /// <summary>
    /// „Großer Preis der Promenade“, rund 1,1 km. Start auf dem Asphalt der Promenade, dann ein langer Sandbogen
    /// (Heimvorteil Eiswagen) mit Sandburgen, Krabben am Spülsaum, eine Furt durchs flache Wasser auf der Innenseite
    /// (Feuerwehr), die Liegewiese außen (Mäher), zum Schluss der holprige Bohlensteg (Pizza-Roller) und zurück
    /// auf die Promenade (Limousine). Jeder Wagen findet ein Stück, auf dem er glänzt.
    /// </summary>
    public static RaceTrack Promenade()
    {
        var pts = new Vector2[]
        {
            new(0, 0), new(70, 0), new(130, -8), new(172, -40), new(182, -95), new(160, -148),
            new(110, -172), new(55, -160), new(15, -178), new(-30, -215), new(-95, -222),
            new(-150, -190), new(-170, -130), new(-150, -80), new(-112, -45), new(-60, -10),
        };
        var t = new RaceTrack(RaceTrackId.Promenade, pts, halfWidth: 10f);
        float w = t.HalfWidth + 1f;
        t.AddZone(new SurfaceZone(0.22f, 0.46f, -w, w, TrackSurface.Sand))
         .AddZone(new SurfaceZone(0.53f, 0.63f, -w, 0f, TrackSurface.Water))
         .AddZone(new SurfaceZone(0.53f, 0.63f, 0f, w, TrackSurface.Sand))
         .AddZone(new SurfaceZone(0.68f, 0.84f, 0f, w, TrackSurface.Grass))
         .AddZone(new SurfaceZone(0.88f, 0.96f, -w, -2f, TrackSurface.Boards));

        // Kühlboxen mit Sonderkarten
        t.AddFeature(new TrackFeature(TrackFeatureKind.ItemRow, 0.10f, 0f))
         .AddFeature(new TrackFeature(TrackFeatureKind.ItemRow, 0.38f, 0f))
         .AddFeature(new TrackFeature(TrackFeatureKind.ItemRow, 0.66f, 0f))
         .AddFeature(new TrackFeature(TrackFeatureKind.ItemRow, 0.90f, 0f));
        // Sonnencreme-Spuren: kurzer Turbo, liegen absichtlich neben der Ideallinie.
        t.AddFeature(new TrackFeature(TrackFeatureKind.BoostPad, 0.16f, 6f, 2.5f))
         .AddFeature(new TrackFeature(TrackFeatureKind.BoostPad, 0.49f, -6f, 2.5f))
         .AddFeature(new TrackFeature(TrackFeatureKind.BoostPad, 0.76f, -5f, 2.5f));
        // Sandburgen im Sandbogen
        t.AddFeature(new TrackFeature(TrackFeatureKind.SandCastle, 0.27f, -4f, 1.8f))
         .AddFeature(new TrackFeature(TrackFeatureKind.SandCastle, 0.30f, 3f, 1.8f))
         .AddFeature(new TrackFeature(TrackFeatureKind.SandCastle, 0.34f, -1f, 1.8f))
         .AddFeature(new TrackFeature(TrackFeatureKind.SandCastle, 0.42f, 5f, 1.8f));
        // Krabben am Spülsaum vor der Furt
        t.AddFeature(new TrackFeature(TrackFeatureKind.Crab, 0.47f, 0f))
         .AddFeature(new TrackFeature(TrackFeatureKind.Crab, 0.51f, 0f));
        return t;
    }
}
