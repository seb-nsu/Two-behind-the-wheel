using System;
using Godot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.UI;

/// <summary>
/// Minikarte unten rechts (Sebastians Wunsch, 06.12.2026): die ganze Arena mit ihren Zonen (Strand: Häuser, Promenade,
/// Dünen, Wege, Wasser, Seebrücke, Rettungsstation; Campingplatz: Gassen), dazu der Wagen als Pfeil, Gegner als rote
/// Punkte (Sondergegner größer, Boss und Inspektor als Ring), wartende Kunden in ihrer Eissorte und die offene Lieferzone.
/// Norden (−Z) ist oben, wie im Spielbild. Im Hof ausgeblendet.
/// </summary>
public partial class MiniMap : Control
{
    public const float MapSize = 168f;
    private const float WorldHalf = 175f;

    private static readonly Color Frame = new(0.05f, 0.05f, 0.08f, 0.75f);
    private static readonly Color SandC = new(0.86f, 0.7f, 0.44f);
    private static readonly Color DuneC = new(0.9f, 0.78f, 0.52f);
    private static readonly Color PromC = new(0.6f, 0.45f, 0.3f);
    private static readonly Color HouseC = new(0.75f, 0.72f, 0.68f);
    private static readonly Color ShallowC = new(0.25f, 0.72f, 0.8f);
    private static readonly Color DeepC = new(0.12f, 0.42f, 0.72f);
    private static readonly Color GrassC = new(0.42f, 0.62f, 0.3f);
    private static readonly Color GravelC = new(0.62f, 0.6f, 0.54f);
    private static readonly Color EnemyC = new(0.95f, 0.15f, 0.15f);
    private static readonly Color VehicleC = new(1f, 0.45f, 0.75f);

    private CombatWorld? _combat;
    private RunDirector? _director;
    private Func<(Vector3 Pos, float Heading)>? _vehicle;
    private BiomeId _biome;

    /// <summary>Nachschub-Abwürfe: der letzte blinkt eine Weile gelb.</summary>
    public ZweiAmSteuer.Core.World.SupplyDrops? Supply { get; set; }

    public void Init(CombatWorld combat, RunDirector director, Func<(Vector3, float)> vehicle, BiomeId biome)
    {
        _combat = combat;
        _director = director;
        _vehicle = vehicle;
        _biome = biome;
    }

    public override void _Ready()
    {
        Size = new Vector2(MapSize, MapSize);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Process(double delta)
    {
        Visible = _combat != null && _director != null && !_director.Hof.Active;
        if (Visible) QueueRedraw();
    }

    private static float S => MapSize / (WorldHalf * 2f);

    private static Vector2 M(float x, float z) => new((x + WorldHalf) * S, (z + WorldHalf) * S);

    private void Band(float x0, float x1, Color c, float z0 = -WorldHalf, float z1 = WorldHalf)
    {
        var a = M(Mathf.Max(x0, -WorldHalf), z0);
        var b = M(Mathf.Min(x1, WorldHalf), z1);
        DrawRect(new Rect2(a, b - a), c);
    }

    public override void _Draw()
    {
        if (_combat == null || _director == null || _vehicle == null) return;
        DrawRect(new Rect2(-3, -3, MapSize + 6, MapSize + 6), Frame);
        if (_biome == BiomeId.Camping) DrawCamping();
        else DrawBeach();

        // Lieferzone.
        if (_director.Phase == StopPhase.Open)
        {
            var z = _director.ZonePos;
            DrawCircle(M(z.X, z.Y), Mathf.Max(3f, RunDirector.ZoneRadius * S), new Color(0.3f, 1f, 0.4f, 0.5f));
            DrawArc(M(z.X, z.Y), Mathf.Max(4f, RunDirector.ZoneRadius * S) + 1f, 0, Mathf.Tau, 16, new Color(0.3f, 1f, 0.4f), 1.5f);
        }

        // Letzter Nachschub-Abwurf: gelber, pulsierender Ring.
        if (Supply is { MarkerVisible: true, Last: { } drop })
        {
            float pulse = 3.5f + 1.5f * Mathf.Sin((float)Time.GetTicksMsec() * 0.008f);
            var q = M(drop.Pos.X, drop.Pos.Y);
            DrawCircle(q, 2.5f, new Color(1f, 0.9f, 0.2f));
            DrawArc(q, pulse + 1.5f, 0, Mathf.Tau, 16, new Color(1f, 0.9f, 0.2f), 1.5f);
        }

        // Gegner.
        foreach (ref readonly var e in _combat.Enemies.Items)
        {
            var p = M(e.Pos.X, e.Pos.Y);
            if (e.Boss || e.Inspector) { DrawArc(p, 4.5f, 0, Mathf.Tau, 12, EnemyC, 2f); continue; }
            float r = e.Def.Tough || e.Type != EnemyArchetype.Gnome ? 1.6f : 1.1f;
            DrawRect(new Rect2(p - new Vector2(r, r), new Vector2(r * 2f, r * 2f)), EnemyC);
        }

        // Wartende Kunden in ihrer Eissorte, mit weißem Rand.
        foreach (ref readonly var c in _combat.Customers.Items)
        {
            if (c.State != CustomerState.Waiting) continue;
            var p = M(c.Pos.X, c.Pos.Y);
            DrawCircle(p, 3.6f, Colors.White);
            DrawCircle(p, 2.6f, FlavorColor(c.Wants));
        }

        // Wagen als Pfeil in Fahrtrichtung.
        var (pos, heading) = _vehicle();
        var v = M(pos.X, pos.Z);
        var fwd = new Vector2(-Mathf.Sin(heading), -Mathf.Cos(heading));
        var right = new Vector2(-fwd.Y, fwd.X);
        var tri = new[] { v + fwd * 6f, v - fwd * 4f + right * 4f, v - fwd * 4f - right * 4f };
        DrawColoredPolygon(tri, VehicleC);
        DrawPolyline(new[] { tri[0], tri[1], tri[2], tri[0] }, Colors.White, 1f);
    }

    private static Color FlavorColor(IceFlavor f) => f switch
    {
        IceFlavor.Strawberry => new Color(1f, 0.45f, 0.6f),
        IceFlavor.Pistachio => new Color(0.55f, 0.85f, 0.35f),
        IceFlavor.Blueberry => new Color(0.35f, 0.5f, 1f),
        _ => Colors.White,
    };

    private void DrawBeach()
    {
        Band(-WorldHalf, WorldHalf, SandC);
        Band(BeachLayout.HouseRowX - 8f, BeachLayout.HouseRowX + 6f, HouseC);
        Band(BeachLayout.PromenadeX - BeachLayout.PromenadeHalfWidth, BeachLayout.PromenadeX + BeachLayout.PromenadeHalfWidth, PromC);
        Band(BeachLayout.DuneMinX, BeachLayout.DuneMaxX, DuneC);
        foreach (float z in BeachLayout.PathZ)
            Band(BeachLayout.PromenadeX, BeachLayout.WetSandX, PromC, z - 1.5f, z + 1.5f);
        Band(BeachLayout.WaterStartX, BeachLayout.DeepWaterX, ShallowC);
        Band(BeachLayout.DeepWaterX, WorldHalf, DeepC);
        Band(BeachLayout.WetSandX, WorldHalf - 12f, PromC, BeachLayout.PierZ - BeachLayout.PierHalfWidth, BeachLayout.PierZ + BeachLayout.PierHalfWidth);
        // Strandlager als dunklere Flecken: dazwischen sieht man die freien Fahrbahnen.
        var campC = new Color(0.72f, 0.56f, 0.34f);
        foreach (var c in BeachLayout.CampCenters())
            DrawCircle(M(c.X, c.Y), Mathf.Max(2f, BeachLayout.CampRadius * S), campC);
        // Fass-Lager als kleine Rauten, damit man weiß, wo es Nachschub zum Werfen gibt.
        var barrelC = new Color(1f, 0.35f, 0.1f);
        foreach (var d in BeachLayout.Depots)
        {
            if (d.Kind != DepotKind.Barrels) continue;
            var q = M(d.Pos.X, d.Pos.Y);
            DrawColoredPolygon(new[] { q + new Vector2(0, -2.5f), q + new Vector2(2.5f, 0), q + new Vector2(0, 2.5f), q + new Vector2(-2.5f, 0) }, barrelC);
        }
        var red = new Color(0.9f, 0.15f, 0.12f);
        foreach (float z in BeachLayout.LifeguardTowerZ)
            DrawRect(new Rect2(M(BeachLayout.LifeguardTowerX, z) - new Vector2(1.5f, 1.5f), new Vector2(3f, 3f)), red);
        var st = BeachLayout.LifeguardStation;
        DrawRect(new Rect2(M(st.X, st.Y) - new Vector2(2.5f, 3f), new Vector2(5f, 6f)), red);
        var vb = BeachLayout.VolleyballCourt;
        DrawRect(new Rect2(M(vb.X - 8f, vb.Y - 4f), new Vector2(16f * S, 8f * S)), Colors.White, false, 1f);
    }

    private void DrawCamping()
    {
        Band(-WorldHalf, WorldHalf, GrassC);
        foreach (float c in CampingLayout.LaneCenters)
        {
            float w = Mathf.Abs(c) < 0.1f ? CampingLayout.MainRoadWidth : CampingLayout.LaneWidth;
            Band(c - w / 2f, c + w / 2f, GravelC, -CampingLayout.Inner, CampingLayout.Inner);
            var a = M(-CampingLayout.Inner, c - w / 2f);
            var b = M(CampingLayout.Inner, c + w / 2f);
            DrawRect(new Rect2(a, b - a), GravelC);
        }
    }
}
