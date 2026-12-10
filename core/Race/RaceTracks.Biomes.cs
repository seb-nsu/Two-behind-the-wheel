using System.Numerics;

namespace ZweiAmSteuer.Core.Race;

/// <summary>
/// Strecken der übrigen Biome und die Standesamt-Allee (Sebastian 07.12.2026: „Rennen ausbauen“). Jede hat eine breite
/// Abkürzung für alle; der Campingplatz (Heimstrecke des Rollers) zusätzlich eine Gasse. Hindernisse
/// (<see cref="TrackFeatureKind.SandCastle"/>) und Querläufer (<see cref="TrackFeatureKind.Crab"/>) verhalten sich überall
/// gleich, sehen aber je Biom anders aus (Geschenkestapel, Fischkisten, Kürbisse …, Tauben, Enten, Maulwürfe …).
/// Werte geschätzt, mit Bot-Rennen abgeglichen (tools/Simulation --modus=rennen --strecke=NAME).
/// </summary>
public static partial class RaceTracks
{
    /// <summary>Gassen passen nur für schmale Wagen: Pizza-Roller (1,1) und Mäher (1,4).</summary>
    public const float AlleyMaxRadius = 1.45f;

    /// <summary>
    /// Die Gasse gibt es nur auf der Heimstrecke des Rollers (Bohlen am Campingplatz), dort rund 15 % kürzer. Bot-Rennen 07.12.2026: Gassen auf fremden Strecken ließen den Roller über die Hälfte
    /// aller Rennen gewinnen, selbst wenn sie kaum kürzer waren (der Roller umfährt darin auch den Verkehr und die Karten).
    /// </summary>
    public const float HomeAlleyRatio = 0.86f;

    /// <summary>Abkürzungen durch Wasser oder Lava sind 20 % kürzer: lohnt sich nur für die Feuerwehr (Wasser bremst andere auf 70 %).</summary>
    public const float WetRatio = 0.8f;

    /// <summary>Querbereich der Innenseite bzw. Außenseite (Anteil 0..1 der halben Breite).</summary>
    private static (float Min, float Max) Inner(RaceTrack t, float part = 1f)
    {
        float w = t.HalfWidth + 1f;
        return t.InnerSide > 0 ? (w * (1f - part) - 0.001f, w) : (-w, -w * (1f - part) + 0.001f);
    }

    private static (float Min, float Max) Outer(RaceTrack t, float part = 1f)
    {
        var (a, b) = Inner(t, part);
        return (-b, -a);
    }

    private static RaceTrack Zone(this RaceTrack t, float from, float to, (float Min, float Max) lat, TrackSurface s) =>
        t.AddZone(new SurfaceZone(from, to, lat.Min, lat.Max, s));

    private static RaceTrack Full(this RaceTrack t, float from, float to, TrackSurface s) =>
        t.AddZone(new SurfaceZone(from, to, -t.HalfWidth - 1f, t.HalfWidth + 1f, s));

    private static RaceTrack Items(this RaceTrack t, params float[] at)
    {
        foreach (float a in at) t.AddFeature(new TrackFeature(TrackFeatureKind.ItemRow, a, 0f));
        return t;
    }

    private static RaceTrack Boost(this RaceTrack t, float at, float lateral) => t.AddFeature(new TrackFeature(TrackFeatureKind.BoostPad, at, lateral, 2.5f));
    private static RaceTrack Block(this RaceTrack t, float at, float lateral, float size = 1.8f) => t.AddFeature(new TrackFeature(TrackFeatureKind.SandCastle, at, lateral, size));
    private static RaceTrack Crosser(this RaceTrack t, float at) => t.AddFeature(new TrackFeature(TrackFeatureKind.Crab, at, 0f));
    private static RaceTrack Bump(this RaceTrack t, float at, float lateral, float size = 2.2f) => t.AddFeature(new TrackFeature(TrackFeatureKind.Bumper, at, lateral, size));
    private static RaceTrack Geyser(this RaceTrack t, float at, float lateral, float size = 2.6f) => t.AddFeature(new TrackFeature(TrackFeatureKind.Geyser, at, lateral, size));
    /// <summary>Schwenkarm mit Drehpunkt am Rand (<paramref name="side"/> +1 rechts, −1 links), <paramref name="reach"/> Meter lang.</summary>
    private static RaceTrack Sweeper(this RaceTrack t, float at, int side, float reach) => t.AddFeature(new TrackFeature(TrackFeatureKind.Sweeper, at, side, reach));
    private static RaceTrack Drawbridge(this RaceTrack t, float at, float leaf = 7f) => t.AddFeature(new TrackFeature(TrackFeatureKind.Drawbridge, at, 0f, leaf));

    internal static Vector2[] P(params float[] xz)
    {
        var p = new Vector2[xz.Length / 2];
        for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xz[i * 2], xz[i * 2 + 1]);
        return p;
    }

    /// <summary>
    /// Standesamt-Allee (Heimstrecke der Limousine), rund 1,2 km Asphalt: lange Prachtallee als Start-Ziel-Gerade,
    /// Kopfsteinpflaster und Geschenkestapel auf dem Marktplatz (Schikane), Rasen am Stadtpark, Pfütze am Springbrunnen.
    /// Abkürzung: quer durch den Stadtpark (Kiesweg mit Blumenkübeln, für alle).
    /// </summary>
    public static RaceTrack WeddingAvenue()
    {
        var pts = P(0, 0, 110, 0, 220, 0, 275, -10, 300, -45, 300, -120, 285, -150, 250, -160, 220, -150, 190, -160, 170, -185,
            165, -225, 140, -255, 90, -262, 40, -250, 0, -225, -40, -230, -85, -220, -115, -185, -120, -130, -105, -75, -70, -25, -35, -5);
        var t = new RaceTrack(RaceTrackId.WeddingAvenue, pts, halfWidth: 11f);
        t.Zone(0.36f, 0.47f, Outer(t, 0.5f), TrackSurface.Boards)
         .Zone(0.2f, 0.26f, Inner(t, 0.45f), TrackSurface.Grass)
         .Zone(0.55f, 0.66f, Outer(t, 0.45f), TrackSurface.Grass)
         .Zone(0.86f, 0.93f, Inner(t, 0.45f), TrackSurface.Water);
        t.Items(0.1f, 0.33f, 0.6f, 0.88f)
         .Boost(0.04f, 6f).Boost(0.2f, -6f).Boost(0.52f, 5f).Boost(0.78f, -5f)
         .Block(0.39f, -5f).Block(0.42f, 3f).Block(0.45f, -2f).Block(0.72f, 6f)
         .Crosser(0.25f).Crosser(0.94f);
        // Lustiger (Sebastian 10.12.2026): Stadttor als Tunnel, buckelige Liebesschlösser-Brücke (wer schnell ist, fliegt),
        // Hochzeitstorten zum Abprallen, Sektfontäne am Springbrunnen, Schanze über den Rasen.
        t.Heights(0f, 0f, 0.5f, 0f, 0.56f, 3.5f, 0.62f, 3.5f, 0.67f, 0f);
        t.Tunnel(0.125f, 0.155f).Hump(0.3f, 4f, 36f).Bridge(0.285f, 0.315f);
        t.Bump(0.5f, -3f, 2.4f).Bump(0.535f, 4f, 2.4f).Geyser(0.875f, 4f).Ramp(0.655f, 6f);
        t.AddShortcut("PARK", 0.68f, 0.85f, 6f, TrackSurface.Gravel, 0.85f).Block(0.4f, -2.5f, 1.2f).Block(0.62f, 2.5f, 1.2f);
        return t;
    }

    /// <summary>
    /// Campingplatz-Rallye (Heimstrecke des Pizza-Rollers), knapp 1 km Schotter: Zeltwiese, Holzstege zwischen den Wohnwagen,
    /// Badestrand und Furt am Badesee. Abkürzungen: Gasse zwischen den Wohnwagen (Bohlen, nur schmale Wagen) und quer durch
    /// den Badesee (Wasser, für alle; lohnt sich eigentlich nur für die Feuerwehr).
    /// </summary>
    public static RaceTrack Camping()
    {
        var pts = P(0, 0, 80, 0, 150, -10, 185, -45, 190, -100, 165, -140, 120, -150, 90, -175, 85, -220, 50, -250, 0, -255,
            -45, -245, -90, -220, -130, -180, -150, -130, -140, -80, -100, -40, -50, -10);
        var t = new RaceTrack(RaceTrackId.Camping, pts, halfWidth: 10f) { BaseSurface = TrackSurface.Gravel };
        t.Zone(0.12f, 0.25f, Outer(t, 0.5f), TrackSurface.Grass)
         .Full(0.42f, 0.5f, TrackSurface.Boards)
         .Zone(0.58f, 0.68f, Inner(t, 0.5f), TrackSurface.Sand)
         .Zone(0.68f, 0.73f, Inner(t, 0.4f), TrackSurface.Water)
         .Zone(0.86f, 0.9f, Outer(t, 0.5f), TrackSurface.Boards);
        t.Items(0.08f, 0.36f, 0.62f, 0.9f)
         .Boost(0.03f, -6f).Boost(0.28f, 5f).Boost(0.55f, -5f).Boost(0.8f, 5f)
         .Block(0.17f, 3f).Block(0.2f, -4f).Block(0.45f, 0f).Block(0.48f, 5f).Block(0.76f, -3f)
         .Crosser(0.56f).Crosser(0.95f);
        // Lustiger (Sebastian 10.12.2026): Zeltwiese auf dem Hügel, Holzbrücke über den Bach, Hüpfburgen, Bretter-Schanze und die Schranke an der Rezeption.
        t.Heights(0f, 0f, 0.08f, 0f, 0.17f, 4.5f, 0.24f, 4.5f, 0.33f, 0f, 0.37f, 0f, 0.42f, 3.5f, 0.5f, 3.5f, 0.56f, 0f);
        t.Bridge(0.42f, 0.5f).Hump(0.925f, 1.8f);
        t.Bump(0.13f, 3f, 2.6f).Bump(0.27f, -3f, 2.6f).Ramp(0.775f, -4f).Sweeper(0.97f, 1, 9f);
        t.AddShortcut("ALLEY_CARAVANS", 0.18f, 0.37f, 3.4f, TrackSurface.Boards, HomeAlleyRatio, AlleyMaxRadius);
        t.AddShortcut("LAKE", 0.64f, 0.85f, 6f, TrackSurface.Water, WetRatio);
        return t;
    }

    /// <summary>
    /// Kleingarten-Pokal (Heimstrecke des Mähers), knapp 1 km Kiesweg mit vielen engen Ecken: Rasenstücke, Gehwegplatten,
    /// Gartenteich, Kürbisbeet. Abkürzung: quer durch den Gartenteich (Wasser; so kurz, dass sie sich für alle lohnt, am meisten für die Feuerwehr).
    /// </summary>
    public static RaceTrack Allotment()
    {
        var pts = P(0, 0, 70, 0, 120, -15, 135, -55, 110, -85, 70, -90, 50, -115, 65, -150, 110, -160, 150, -185, 150, -230,
            110, -255, 40, -250, 0, -225, -30, -180, -70, -170, -100, -140, -95, -95, -60, -70, -55, -35, -35, -8);
        var t = new RaceTrack(RaceTrackId.Allotment, pts, halfWidth: 9f) { BaseSurface = TrackSurface.Gravel };
        t.Zone(0.27f, 0.4f, Inner(t, 0.6f), TrackSurface.Grass)
         .Zone(0.45f, 0.5f, Outer(t, 0.5f), TrackSurface.Boards)
         .Zone(0.55f, 0.65f, Outer(t, 0.5f), TrackSurface.Grass)
         .Zone(0.8f, 0.84f, Inner(t, 0.4f), TrackSurface.Water)
         .Zone(0.9f, 0.98f, Inner(t, 0.5f), TrackSurface.Grass);
        t.Items(0.07f, 0.24f, 0.52f, 0.78f)
         .Boost(0.02f, -5f).Boost(0.42f, 4f).Boost(0.68f, -4f).Boost(0.88f, 4f)
         .Block(0.3f, -3f).Block(0.33f, 4f).Block(0.36f, -1f).Block(0.6f, 3f)
         .Crosser(0.48f).Crosser(0.7f);
        // Lustiger (Sebastian 10.12.2026): Hügelbeet, Komposthaufen zum Abheben, Rasensprenger, Schubkarren-Schanze, Gartenschlauch-Fontäne.
        t.Heights(0f, 0f, 0.5f, 0f, 0.56f, 3f, 0.62f, 3f, 0.67f, 0f);
        t.Hump(0.75f, 2.4f);
        t.Sweeper(0.335f, t.InnerSide, 8f).Sweeper(0.94f, t.InnerSide, 8f).Ramp(0.11f, 4f).Geyser(0.86f, -3f, 2.4f);
        t.AddShortcut("POND", 0.08f, 0.22f, 6f, TrackSurface.Water, WetRatio);
        return t;
    }

    /// <summary>
    /// Hafenrunde (Heimstrecke des Müllwagens), knapp 1,2 km Kaipflaster voller Fischkisten (der Müllwagen presst sie weg),
    /// Bohlen auf der Pier und eine Slipanlage im Wasser. Abkürzung: durch die Lagerhalle voller Kistenstapel (für alle).
    /// </summary>
    public static RaceTrack Harbour()
    {
        var pts = P(0, 0, 100, 0, 180, 0, 230, -20, 245, -65, 220, -100, 175, -105, 150, -130, 160, -175, 200, -200, 205, -245,
            165, -275, 100, -275, 60, -250, 20, -255, -30, -270, -75, -250, -90, -200, -80, -150, -95, -100, -80, -45, -45, -8);
        var t = new RaceTrack(RaceTrackId.Harbour, pts, halfWidth: 11f);
        t.Zone(0.55f, 0.65f, Outer(t, 0.5f), TrackSurface.Boards)
         .Zone(0.36f, 0.41f, Inner(t, 0.45f), TrackSurface.Water)
         .Zone(0.85f, 0.9f, Outer(t, 0.5f), TrackSurface.Water);
        t.Items(0.08f, 0.35f, 0.62f, 0.9f)
         .Boost(0.03f, 6f).Boost(0.25f, -6f).Boost(0.7f, 5f)
         .Block(0.12f, -4f).Block(0.14f, 4f).Block(0.3f, 0f).Block(0.32f, -6f).Block(0.47f, 5f).Block(0.5f, -3f)
         .Block(0.75f, 3f).Block(0.77f, -5f).Block(0.95f, 2f)
         .Crosser(0.36f).Crosser(0.9f);
        // Lustiger (Sebastian 10.12.2026): Klappbrücke über das Hafenbecken, Kranhaken, Laderampe als Schanze, Fender zum Abprallen,
        // Tunnel durch die Containerstapel, Buckel an der Fähranleger-Rampe.
        t.Drawbridge(0.43f).Sweeper(0.705f, -1, 10f).Ramp(0.66f, 5f).Bump(0.53f, -4f, 2f).Bump(0.57f, 4f, 2f);
        t.Heights(0f, 0f, 0.5f, 0f, 0.55f, 3f, 0.61f, 3f, 0.665f, 0f);
        t.Tunnel(0.76f, 0.82f).Hump(0.96f, 2.2f);
        t.AddShortcut("WAREHOUSE", 0.19f, 0.31f, 6f, TrackSurface.Asphalt, 0.8f).Block(0.3f, -2.5f).Block(0.5f, 2.5f).Block(0.7f, -1f);
        return t;
    }

    /// <summary>
    /// Vulkan-Freizeitpark-Ring (Heimstrecke der Feuerwehr), knapp 1,1 km: Gischt der Wildwasserbahn, Holzboden an der
    /// Geisterbahn, Lavafeld am Vulkan, Popcornberge. Abkürzung: durch die Lavahöhle (für alle, aber Lava
    /// bremst alle außer der Feuerwehr stark).
    /// </summary>
    public static RaceTrack ThemePark()
    {
        var pts = P(50, 0, 115, 0, 165, -15, 195, -60, 195, -115, 165, -155, 115, -165, 70, -140, 20, -105, -30, -70, -80, -45,
            -135, -50, -170, -95, -165, -160, -125, -205, -70, -210, -30, -170, 0, -120, 15, -70, 22, -25);
        var t = new RaceTrack(RaceTrackId.ThemePark, pts, halfWidth: 10f);
        t.Heights(0f, 0f, 0.24f, 0f, 0.3f, 4f, 0.33f, 4f, 0.38f, 0f, 0.8f, 0f, 0.86f, 8f, 0.92f, 8f, 0.985f, 0f);
        t.Hump(0.155f, 2.6f).Hump(0.18f, 2.6f).Hump(0.205f, 2.6f);
        t.Bridge(0.845f, 0.935f).Tunnel(0.6f, 0.68f);
        t.Zone(0.09f, 0.12f, (-t.HalfWidth - 1f, 3f), TrackSurface.Water)
         .Zone(0.45f, 0.52f, Inner(t, 0.5f), TrackSurface.Boards)
         .Zone(0.55f, 0.6f, Outer(t, 0.4f), TrackSurface.Lava)
         .Zone(0.69f, 0.76f, Inner(t, 0.5f), TrackSurface.Water);
        t.Ramp(0.075f, -4f);
        t.Items(0.04f, 0.33f, 0.52f, 0.78f)
         .Boost(0.24f, 5f).Boost(0.47f, -5f).Boost(0.75f, 5f).Boost(0.97f, -4f)
         .Block(0.27f, -3f).Block(0.29f, 4f).Block(0.5f, 0f)
         .Crosser(0.235f).Crosser(0.69f);
        t.Bump(0.31f, 3f).Bump(0.46f, -3f).Geyser(0.57f, -3f).Geyser(0.72f, 4f);
        t.AddShortcut("LAVACAVE", 0.58f, 0.735f, 6f, TrackSurface.Lava, 0.9f, side: 1);
        return t;
    }
}
