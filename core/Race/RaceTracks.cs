using System.Numerics;

namespace ZweiAmSteuer.Core.Race;

/// <summary>
/// Strecken des Rennmodus (GDD 12.2): je eine pro Biom und die Standesamt-Allee. Jede ist Heimstrecke eines Wagens
/// und hat dessen Heimboden reichlich, dazu Abkürzungen (siehe <see cref="TrackShortcut"/>).
/// </summary>
public static partial class RaceTracks
{
    /// <summary>Strecken, die heute fahrbar sind, in der Reihenfolge der Streckenwahl.</summary>
    public static readonly RaceTrackId[] Playable =
    {
        RaceTrackId.Promenade, RaceTrackId.Camping, RaceTrackId.Allotment, RaceTrackId.Harbour, RaceTrackId.ThemePark, RaceTrackId.WeddingAvenue,
    };

    public static bool IsPlayable(RaceTrackId id) => System.Array.IndexOf(Playable, id) >= 0;

    public static RaceTrack Create(RaceTrackId id) => id switch
    {
        RaceTrackId.Camping => Camping(),
        RaceTrackId.Allotment => Allotment(),
        RaceTrackId.Harbour => Harbour(),
        RaceTrackId.ThemePark => ThemePark(),
        RaceTrackId.WeddingAvenue => WeddingAvenue(),
        _ => Promenade(),
    };

    /// <summary>Nächste fahrbare Strecke in der Streckenwahl.</summary>
    public static RaceTrackId Next(RaceTrackId id, int dir)
    {
        int i = System.Array.IndexOf(Playable, id);
        int n = Playable.Length;
        return Playable[((i < 0 ? 0 : i) + dir % n + n) % n];
    }

    public static string NameKey(RaceTrackId id) => "RACE_TRACK_" + id.ToString().ToUpperInvariant();

    /// <summary>
    /// „Großer Preis der Promenade“, rund 1 km. Die ganze Strecke ist Strandsand (rutschig), dazu ein langer Bogen
    /// Tiefsand (Heimvorteil Eiswagen) mit Sandburgen, Krabben am Spülsaum, eine Furt durchs flache Wasser auf der Innenseite
    /// (Feuerwehr), die Liegewiese außen (Mäher), zum Schluss der holprige Bohlensteg (Pizza-Roller) und zurück
    /// zur Startlinie. Jeder Wagen findet ein Stück, auf dem er glänzt.
    /// Drei enge Stellen (Bot-Tests 07.12.2026) belohnen Driften: die erste Kurve am Ende der Startgeraden,
    /// die Muschelbucht-Schikane vor der Furt und das Dünen-S an der Liegewiese.
    /// </summary>
    public static RaceTrack Promenade()
    {
        var pts = new Vector2[]
        {
            new(0, 0), new(70, 0), new(135, -2), new(160, -15), new(168, -45), new(175, -95), new(160, -148),
            new(110, -172), new(70, -170), new(50, -145), new(25, -150), new(15, -178), new(-30, -215), new(-95, -222),
            new(-145, -215), new(-165, -190), new(-150, -160), new(-170, -130), new(-150, -80), new(-112, -45), new(-60, -10),
        };
        // Grundboden ist fester Strandsand (Sebastian 07.12.2026): rutschig für alle, auch den Eiswagen (sein Revier ist der Tiefsand).
        var t = new RaceTrack(RaceTrackId.Promenade, pts, halfWidth: 10f) { BaseSurface = TrackSurface.PackedSand };
        float w = t.HalfWidth + 1f;
        t.AddZone(new SurfaceZone(0.18f, 0.41f, -w, w, TrackSurface.Sand))
         .AddZone(new SurfaceZone(0.54f, 0.64f, -w, 0f, TrackSurface.Water))
         .AddZone(new SurfaceZone(0.54f, 0.64f, 0f, w, TrackSurface.Sand))
         .AddZone(new SurfaceZone(0.68f, 0.84f, 0f, w, TrackSurface.Grass))
         .AddZone(new SurfaceZone(0.88f, 0.96f, -w, -2f, TrackSurface.Boards));

        // Kühlboxen mit Sonderkarten
        t.AddFeature(new TrackFeature(TrackFeatureKind.ItemRow, 0.09f, 0f))
         .AddFeature(new TrackFeature(TrackFeatureKind.ItemRow, 0.35f, 0f))
         .AddFeature(new TrackFeature(TrackFeatureKind.ItemRow, 0.66f, 0f))
         .AddFeature(new TrackFeature(TrackFeatureKind.ItemRow, 0.90f, 0f));
        // Sonnencreme-Spuren: kurzer Turbo, liegen absichtlich neben der Ideallinie.
        t.AddFeature(new TrackFeature(TrackFeatureKind.BoostPad, 0.05f, 6f, 2.5f))
         .AddFeature(new TrackFeature(TrackFeatureKind.BoostPad, 0.50f, -6f, 2.5f))
         .AddFeature(new TrackFeature(TrackFeatureKind.BoostPad, 0.80f, -5f, 2.5f));
        // Sandburgen im Sandbogen
        t.AddFeature(new TrackFeature(TrackFeatureKind.SandCastle, 0.23f, -4f, 1.8f))
         .AddFeature(new TrackFeature(TrackFeatureKind.SandCastle, 0.27f, 3f, 1.8f))
         .AddFeature(new TrackFeature(TrackFeatureKind.SandCastle, 0.31f, -1f, 1.8f))
         .AddFeature(new TrackFeature(TrackFeatureKind.SandCastle, 0.38f, 5f, 1.8f));
        // Krabben am Spülsaum vor der Furt
        t.AddFeature(new TrackFeature(TrackFeatureKind.Crab, 0.51f, 0f))
         .AddFeature(new TrackFeature(TrackFeatureKind.Crab, 0.535f, 0f));
        // Lustiger (Sebastian 10.12.2026): Dünen im Tiefsandbogen mit Dünenkamm zum Abheben, Surfbrett-Schanze auf der Gegengeraden,
        // rollende Wasserbälle auf der Liegewiese, Blasloch zwischen den Felsen.
        t.Heights(0f, 0f, 0.17f, 0f, 0.24f, 3.5f, 0.3f, 3.5f, 0.4f, 0f);
        t.Hump(0.43f, 2.2f);
        t.Ramp(0.855f, 4f);
        t.AddFeature(new TrackFeature(TrackFeatureKind.Bumper, 0.72f, 3f, 2.2f))
         .AddFeature(new TrackFeature(TrackFeatureKind.Bumper, 0.765f, -4f, 2.2f))
         .AddFeature(new TrackFeature(TrackFeatureKind.Geyser, 0.15f, -4f, 2.4f));
        return t;
    }
}
