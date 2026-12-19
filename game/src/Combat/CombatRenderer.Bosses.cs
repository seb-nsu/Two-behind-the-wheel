using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Combat;

/// <summary>
/// Abschlussbosse je Biom (08.12.2026): Blockbench-Modelle aus <c>tools/blockbench/boss_modelle.py</c>, bewegte Teile
/// (Flügel, Grilldeckel, Tentakel) als eigene Meshes, Haltung und Farbe aus <see cref="Enemy.Move"/> und
/// <see cref="Enemy.Gauge"/>. Läuft beim Gast genauso, weil beides im Snapshot steht.
/// </summary>
public partial class CombatRenderer
{
    private sealed class BossView
    {
        public required Node3D Root;
        public required MultiMesh Body;
        public readonly List<(Node3D Node, MultiMesh Mesh)> Parts = new();
        public MeshInstance3D? Extra;
        public MeshInstance3D? Grip;
        public OmniLight3D? Light;
        public float Height;
        public float Sink;
        public float Swing;
        /// <summary>Wunschblase des Kunden (hängt am Boss, wird mit ihm frei).</summary>
        public MeshInstance3D? Wish;
    }

    private readonly Dictionary<ushort, BossView> _bossViews = new();

    private static readonly Color ShieldGold = new(1f, 0.85f, 0.3f, 0.3f);
    private static readonly Color RippleBlue = new(0.25f, 0.45f, 0.85f, 0.55f);
    private static readonly Color KrakenViolet = new(0.45f, 0.2f, 0.62f);
    private static readonly Color WarningRed = new(1f, 0.12f, 0.08f);
    private static readonly Color GuanoWhite = new(0.95f, 0.95f, 0.85f, 0.85f);
    private static readonly Color ThornGreen = new(0.18f, 0.38f, 0.16f, 0.9f);
    private static readonly Color InkViolet = new(0.12f, 0.06f, 0.2f, 0.6f);
    private static readonly Color MagmaGlow = new(1f, 0.55f, 0.08f, 0.95f);
    private static readonly Color EmberRed = new(1f, 0.3f, 0.05f, 0.9f);

    private static string BossFile(EnemyArchetype t) => t switch
    {
        EnemyArchetype.GullKing => "boss_moewenkoenig",
        EnemyArchetype.GrillKing => "boss_grillkoenig",
        EnemyArchetype.GnomeKing => "boss_zwergenkoenig",
        EnemyArchetype.Kraken => "boss_hafenkrake",
        EnemyArchetype.Customer => "boss_kunde",
        EnemyArchetype.Raccoon => "boss_waschbaer",
        EnemyArchetype.Mower => "boss_maehroboter",
        EnemyArchetype.Fishmonger => "boss_fischhaendler",
        EnemyArchetype.Ghost => "boss_gespenst",
        _ => "boss_vulki",
    };

    /// <summary>Modell eines Abschlussbosses für die Codex-Vorschau.</summary>
    public static string BossPreviewFile(EnemyArchetype t) => BossFile(t);

    /// <summary>Knotenname des Bosses (Spieltest prüft ihn).</summary>
    public static string BossNodeName(EnemyArchetype t, ushort id) => $"Boss_{t}_{id}";

    private (Node3D Node, MultiMesh Mesh) Part(Node parent, string file, Color fallback, Vector3 fallbackSize, Vector3 fallbackOffset)
    {
        var mesh = (Mesh?)EnemyModels.LoadMesh(file);
        if (mesh == null)
        {
            // Ohne Modell: Greybox-Kiste in der Grundfarbe, damit der Boss trotzdem lesbar ist.
            var box = new BoxMesh { Size = fallbackSize };
            box.SurfaceSetMaterial(0, Greybox.Mat(Colors.White, vertexColor: true));
            mesh = box;
        }
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = 1, VisibleInstanceCount = 1 };
        mm.SetInstanceTransform(0, mesh is BoxMesh ? new Transform3D(Basis.Identity, fallbackOffset) : Transform3D.Identity);
        mm.SetInstanceColor(0, mesh is BoxMesh ? fallback : Colors.White);
        var node = new Node3D { Name = file };
        node.AddChild(new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        parent.AddChild(node);
        return (node, mm);
    }

    private BossView MakeBossView(in Enemy e)
    {
        var root = new Node3D { Name = BossNodeName(e.Type, e.Id) };
        AddChild(root);
        var body = Part(root, BossFile(e.Type), BossColor(e.Type), new Vector3(3.5f, 3.5f, 3.5f), new Vector3(0f, 1.75f, 0f));
        var v = new BossView { Root = root, Body = body.Mesh };
        switch (e.Type)
        {
            case EnemyArchetype.GullKing:
                for (int k = 0; k < 2; k++)
                    v.Parts.Add(Part(root, "boss_moewenkoenig_fluegel", BossColor(e.Type), new Vector3(3.8f, 0.2f, 1.6f), new Vector3(1.9f, 0f, 0f)));
                break;
            case EnemyArchetype.GrillKing:
                v.Parts.Add(Part(root, "boss_grillkoenig_deckel", new Color(0.1f, 0.1f, 0.12f), new Vector3(2.1f, 0.6f, 1.7f), new Vector3(0f, 0.3f, -0.85f)));
                v.Light = new OmniLight3D { LightColor = new Color(1f, 0.5f, 0.15f), OmniRange = 7f, LightEnergy = 0f, Position = new Vector3(0f, 2.6f, -1.7f) };
                root.AddChild(v.Light);
                break;
            case EnemyArchetype.GnomeKing:
                var shield = new MeshInstance3D { Mesh = new SphereMesh { Radius = 3.4f, Height = 6.8f, RadialSegments = 16, Rings = 8 }, Position = new Vector3(0f, 2.2f, 0f) };
                shield.MaterialOverride = Greybox.Mat(ShieldGold, unshaded: true);
                root.AddChild(shield);
                v.Extra = shield;
                break;
            case EnemyArchetype.Kraken:
                for (int k = 0; k < 6; k++)
                    v.Parts.Add(Part(root, "boss_hafenkrake_tentakel", KrakenViolet, new Vector3(0.7f, 4.4f, 0.7f), new Vector3(0f, 2.2f, 0f)));
                var ripple = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 3.6f, BottomRadius = 3.6f, Height = 0.05f, RadialSegments = 20, Rings = 1 } };
                ripple.MaterialOverride = Greybox.Mat(RippleBlue, unshaded: true);
                AddChild(ripple);
                v.Extra = ripple;
                var grip = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.7f, 0.7f, 1f) }, Visible = false };
                grip.MaterialOverride = Greybox.Mat(KrakenViolet);
                AddChild(grip);
                v.Grip = grip;
                break;
            case EnemyArchetype.MagmaMascot:
                v.Light = new OmniLight3D { LightColor = new Color(1f, 0.45f, 0.1f), OmniRange = 9f, LightEnergy = 1.5f, Position = new Vector3(0f, 5.8f, 0f) };
                root.AddChild(v.Light);
                break;
            case EnemyArchetype.Ghost:
                // Geisterbahn-Laterne in der linken Hand.
                v.Light = new OmniLight3D { LightColor = new Color(1f, 0.9f, 0.5f), OmniRange = 6f, LightEnergy = 1f, Position = new Vector3(-21.5f / 16f, 15f / 16f, -2.5f / 16f) };
                root.AddChild(v.Light);
                break;
            case EnemyArchetype.Customer:
                // Teile 0/1 Arme, 2 Unterkiefer, 3 Krone; dazu die Wunschblase über dem Kopf (Kugel in der Sortenfarbe).
                for (int k = 0; k < 2; k++)
                    v.Parts.Add(Part(root, "boss_kunde_arm", CustomerSkin, new Vector3(0.9f, 3.4f, 0.9f), new Vector3(0.45f, -1.7f, 0f)));
                v.Parts.Add(Part(root, "boss_kunde_kiefer", CustomerSkin, new Vector3(1.9f, 0.7f, 1f), new Vector3(0f, -0.35f, -0.2f)));
                v.Parts.Add(Part(root, "boss_kunde_krone", new Color(0.96f, 0.76f, 0.23f), new Vector3(1.9f, 0.8f, 1.9f), new Vector3(0f, 0.4f, 0f)));
                var wish = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.7f, Height = 1.4f, RadialSegments = 12, Rings = 6 }, Position = new Vector3(0f, 9f, 0f) };
                wish.MaterialOverride = Greybox.Mat(Colors.White, unshaded: true);
                var cone = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.55f, BottomRadius = 0.05f, Height = 1.2f, RadialSegments = 8 }, Position = new Vector3(0f, -0.85f, 0f) };
                cone.MaterialOverride = Greybox.Mat(new Color(0.77f, 0.54f, 0.35f));
                wish.AddChild(cone);
                root.AddChild(wish);
                v.Wish = wish;
                break;
        }
        return v;
    }

    private static Color BossColor(EnemyArchetype t) => t switch
    {
        EnemyArchetype.GullKing => GullWhite,
        EnemyArchetype.GrillKing => new Color(0.55f, 0.15f, 0.2f),
        EnemyArchetype.GnomeKing => new Color(0.4f, 0.2f, 0.55f),
        EnemyArchetype.Kraken => KrakenViolet,
        EnemyArchetype.Customer => new Color(0.42f, 0.77f, 0.94f),
        EnemyArchetype.Raccoon => new Color(0.55f, 0.55f, 0.6f),
        EnemyArchetype.Mower => new Color(0.43f, 0.68f, 0.23f),
        EnemyArchetype.Fishmonger => new Color(1f, 0.48f, 0.18f),
        EnemyArchetype.Ghost => new Color(1f, 0.98f, 0.94f),
        _ => FireOrange,
    };

    private static readonly Color CustomerSkin = new(0.95f, 0.71f, 0.63f);

    /// <summary>Abschlussboss zeichnen: Haltung je Ablauf, Teile bewegen, Farbe nach Glut, Schild, Phase und Treffer.</summary>
    private void ShowFinalBoss(in Enemy e, Vector3 vehiclePos, float dt)
    {
        _bossSeen.Add(e.Id);
        if (!_bossViews.TryGetValue(e.Id, out var v))
        {
            v = MakeBossView(e);
            _bossViews[e.Id] = v;
            _bosses[e.Id] = v.Root;
        }
        float t = _time + e.Id * 0.37f;
        float targetHeight = 0f, pitch = 0f, roll = 0f, scale = 1f;
        var tint = Colors.White;
        switch (e.Type)
        {
            case EnemyArchetype.GullKing:
                bool aloft = e.Move is BossMove.Circling or BossMove.DiveAim or BossMove.Calling;
                targetHeight = e.Move == BossMove.Diving ? 1.2f : aloft ? 5f + 0.4f * Mathf.Sin(t * 2f) : 0f;
                pitch = e.Move == BossMove.Diving ? 0.5f : e.Move == BossMove.Calling ? -0.45f : 0f;
                if (e.Move == BossMove.Grounded) roll = 0.25f * Mathf.Sin(t * 5f); // benommen
                float flap = e.Move switch
                {
                    BossMove.Grounded => -0.9f,
                    BossMove.Diving => 0.15f,
                    BossMove.Calling => 0.9f + 0.3f * Mathf.Sin(t * 14f),
                    _ => 0.6f * Mathf.Sin(t * (e.Move == BossMove.DiveAim ? 11f : 6f)),
                };
                for (int k = 0; k < 2; k++)
                {
                    var (node, _) = v.Parts[k];
                    float side = k == 0 ? 1f : -1f;
                    node.Position = new Vector3(side * 0.85f, 1.9f, -0.2f);
                    // Linker Flügel ist der rechte, um 180° gedreht; Schlag um die Längsachse.
                    node.Basis = new Basis(Vector3.Up, k == 0 ? 0f : Mathf.Pi) * new Basis(Vector3.Forward, -flap * (k == 0 ? 1f : 1f))
                        * (e.Move == BossMove.Diving ? new Basis(Vector3.Up, 0.5f) : Basis.Identity);
                }
                break;
            case EnemyArchetype.GrillKing:
                bool open = e.Move is BossMove.Overheated or BossMove.Gagging;
                var (lid, _) = v.Parts[0];
                lid.Position = new Vector3(0f, 35f / 16f, -13f / 16f);
                float angle = open ? 1.25f + 0.08f * Mathf.Sin(t * 9f) : e.Move == BossMove.Lobbing ? 0.25f * Mathf.Abs(Mathf.Sin(t * 20f)) : 0f;
                lid.Basis = new Basis(Vector3.Right, angle);
                v.Light!.LightEnergy = open ? 3f + Mathf.Sin(t * 12f) : 0.6f;
                if (e.Move == BossMove.Gagging) { tint = new Color(0.75f, 1f, 0.55f); roll = 0.18f * Mathf.Sin(t * 7f); }
                else if (open) tint = new Color(1.25f, 0.95f, 0.85f);
                targetHeight = e.Move == BossMove.Walking ? Mathf.Abs(Mathf.Sin(t * 4f)) * 0.25f : 0f;
                break;
            case EnemyArchetype.GnomeKing:
                v.Extra!.Visible = e.Gauge > 0f;
                v.Extra.Scale = Vector3.One * (0.95f + 0.05f * Mathf.Sin(t * 3f));
                ((ShaderMaterial)v.Extra.MaterialOverride).SetShaderParameter("albedo", ShieldGold with { A = 0.12f + 0.3f * e.Gauge });
                if (e.Move == BossMove.Exposed) { roll = 0.12f * Mathf.Sin(t * 9f); tint = new Color(1.2f, 0.9f, 0.9f); }
                if (e.Move == BossMove.Summoning) scale = 1f + 0.08f * Mathf.Abs(Mathf.Sin(t * 10f));
                targetHeight = Mathf.Abs(Mathf.Sin(t * 3f)) * 0.15f;
                break;
            case EnemyArchetype.Kraken:
                ShowKraken(e, v, vehiclePos, t, dt);
                break;
            case EnemyArchetype.Customer:
                ShowCustomer(e, v, t, dt, ref targetHeight, ref pitch, ref roll, ref scale, ref tint);
                break;
            case EnemyArchetype.Raccoon:
            case EnemyArchetype.Mower:
            case EnemyArchetype.Fishmonger:
            case EnemyArchetype.Ghost:
                ShowMidBoss(e, v, t, ref targetHeight, ref pitch, ref roll, ref scale, ref tint);
                break;
            case EnemyArchetype.MagmaMascot:
                float glow = e.Gauge;
                tint = e.Move == BossMove.Cooled ? new Color(0.5f, 0.55f, 0.65f) : new Color(1f + 0.4f * glow, 1f + 0.1f * glow, 1f - 0.2f * glow);
                v.Light!.LightEnergy = e.Move == BossMove.Cooled ? 0f : 0.5f + 2.5f * glow;
                targetHeight = e.Move == BossMove.StompWindUp ? 1.6f : e.Move == BossMove.Hot ? Mathf.Abs(Mathf.Sin(t * 3.5f)) * 0.3f : 0f;
                pitch = e.Move == BossMove.Throwing ? -0.3f : 0f;
                if (e.Move == BossMove.Cooled) roll = 0.05f * Mathf.Sin(t * 13f);
                break;
        }
        if (e.Enraged) { tint *= new Color(1.15f, 0.85f, 0.85f); scale *= 1.06f; }
        if (e.HitFlash > 0f) tint = new Color(1.8f, 1.8f, 1.8f);
        if (e.Type != EnemyArchetype.Kraken)
        {
            v.Height = Mathf.Lerp(v.Height, targetHeight, Mathf.Min(1f, dt * (e.Type is EnemyArchetype.GullKing or EnemyArchetype.Ghost ? 4f : 14f)));
            var basis = new Basis(Vector3.Up, e.Heading) * new Basis(Vector3.Right, -pitch) * new Basis(Vector3.Forward, roll);
            v.Root.Transform = new Transform3D(basis.Scaled(Vector3.One * scale), new Vector3(e.Pos.X, v.Height, e.Pos.Y));
        }
        v.Body.SetInstanceColor(0, tint);
        foreach (var (_, mesh) in v.Parts) mesh.SetInstanceColor(0, tint);
        ShowWeakSpot(e, e.Type == EnemyArchetype.Kraken ? 0f : v.Height);
    }

    private void ShowKraken(in Enemy e, BossView v, Vector3 vehiclePos, float t, float dt)
    {
        bool hidden = e.Move is BossMove.Submerged or BossMove.Surfacing;
        float sink = e.Move switch { BossMove.Submerged => -5f, BossMove.Surfacing => -3.2f, _ => -0.4f + 0.2f * Mathf.Sin(t * 1.5f) };
        v.Sink = Mathf.Lerp(v.Sink, sink, Mathf.Min(1f, dt * 5f));
        v.Root.Transform = new Transform3D(new Basis(Vector3.Up, e.Heading), new Vector3(e.Pos.X, v.Sink, e.Pos.Y));
        for (int k = 0; k < v.Parts.Count; k++)
        {
            var (node, _) = v.Parts[k];
            float a = k * Mathf.Tau / v.Parts.Count + 0.5f;
            node.Position = new Vector3(Mathf.Cos(a) * 3.2f, (hidden ? -1.5f : -0.6f) + 0.3f * Mathf.Sin(t * 2f + k), Mathf.Sin(a) * 3.2f);
            float sway = 0.25f * Mathf.Sin(t * 2.4f + k * 1.3f);
            // Tentakel biegen sich nach außen; beim Greifen lehnen sich alle nach vorn.
            float lean = e.Move == BossMove.Grabbing ? 0.6f : e.Move == BossMove.GrabWindUp ? 0.9f : 0.15f;
            node.Basis = new Basis(Vector3.Up, -a - Mathf.Pi / 2f) * new Basis(Vector3.Right, -lean + sway);
        }
        var ripple = v.Extra!;
        ripple.Visible = hidden;
        ripple.Position = new Vector3(e.Pos.X, 0.06f, e.Pos.Y);
        ripple.Scale = Vector3.One * (0.85f + 0.15f * Mathf.Sin(t * 6f));
        var grip = v.Grip!;
        grip.Visible = e.Move == BossMove.Grabbing;
        if (grip.Visible)
        {
            var from = new Vector3(e.Pos.X, 1.2f, e.Pos.Y);
            var to = vehiclePos + new Vector3(0f, 0.8f, 0f);
            var mid = (from + to) * 0.5f;
            float len = Mathf.Max(0.5f, from.DistanceTo(to));
            grip.GlobalTransform = new Transform3D(Basis.LookingAt((to - from).Normalized(), Vector3.Up) * Basis.FromScale(new Vector3(1f, 1f, len)), mid);
        }
    }

    /// <summary>
    /// Der Kunde: rennt mit schwingenden Armen, greift mit beiden Händen nach vorn, verschränkt beim Schmollen die Arme,
    /// reißt beim Schlingen den Mund auf, stolpert nach vorn. Krone nur als König (Phase 2), Wunschblase in der Sortenfarbe.
    /// </summary>
    private static void ShowCustomer(in Enemy e, BossView v, float t, float dt, ref float height, ref float pitch, ref float roll, ref float scale, ref Color tint)
    {
        bool running = e.Move == BossMove.Chasing;
        v.Swing = running ? v.Swing + dt * (e.Enraged ? 11f : 9f) : 0f;
        float sw = Mathf.Sin(v.Swing);
        float jaw = 0.12f;
        for (int k = 0; k < 2; k++)
        {
            var (arm, _) = v.Parts[k];
            float side = k == 0 ? 1f : -1f;
            arm.Position = new Vector3(side * 33f / 16f, 74f / 16f, 0f);
            // Vor = positive Drehung um X (Hand Richtung -Z), außen = Drehung um Z vom Körper weg.
            float fwd, outward = 0.08f, twist = 0f;
            switch (e.Move)
            {
                case BossMove.Snatching: fwd = 1.45f; outward = 0.05f; jaw = 0.5f; break;
                case BossMove.Sulking: fwd = 1.35f; outward = -0.55f; twist = 0.5f; break;
                case BossMove.Gobbling: fwd = 0.5f; outward = 2.3f + 0.15f * Mathf.Sin(t * 12f); jaw = 0.75f + 0.1f * Mathf.Sin(t * 16f); break;
                case BossMove.Tripped: fwd = 2.6f; outward = 0.6f; jaw = 0.45f; break;
                case BossMove.Arriving: fwd = 0f; outward = 2.6f; jaw = 0.6f; break;
                default: fwd = running ? 0.7f * sw * side : 0.1f; break;
            }
            var b = new Basis(Vector3.Right, fwd) * new Basis(Vector3.Back, outward * side) * new Basis(Vector3.Up, twist * side);
            arm.Basis = k == 0 ? b : b * new Basis(Vector3.Up, Mathf.Pi);
        }
        var (jawNode, _) = v.Parts[2];
        jawNode.Position = new Vector3(0f, 88f / 16f, -6f / 16f);
        jawNode.Basis = new Basis(Vector3.Right, -jaw);
        var (crown, _) = v.Parts[3];
        crown.Visible = e.Enraged;
        crown.Position = new Vector3(0f, 113f / 16f, 1f / 16f);
        crown.Basis = new Basis(Vector3.Forward, 0.12f);
        var wish = v.Wish!;
        wish.Visible = e.Cap != IceFlavor.None && e.Move is BossMove.Chasing or BossMove.Snatching;
        if (wish.Visible)
        {
            ((ShaderMaterial)wish.MaterialOverride).SetShaderParameter("albedo", FlavorColor(e.Cap));
            // Wunsch in der Form der Sorte, wie bei den Kunden (Lesbarkeit 11.12.2026).
            wish.Mesh = ScoopMesh(e.Cap);
            wish.Scale = Vector3.One * 1.4f;
            wish.Position = new Vector3(0f, 9f + 0.25f * Mathf.Sin(t * 3f), 0f);
        }
        switch (e.Move)
        {
            case BossMove.Chasing:
                height = Mathf.Abs(Mathf.Sin(v.Swing)) * 0.45f;
                pitch = 0.12f;
                roll = 0.06f * sw;
                break;
            case BossMove.Snatching: pitch = 0.3f; break;
            case BossMove.Sulking:
                roll = 0.05f * Mathf.Sin(t * 2f);
                pitch = -0.08f;
                tint = new Color(1.15f, 0.85f, 0.85f);
                break;
            case BossMove.Gobbling:
                scale = 1f + 0.05f * Mathf.Abs(Mathf.Sin(t * 8f));
                tint = new Color(1f, 1.1f, 1f);
                break;
            case BossMove.Tripped: pitch = 0.9f; height = 0f; break;
            case BossMove.Arriving: height = 0f; scale = 1f + 0.1f * Mathf.Sin(t * 20f); break;
        }
    }

    /// <summary>
    /// Zwischenbosse (19.12.2026): Waschbär hoppelt, duckt sich vor dem Anlauf und liegt beim Stolpern auf der Seite;
    /// Mähroboter rüttelt beim Mähen, blinkt beim Laden grün und ist mit leerem Akku grau; Hein und Fiete knien beim
    /// Wiederbeleben und zappeln im Netz (Fiete etwas bläulicher); das Gespenst schwebt, wird mit dem Bann heller und
    /// schrumpft beim Verschwinden.
    /// </summary>
    private static void ShowMidBoss(in Enemy e, BossView v, float t, ref float height, ref float pitch, ref float roll, ref float scale, ref Color tint)
    {
        switch (e.Type)
        {
            case EnemyArchetype.Raccoon:
                switch (e.Move)
                {
                    case BossMove.Prowling: height = Mathf.Abs(Mathf.Sin(t * 7f)) * 0.3f; break;
                    case BossMove.DashAim: pitch = -0.15f; scale = 1f - 0.06f * Mathf.Abs(Mathf.Sin(t * 18f)); break;
                    case BossMove.Dashing: pitch = 0.2f; height = 0.4f; break;
                    case BossMove.Fleeing: height = Mathf.Abs(Mathf.Sin(t * 12f)) * 0.45f; roll = 0.1f * Mathf.Sin(t * 12f); break;
                    case BossMove.Stumbled: roll = 1.35f; tint = new Color(1.15f, 1.05f, 0.9f); break;
                    case BossMove.Feasting: pitch = 0.3f + 0.1f * Mathf.Sin(t * 14f); tint = new Color(1f, 1.1f, 1f); break;
                }
                break;
            case EnemyArchetype.Mower:
                switch (e.Move)
                {
                    case BossMove.Mowing: height = 0.03f * Mathf.Abs(Mathf.Sin(t * 40f)); break;
                    case BossMove.MowAim: pitch = -0.08f; height = 0.06f * Mathf.Abs(Mathf.Sin(t * 50f)); break;
                    case BossMove.Homing: tint = new Color(1.1f, 0.9f, 0.8f); break;
                    case BossMove.Docked: tint = new Color(0.85f, 1.1f + 0.2f * Mathf.Abs(Mathf.Sin(t * 5f)), 0.85f); break;
                    case BossMove.Drained: tint = new Color(0.55f, 0.55f, 0.6f); roll = 0.06f; break;
                }
                // Akku fast leer: rotes Blinken.
                if (e.Move == BossMove.Mowing && e.Gauge < 0.3f && Mathf.Sin(t * 10f) > 0f) tint *= new Color(1.3f, 0.8f, 0.8f);
                break;
            case EnemyArchetype.Fishmonger:
                if (e.Id % 2 == 1) tint = new Color(0.85f, 0.95f, 1.15f); // Fiete
                switch (e.Move)
                {
                    case BossMove.Flanking: height = Mathf.Abs(Mathf.Sin(t * 6f)) * 0.15f; break;
                    case BossMove.NetAim: pitch = -0.2f; scale = 1.04f; break;
                    case BossMove.Tangled: roll = 0.25f * Mathf.Sin(t * 9f); tint *= new Color(1.15f, 1.1f, 0.85f); break;
                    case BossMove.Mourning: pitch = 0.55f; height = -0.3f; break;
                }
                break;
            case EnemyArchetype.Ghost:
                float bright = 0.6f + 0.6f * e.Gauge;
                tint = new Color(bright, bright, bright * 1.08f);
                height = 1.2f + 0.4f * Mathf.Sin(t * 2.2f);
                switch (e.Move)
                {
                    case BossMove.BooAim: scale = 1.1f + 0.05f * Mathf.Sin(t * 20f); break;
                    case BossMove.Booing: pitch = 0.35f; height = 0.8f; break;
                    case BossMove.Vanishing: scale = 0.25f; tint = new Color(0.4f, 0.4f, 0.5f); break;
                    case BossMove.Banished: height = 0.2f; roll = 0.12f * Mathf.Sin(t * 8f); tint = new Color(1.5f, 1.45f, 1.2f); break;
                }
                if (v.Light != null) v.Light.LightEnergy = e.Move == BossMove.Vanishing ? 0f : 0.8f + 0.3f * Mathf.Sin(t * 6f);
                break;
        }
    }

    // Schwäche am Boss zeigen (Lesbarkeit 11.12.2026, statt langer Texte): Fadenkreuz pocht dort, wo es gerade wirkt,
    // ein Schild steht über ihm, solange er gepanzert ist, ein Symbol sagt, was ihn öffnet (Kälte, Bimmel).
    private readonly Dictionary<ushort, Sprite3D> _weakMarks = new();

    /// <summary>Für Tests: Symbol über dem Boss (crosshair, shield, snow, bell) oder leer.</summary>
    public string BossMarkIcon { get; private set; } = "";

    private enum Mark { None, Weak, Armored, Cool, Chime }

    /// <summary>Was über dem Boss steht und wo (Weltlage).</summary>
    private static (Mark Mark, Vector3 At) WeakSpot(in Enemy e, float height)
    {
        var center = new Vector3(e.Pos.X, height, e.Pos.Y);
        switch (e.Type)
        {
            case EnemyArchetype.CrabBoss:
                if (e.FlipTimer > 0f) return (Mark.Weak, center + new Vector3(0f, 5.5f, 0f));
                // Hinten (+Z im Boss-Raum): dort sitzt die leuchtende Schwachstelle.
                var back = new Vector3(Mathf.Sin(e.Heading), 0f, Mathf.Cos(e.Heading));
                return (Mark.Weak, center + back * 3.2f + new Vector3(0f, 2.6f, 0f));
            case EnemyArchetype.GullKing:
                return e.Move == BossMove.Grounded ? (Mark.Weak, center + new Vector3(0f, 4.2f, 0f)) : (Mark.None, center);
            case EnemyArchetype.GrillKing:
                return (e.Move is BossMove.Overheated or BossMove.Gagging ? Mark.Weak : Mark.Armored, center + new Vector3(0f, 4.8f, 0f));
            case EnemyArchetype.GnomeKing:
                return (e.Gauge > 0f ? Mark.Armored : Mark.Weak, center + new Vector3(0f, 5f, 0f));
            case EnemyArchetype.Kraken:
                return e.Move is BossMove.Up or BossMove.GrabWindUp or BossMove.Grabbing ? (Mark.Weak, center + new Vector3(0f, 5f, 0f)) : (Mark.None, center);
            case EnemyArchetype.MagmaMascot:
                return (e.Move == BossMove.Cooled ? Mark.Weak : Mark.Cool, center + new Vector3(0f, 5.2f, 0f));
            case EnemyArchetype.Raccoon:
                return e.Move is BossMove.Stumbled or BossMove.Fleeing or BossMove.Feasting ? (Mark.Weak, center + new Vector3(0f, 4f, 0f)) : (Mark.None, center);
            case EnemyArchetype.Mower:
                return e.Move switch
                {
                    BossMove.Drained => (Mark.Weak, center + new Vector3(0f, 3.5f, 0f)),
                    BossMove.Homing => (Mark.None, center),
                    _ => (Mark.Armored, center + new Vector3(0f, 3.5f, 0f)),
                };
            case EnemyArchetype.Fishmonger:
                return e.Move is BossMove.Tangled or BossMove.Mourning ? (Mark.Weak, center + new Vector3(0f, 4.5f, 0f)) : (Mark.None, center);
            case EnemyArchetype.Ghost:
                return e.Move == BossMove.Banished ? (Mark.Weak, center + new Vector3(0f, 5.5f, 0f)) : (Mark.None, center);
            case EnemyArchetype.Customer:
                return e.Move switch
                {
                    BossMove.Gobbling or BossMove.Tripped => (Mark.Weak, center + new Vector3(0f, 6f, 0f)),
                    BossMove.Sulking => (Mark.Chime, center + new Vector3(0f, 6f, 0f)),
                    _ => (Mark.None, center),
                };
        }
        return (Mark.None, center);
    }

    private void ShowWeakSpot(in Enemy e, float height)
    {
        var (mark, at) = WeakSpot(e, height);
        if (!_weakMarks.TryGetValue(e.Id, out var s))
        {
            s = new Sprite3D
            {
                Name = $"Schwaeche{e.Id}", Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest, NoDepthTest = true, RenderPriority = 4, Shaded = false,
            };
            AddChild(s);
            _weakMarks[e.Id] = s;
        }
        s.Visible = mark != Mark.None;
        string icon = mark switch { Mark.Weak => "crosshair", Mark.Armored => "shield", Mark.Cool => "snow", Mark.Chime => "bell", _ => "" };
        BossMarkIcon = icon;
        if (!s.Visible) return;
        s.Texture = ZweiAmSteuer.UI.PixelIcons.Get(icon);
        s.Position = at;
        // Schwachstelle pocht schnell und leuchtet, Panzer steht ruhig und blass.
        bool weak = mark == Mark.Weak;
        float pulse = weak ? 1f + 0.25f * Mathf.Abs(Mathf.Sin(_time * 7f)) : 1f;
        s.PixelSize = (weak ? 0.26f : 0.15f) * pulse;
        s.Modulate = weak ? new Color(1.4f, 1.25f, 0.6f) : new Color(1f, 1f, 1f, 0.75f);
    }

    /// <summary>Abschlussboss weg: Zusatz-Knoten außerhalb des Bosses aufräumen.</summary>
    private void DropBossView(ushort id)
    {
        if (_weakMarks.Remove(id, out var mark)) mark.QueueFree();
        BossMarkIcon = "";
        if (!_bossViews.TryGetValue(id, out var v)) return;
        v.Extra?.QueueFree();
        v.Grip?.QueueFree();
        _bossViews.Remove(id);
    }

    /// <summary>Farbe und Höhe der Boss-Flächen. Gibt false zurück, wenn die Fläche keine Boss-Fläche ist.</summary>
    private static readonly Color RoadworksRed = new(0.92f, 0.22f, 0.12f);
    private static readonly Color RoadworksLamp = new(1f, 0.75f, 0.1f);

    private bool BossHazardLook(in Hazard h, int i, out Color color, out float height, out float y)
    {
        color = default;
        height = 1f;
        y = 0.03f;
        switch (h.Kind)
        {
            case HazardKind.BossWarning:
                // Zielkreis: pulsiert immer schneller, je näher der Einschlag (beim Gast nur grob, dort fehlt die Restzeit).
                float urgency = Mathf.Clamp(1f - h.Life / 1.6f, 0f, 1f);
                float pulse = 0.5f + 0.5f * Mathf.Sin(_time * (8f + 18f * urgency) + i);
                color = WarningRed with { A = 0.15f + 0.3f * urgency + 0.15f * pulse };
                y = 0.07f;
                return true;
            case HazardKind.Guano: color = GuanoWhite; y = 0.05f; return true;
            case HazardKind.Embers: color = EmberRed * new Color(1f, 0.8f + 0.2f * Mathf.Sin(_time * 18f + i), 1f, 1f); height = 4f; y = 0.08f; return true;
            case HazardKind.Thorns: color = ThornGreen; height = 22f; y = 0.4f; return true;
            case HazardKind.Ink: color = InkViolet; height = 45f + 5f * Mathf.Sin(_time * 2f + i); y = 0.9f; return true;
            case HazardKind.Roadworks:
                // Baken der Baustelle (Schichtereignis): rot-weiß im Wechsel, 1,2 m hoch, die Warnleuchten blinken.
                bool lamp = Mathf.Sin(_time * 7f + i * 1.3f) > 0.6f;
                color = lamp ? RoadworksLamp : i % 2 == 0 ? RoadworksRed : Colors.White;
                height = 30f;
                y = 0.6f;
                return true;
            // Fischernetz: helles Seilgeflecht knapp über dem Boden; Ladestation: grün pulsierende Platte.
            case HazardKind.Net: color = new Color(0.9f, 0.8f, 0.55f, 0.75f); height = 3f; y = 0.12f; return true;
            case HazardKind.Dock: color = new Color(0.35f, 0.95f, 0.45f, 0.35f + 0.2f * Mathf.Abs(Mathf.Sin(_time * 3f))); y = 0.04f; return true;
            case HazardKind.Magma: color = MagmaGlow * new Color(1f, 0.85f + 0.15f * Mathf.Sin(_time * 6f + i), 1f, 1f); y = 0.05f; return true;
        }
        return false;
    }
}
