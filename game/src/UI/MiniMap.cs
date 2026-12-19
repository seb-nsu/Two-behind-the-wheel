using System;
using Godot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.UI;

/// <summary>
/// Minikarte unten rechts (Sebastians Wunsch, 06.12.2026): die ganze Arena mit ihren Zonen (Strand: Häuser, Promenade,
/// Dünen, Wege, Wasser, Seebrücke, Rettungsstation; Campingplatz: Wald, Badesee, Gassen, Stellplatz-Gruppen, Gebäude, Gas- und Fass-Lager; Kleingarten: Wege, Parzellen, Beete, Teich, Lager), dazu der Wagen als Pfeil, Gegner als rote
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
    private static readonly Color RoadworksC = new(1f, 0.5f, 0.1f);
    private static readonly Color VipC = new(1f, 0.82f, 0.2f);
    private static readonly Color VehicleC = new(1f, 0.45f, 0.75f);

    private CombatWorld? _combat;
    private RunDirector? _director;
    private Func<(Vector3 Pos, float Heading)>? _vehicle;
    private BiomeId _biome;

    /// <summary>Nachschub-Abwürfe: der letzte blinkt eine Weile gelb.</summary>
    public ZweiAmSteuer.Core.World.SupplyDrops? Supply { get; set; }

    /// <summary>
    /// Nachtschicht (Plan 7.3): Kleingegner nur so weit um den Wagen zeigen (Meter), 0 = alle. Bosse und Inspektoren
    /// bleiben sichtbar, sonst wäre die Karte in der Nacht der Ausweg aus der halben Sicht.
    /// </summary>
    public float EnemyRange { get; set; }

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
        else if (_biome == BiomeId.Garden) DrawGarden();
        else if (_biome == BiomeId.Harbour) DrawHarbour();
        else if (_biome == BiomeId.Volcano) DrawVolcano();
        else DrawBeach();

        // Greif-Poller (Gutachten 18.12.2026, Punkt 21): gelbe Punkte mit dunklem Rand.
        foreach (var hp in HookPosts.For(_biome))
        {
            var q = M(hp.X, hp.Y);
            DrawCircle(q, 2.6f, new Color(0.1f, 0.1f, 0.12f));
            DrawCircle(q, 1.7f, new Color(1f, 0.82f, 0.1f));
        }

        // Lieferzone.
        if (_director.Phase == StopPhase.Open)
        {
            var z = _director.ZonePos;
            float zr = _director.ZoneRadiusNow;
            DrawCircle(M(z.X, z.Y), Mathf.Max(3f, zr * S), new Color(0.3f, 1f, 0.4f, 0.5f));
            DrawArc(M(z.X, z.Y), Mathf.Max(4f, zr * S) + 1f, 0, Mathf.Tau, 16, new Color(0.3f, 1f, 0.4f), 1.5f);
            // Wahl (Gutachten 11.12.2026, Punkt 19): Großbestellung in Türkis neben der Werkstatt.
            if (_director.SecondOpen)
            {
                var b = _director.SecondPos;
                DrawCircle(M(b.X, b.Y), Mathf.Max(3f, RunDirector.ZoneRadius * S), new Color(0.3f, 0.9f, 1f, 0.5f));
                DrawArc(M(b.X, b.Y), Mathf.Max(4f, RunDirector.ZoneRadius * S) + 1f, 0, Mathf.Tau, 16, new Color(0.3f, 0.9f, 1f), 1.5f);
            }
        }

        // Schlusskunde im Final-Sprint: rosa, pulsiert.
        if (_director.Final == FinalPhase.Open)
        {
            var f = _director.FinalPos;
            float pulse = 1.5f * Mathf.Sin((float)Time.GetTicksMsec() * 0.01f);
            DrawCircle(M(f.X, f.Y), Mathf.Max(3.5f, RunDirector.FinalZoneRadius * S), new Color(1f, 0.45f, 0.75f, 0.55f));
            DrawArc(M(f.X, f.Y), Mathf.Max(5f, RunDirector.FinalZoneRadius * S) + 2f + pulse, 0, Mathf.Tau, 16, new Color(1f, 0.45f, 0.75f), 2f);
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
        var (car3, _) = _vehicle();
        var car = new System.Numerics.Vector2(car3.X, car3.Z);
        foreach (ref readonly var e in _combat.Enemies.Items)
        {
            var p = M(e.Pos.X, e.Pos.Y);
            if (e.Boss || e.Inspector) { DrawArc(p, 4.5f, 0, Mathf.Tau, 12, EnemyC, 2f); continue; }
            if (EnemyRange > 0f && System.Numerics.Vector2.DistanceSquared(e.Pos, car) > EnemyRange * EnemyRange) continue;
            float r = e.Def.Tough || e.Type != EnemyArchetype.Gnome ? 1.6f : 1.1f;
            DrawRect(new Rect2(p - new Vector2(r, r), new Vector2(r * 2f, r * 2f)), EnemyC);
        }

        // Baustelle (Schichtereignis): Baken als rot-weiße Punkte, damit man drumherum planen kann.
        foreach (ref readonly var h in _combat.Hazards.Items)
        {
            if (h.Kind != ZweiAmSteuer.Core.Combat.HazardKind.Roadworks) continue;
            DrawCircle(M(h.Pos.X, h.Pos.Y), 2.6f, RoadworksC);
        }

        // Wartende Kunden in ihrer Eissorte, mit weißem Rand.
        foreach (ref readonly var c in _combat.Customers.Items)
        {
            if (c.State != CustomerState.Waiting) continue;
            var p = M(c.Pos.X, c.Pos.Y);
            if (c.Vip) DrawArc(p, 7.5f, 0, Mathf.Tau, 16, VipC, 2f); // VIP-Kunde: goldener Ring
            if (ZweiAmSteuer.Combat.CombatRenderer.FlavorShapes)
            {
                // Form und Farbe der Wunschsorte wie über dem Kunden (Lesbarkeit 11.12.2026).
                DrawCircle(p, 5f, new Color(0f, 0f, 0f, 0.45f));
                DrawTextureRect(PixelIcons.Get(ZweiAmSteuer.Combat.CombatRenderer.FlavorIcon(c.Wants)), new Rect2(p - new Vector2(4.5f, 4.5f), new Vector2(9f, 9f)), false, FlavorColor(c.Wants));
                continue;
            }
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
        DrawPings(v);
    }

    /// <summary>Pings der Spieler (11.12.2026): Symbol am Ziel in der Spielerfarbe, pulsierender Ring, Linie vom Wagen.</summary>
    public PingBoard? Pings { get; set; }

    private void DrawPings(Vector2 car)
    {
        if (Pings == null) return;
        float t = (float)Time.GetTicksMsec() * 0.001f;
        foreach (var g in Pings.Active)
        {
            var c = PingView.PlayerColor(g.Player);
            var q = M(Mathf.Clamp(g.Pos.X, -WorldHalf, WorldHalf), Mathf.Clamp(g.Pos.Y, -WorldHalf, WorldHalf));
            float fade = Mathf.Clamp((PingBoard.Lifetime - g.Age) / 0.5f, 0f, 1f);
            DrawLine(car, q, c with { A = 0.5f * fade }, 1f);
            DrawArc(q, 6f + 3f * Mathf.Abs(Mathf.Sin(t * 6f)), 0, Mathf.Tau, 16, c with { A = fade }, 1.5f);
            DrawTextureRect(PixelIcons.Get(PingView.Icon(g.Kind)), new Rect2(q - new Vector2(6f, 6f), new Vector2(12f, 12f)), false, Colors.White with { A = fade });
        }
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
        Band(-WorldHalf, CampingLayout.ForestX, new Color(0.22f, 0.4f, 0.2f));
        // Badesee mit Liegewiese und Steg.
        Ellipse(CampingLayout.LakeCenter, CampingLayout.LakeRadius + new System.Numerics.Vector2(CampingLayout.LakeBeach, CampingLayout.LakeBeach), new Color(0.88f, 0.78f, 0.55f));
        Ellipse(CampingLayout.LakeCenter, CampingLayout.LakeRadius, ShallowC);
        float jx = CampingLayout.JettyStartX;
        var j0 = M(jx, CampingLayout.JettyZ - CampingLayout.JettyHalfWidth);
        DrawRect(new Rect2(j0, new Vector2(26f * S, Mathf.Max(1.5f, CampingLayout.JettyHalfWidth * 2f * S))), PromC);
        foreach (var l in CampingLayout.Lanes)
        {
            var a = l.AlongZ ? M(l.Center - l.HalfWidth, l.From) : M(l.From, l.Center - l.HalfWidth);
            var b = l.AlongZ ? M(l.Center + l.HalfWidth, l.To) : M(l.To, l.Center + l.HalfWidth);
            DrawRect(new Rect2(a, b - a), GravelC);
        }
        // Stellplatz-Gruppen als dunklere Flecken: dazwischen sieht man den freien Rasen.
        var groupC = new Color(0.3f, 0.47f, 0.22f);
        foreach (var c in CampingLayout.GroupCenters())
            DrawCircle(M(c.X, c.Y), Mathf.Max(2f, CampingLayout.GroupRadius * S), groupC);
        // Gebäude als helle Kästchen.
        var houseC = new Color(0.95f, 0.92f, 0.85f);
        foreach (var h in new[] { CampingLayout.Reception, CampingLayout.Shop, CampingLayout.WashHouses[0], CampingLayout.WashHouses[1] })
            DrawRect(new Rect2(M(h.X, h.Y) - new Vector2(2.5f, 2f), new Vector2(5f, 4f)), houseC);
        var toiletC = new Color(0.2f, 0.45f, 0.95f);
        foreach (var t in CampingLayout.ToiletRows)
            DrawRect(new Rect2(M(t.X, t.Y) - new Vector2(2f, 1f), new Vector2(4f, 2f)), toiletC);
        // Gas- und Fass-Lager als Rauten, damit man weiß, wo es Nachschub zum Werfen gibt.
        var barrelC = new Color(1f, 0.35f, 0.1f);
        var gasC = new Color(0.85f, 0.88f, 0.92f);
        foreach (var d in CampingLayout.Depots)
        {
            if (d.Kind is not (DepotKind.Barrels or DepotKind.Propane)) continue;
            var q = M(d.Pos.X, d.Pos.Y);
            DrawColoredPolygon(new[] { q + new Vector2(0, -2.5f), q + new Vector2(2.5f, 0), q + new Vector2(0, 2.5f), q + new Vector2(-2.5f, 0) }, d.Kind == DepotKind.Barrels ? barrelC : gasC);
        }
    }

    /// <summary>Kleingarten: Obstwiese außen, Wege, Parzellen (Alte Kolonie dunkel = Hecken), Beete, Teich, Bauten, Lager.</summary>
    private void DrawGarden()
    {
        Band(-WorldHalf, WorldHalf, new Color(0.36f, 0.55f, 0.27f));
        float r = GardenLayout.Ring + GardenLayout.RingWidth / 2f;
        Band(-r, r, GrassC, -r, r);
        var hedgeC = new Color(0.2f, 0.4f, 0.18f);
        var plotC = new Color(0.5f, 0.68f, 0.36f);
        foreach (var pc in GardenLayout.Parcels())
        {
            var a = M(pc.Area.Min.X, pc.Area.Min.Y);
            var b = M(pc.Area.Max.X, pc.Area.Max.Y);
            DrawRect(new Rect2(a, b - a), pc.Quarter == GardenLayout.Quarter.OldColony ? hedgeC : plotC);
        }
        var soilC = new Color(0.45f, 0.32f, 0.2f);
        foreach (var bed in GardenLayout.Beds())
        {
            var a = M(bed.Min.X, bed.Min.Y);
            var b = M(bed.Max.X, bed.Max.Y);
            DrawRect(new Rect2(a, b - a), soilC);
        }
        foreach (var l in GardenLayout.Paths)
        {
            var a = l.AlongZ ? M(l.Center - l.HalfWidth, l.From) : M(l.From, l.Center - l.HalfWidth);
            var b = l.AlongZ ? M(l.Center + l.HalfWidth, l.To) : M(l.To, l.Center + l.HalfWidth);
            DrawRect(new Rect2(a, b - a), GravelC);
        }
        Ellipse(GardenLayout.PondCenter, GardenLayout.PondRadius, ShallowC);
        // Wahrzeichen-Parzellen (Gutachten 18.12.2026, Punkt 26): Riesenzwerg rot, Gartenparty rosa, Wildnis gelbgrün.
        foreach (var (kind, pc) in GardenLayout.LandmarkParcels())
        {
            var a = M(pc.Area.Min.X, pc.Area.Min.Y);
            var b = M(pc.Area.Max.X, pc.Area.Max.Y);
            var col = kind switch
            {
                GardenLayout.LandmarkKind.GiantGnome => new Color(0.85f, 0.2f, 0.2f),
                GardenLayout.LandmarkKind.GardenParty => new Color(1f, 0.45f, 0.7f),
                _ => new Color(0.7f, 0.72f, 0.3f),
            };
            DrawRect(new Rect2(a, b - a), col);
            if (kind == GardenLayout.LandmarkKind.GiantGnome)
            {
                var q = M(pc.Area.Center.X, pc.Area.Center.Y);
                DrawColoredPolygon(new[] { q + new Vector2(0, -4f), q + new Vector2(3f, 3f), q + new Vector2(-3f, 3f) }, new Color(1f, 0.95f, 0.9f));
            }
        }
        var houseC = new Color(0.95f, 0.92f, 0.85f);
        foreach (var h in new[] { GardenLayout.Clubhouse, GardenLayout.FestTent })
            DrawRect(new Rect2(M(h.X, h.Y) - new Vector2(3f, 2f), new Vector2(6f, 4f)), houseC);
        var barrelC = new Color(1f, 0.35f, 0.1f);
        var fertC = new Color(0.9f, 0.9f, 0.3f);
        foreach (var d in GardenLayout.Depots)
        {
            if (d.Kind is not (DepotKind.Barrels or DepotKind.Fertilizer)) continue;
            var q = M(d.Pos.X, d.Pos.Y);
            DrawColoredPolygon(new[] { q + new Vector2(0, -2.5f), q + new Vector2(2.5f, 0), q + new Vector2(0, 2.5f), q + new Vector2(-2.5f, 0) }, d.Kind == DepotKind.Barrels ? barrelC : fertC);
        }
    }

    /// <summary>Hafen: Kai-Pflaster, Wasser im Osten und im Fischereihafen, Stege, Straßen, Stapel, Hallen, Lager.</summary>
    private void DrawHarbour()
    {
        var pavedC = new Color(0.55f, 0.55f, 0.55f);
        Band(-WorldHalf, WorldHalf, pavedC);
        Band(HarbourLayout.QuayX, WorldHalf, DeepC);
        var bc = HarbourLayout.BasinCenter; var bh = HarbourLayout.BasinHalf;
        DrawRect(new Rect2(M(bc.X - bh.X, bc.Y - bh.Y), new Vector2(bh.X * 2f, bh.Y * 2f) * S), DeepC);
        foreach (var l in HarbourLayout.Roads) Lane(l, new Color(0.32f, 0.32f, 0.34f));
        var woodC = new Color(0.6f, 0.45f, 0.28f);
        foreach (var l in HarbourLayout.Piers) Lane(l, woodC);
        var h = HarbourLayout.StackHalf;
        var stackC = new Color(0.75f, 0.3f, 0.2f);
        foreach (var st in HarbourLayout.Stacks())
            DrawRect(new Rect2(M(st.X - h.X, st.Y - h.Y), new Vector2(h.X * 2f, h.Y * 2f) * S), stackC);
        var wh = HarbourLayout.WarehouseHalf;
        foreach (var w in HarbourLayout.Warehouses)
            DrawRect(new Rect2(M(w.X - wh.X, w.Y - wh.Y), new Vector2(wh.X * 2f, wh.Y * 2f) * S), HouseC);
        DrawRect(new Rect2(M(HarbourLayout.HarbourOffice.X, HarbourLayout.HarbourOffice.Y) - new Vector2(3f, 2f), new Vector2(6f, 4f)), new Color(0.95f, 0.92f, 0.85f));
        DrawCircle(M(HarbourLayout.Lighthouse.X, HarbourLayout.Lighthouse.Y), 2.5f, new Color(0.95f, 0.2f, 0.2f));
        var barrelC = new Color(1f, 0.35f, 0.1f);
        var fishC = new Color(0.7f, 0.85f, 0.95f);
        var boxC = new Color(0.2f, 0.5f, 0.95f);
        foreach (var d in HarbourLayout.Depots)
        {
            if (d.Kind is not (DepotKind.Barrels or DepotKind.FishBarrels or DepotKind.Container)) continue;
            var q = M(d.Pos.X, d.Pos.Y);
            DrawColoredPolygon(new[] { q + new Vector2(0, -2.5f), q + new Vector2(2.5f, 0), q + new Vector2(0, 2.5f), q + new Vector2(-2.5f, 0) },
                d.Kind == DepotKind.Barrels ? barrelC : d.Kind == DepotKind.Container ? boxC : fishC);
        }
    }

    /// <summary>Vulkan-Freizeitpark: Basalt, Wege, Lava (orange), Dämme (rot), Vulkan, Lavasee, Piñatas, Magma-Lager.</summary>
    private void DrawVolcano()
    {
        Band(-WorldHalf, WorldHalf, new Color(0.3f, 0.27f, 0.27f));
        foreach (var l in VolcanoLayout.Paths) Lane(l, new Color(0.62f, 0.52f, 0.45f));
        var lavaC = new Color(1f, 0.45f, 0.08f);
        foreach (var l in VolcanoLayout.Lava) Lane(l, lavaC);
        Ellipse(VolcanoLayout.LavaLake, new System.Numerics.Vector2(VolcanoLayout.LavaLakeRadius), lavaC);
        var railC = new Color(0.85f, 0.2f, 0.25f);
        foreach (var r in VolcanoLayout.Rails)
        {
            float hl = VolcanoLayout.Rail.HalfLength, hw = VolcanoLayout.RailHalfWidth;
            var half = r.AlongX ? new Vector2(hl, hw) : new Vector2(hw, hl);
            DrawRect(new Rect2(M(r.Center.X - half.X, r.Center.Y - half.Y), half * 2f * S), railC);
        }
        DrawCircle(M(VolcanoLayout.Volcano.X, VolcanoLayout.Volcano.Y), VolcanoLayout.VolcanoRadius * S, new Color(0.32f, 0.22f, 0.2f));
        DrawCircle(M(VolcanoLayout.Volcano.X, VolcanoLayout.Volcano.Y), VolcanoLayout.VolcanoRadius * 0.3f * S, lavaC);
        foreach (var p in VolcanoLayout.Pinatas) DrawCircle(M(p.X, p.Y), 2.2f, new Color(1f, 0.45f, 0.7f));
        var magmaC = new Color(1f, 0.8f, 0.2f);
        foreach (var d in VolcanoLayout.Depots)
        {
            if (d.Kind != DepotKind.Magma) continue;
            var q = M(d.Pos.X, d.Pos.Y);
            DrawColoredPolygon(new[] { q + new Vector2(0, -2.5f), q + new Vector2(2.5f, 0), q + new Vector2(0, 2.5f), q + new Vector2(-2.5f, 0) }, magmaC);
        }
    }

    private void Lane(CampingLayout.Lane l, Color c)
    {
        var a = l.AlongZ ? M(l.Center - l.HalfWidth, l.From) : M(l.From, l.Center - l.HalfWidth);
        var b = l.AlongZ ? M(l.Center + l.HalfWidth, l.To) : M(l.To, l.Center + l.HalfWidth);
        DrawRect(new Rect2(a, b - a), c);
    }

    private void Ellipse(System.Numerics.Vector2 center, System.Numerics.Vector2 radius, Color c)
    {
        var pts = new Vector2[32];
        for (int i = 0; i < pts.Length; i++)
        {
            float a = i * Mathf.Tau / pts.Length;
            float x = Mathf.Clamp(center.X + Mathf.Cos(a) * radius.X, -WorldHalf, WorldHalf);
            float z = Mathf.Clamp(center.Y + Mathf.Sin(a) * radius.Y, -WorldHalf, WorldHalf);
            pts[i] = M(x, z);
        }
        DrawColoredPolygon(pts, c);
    }
}
