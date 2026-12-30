using Godot;

namespace ZweiAmSteuer.World;

/// <summary>
/// Leuchten (Turbo-Flamme, Scheinwerfer, Kern großer Explosionen) und die drei Schritte einer Explosion: Ring vom Aufrufer,
/// heller Kern beim Einschlag, Rauch und dunkler Fleck als Nachwirkung. Entschieden am 29.12.2026, Vergleichsbilder und
/// Kosten in <c>docs/BILDVERSUCHE.md</c>.
/// </summary>
public static class LightEffects
{
    /// <summary>Helle Farbe für das Leuchten: Werte über 1, nur das überstrahlt.</summary>
    public static Color Bright(Color c, float factor) =>
        new(c.R * factor, c.G * factor, c.B * factor, c.A);

    /// <summary>Leuchten ins Environment der Szene (nach dem Licht des Bioms).</summary>
    public static void ApplyEnvironment(Godot.Environment env)
    {
        env.GlowEnabled = true;
        env.GlowNormalized = false;
        env.GlowIntensity = 0.7f;
        env.GlowStrength = 1f;
        env.GlowBloom = 0f; // nur was über der Schwelle liegt, kein Schleier über dem ganzen Bild
        env.GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive;
        env.GlowHdrThreshold = 1.6f; // Sand und weiße Flächen in der Sonne bleiben darunter
    }

    /// <summary>Einschlag und Nachwirkung zum Ring dazu: heller Kern für drei Bilder, danach Rauchwürfel und ein
    /// dunkler Fleck. Mit „Weniger Blitze“ (Einstellungen) entfällt der Kern.</summary>
    public static void AddPunch(Node parent, Vector3 center, float radius, Color color)
    {
        if (radius < 2.5f) return; // kleine Platzer bleiben ruhig, sonst wird die Meute zum Blitzgewitter
        if (!GraphicsSettings.FewerFlashes) AddCore(parent, center, radius);

        var spot = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = radius * 0.6f, BottomRadius = radius * 0.6f, Height = 0.02f, RadialSegments = 10, Rings = 1, Material = Greybox.Mat(new Color(0.12f, 0.1f, 0.12f, 0.45f), unshaded: true) },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        parent.AddChild(spot);
        spot.GlobalPosition = center with { Y = 0.36f };
        var fade = spot.CreateTween();
        fade.TweenInterval(0.9);
        fade.TweenProperty(spot, "scale", new Vector3(0.05f, 1f, 0.05f), 0.4);
        fade.TweenCallback(Callable.From(spot.QueueFree));

        var smoke = Greybox.Mat(color.Lerp(new Color(0.35f, 0.33f, 0.36f), 0.75f) with { A = 0.8f }, unshaded: true);
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.Tau / 6f + radius;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            var puff = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = Vector3.One * radius * 0.28f, Material = smoke },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            parent.AddChild(puff);
            puff.GlobalPosition = center + dir * radius * 0.35f + Vector3.Up * 0.8f;
            var rise = puff.CreateTween();
            rise.TweenProperty(puff, "position", puff.Position + dir * radius * 0.45f + Vector3.Up * (1.6f + i % 3 * 0.5f), 0.7);
            rise.Parallel().TweenProperty(puff, "scale", Vector3.One * 0.05f, 0.7).SetDelay(0.15);
            rise.TweenCallback(Callable.From(puff.QueueFree));
        }
    }

    /// <summary>Brocken in der Farbe des Angriffs: spritzen hoch und fallen; Dornen (<paramref name="spikes"/>) stoßen aus dem Boden.</summary>
    public static void AddDebris(Node parent, Vector3 center, float radius, Color color, bool spikes)
    {
        int count = spikes ? 5 : 8;
        float size = Mathf.Clamp(radius * 0.14f, 0.25f, 0.7f);
        Mesh mesh = spikes
            ? new CylinderMesh { TopRadius = 0f, BottomRadius = size * 0.6f, Height = size * 4f, RadialSegments = 5, Rings = 1, Material = Greybox.Mat(color with { A = 1f }) }
            : new BoxMesh { Size = Vector3.One * size, Material = Greybox.Mat(color with { A = 1f }) };
        for (int i = 0; i < count; i++)
        {
            float a = i * Mathf.Tau / count + center.X;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            var piece = new MeshInstance3D { Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            parent.AddChild(piece);
            var from = center + dir * radius * (spikes ? 0.6f : 0.15f) + (spikes ? Vector3.Down * size * 2f : Vector3.Zero);
            piece.GlobalPosition = from;
            var move = piece.CreateTween();
            if (spikes)
            {
                piece.Rotation = new Vector3(dir.Z, 0f, -dir.X) * 0.35f;
                move.TweenProperty(piece, "position:y", piece.Position.Y + size * 3f, 0.12);
                move.TweenInterval(0.35);
                move.TweenProperty(piece, "position:y", piece.Position.Y, 0.25);
            }
            else
            {
                var top = piece.Position + dir * radius * 0.45f + Vector3.Up * (1.6f + i % 3 * 0.6f);
                move.TweenProperty(piece, "position", top, 0.2).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
                move.TweenProperty(piece, "position", piece.Position + dir * radius * 0.85f, 0.25).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
                move.TweenProperty(piece, "scale", Vector3.One * 0.05f, 0.15);
            }
            move.TweenCallback(Callable.From(piece.QueueFree));
        }
    }

    internal const string CoreName = "Blitzkern";

    private static void AddCore(Node parent, Vector3 center, float radius)
    {
        var core = new MeshInstance3D
        {
            Name = CoreName,
            Mesh = new SphereMesh { Radius = radius * 0.55f, Height = radius * 0.8f, RadialSegments = 8, Rings = 4, Material = Greybox.Mat(Bright(new Color(1f, 0.97f, 0.8f), 2f), unshaded: true) },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        parent.AddChild(core);
        core.GlobalPosition = center with { Y = 0.6f };
        var flash = core.CreateTween();
        flash.TweenInterval(0.05);
        flash.TweenProperty(core, "scale", Vector3.One * 0.05f, 0.08);
        flash.TweenCallback(Callable.From(core.QueueFree));
    }

    /// <summary>Leuchtende Streuscheiben an den Nachtlampen.</summary>
    public static void AddLens(Node3D lamps, Vector3 at)
    {
        lamps.AddChild(new MeshInstance3D
        {
            Name = at.X < 0 ? "StreuscheibeLinks" : "StreuscheibeRechts",
            Mesh = new BoxMesh { Size = new Vector3(0.45f, 0.4f, 0.12f), Material = Greybox.Mat(Bright(new Color(1f, 0.95f, 0.8f), 2f), unshaded: true) },
            Position = at,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }
}
