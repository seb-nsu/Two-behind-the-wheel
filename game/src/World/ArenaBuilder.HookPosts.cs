using Godot;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.World;

/// <summary>
/// Greif-Poller (Gutachten 18.12.2026, Punkt 21, <see cref="HookPosts"/>): je Biom drei auffällige Anker an Kurven.
/// Gelb-schwarz geringelt, mit Ring obendrauf und gelbem Kreis am Boden, damit man sie im Getümmel als
/// „hier Haken einhängen“ liest. Schwer, also Greifhaken-Anker wie Laternen und Hafenpoller.
/// </summary>
public partial class ArenaBuilder
{
    private static readonly Color PostYellow = new(1f, 0.82f, 0.1f);
    private static readonly Color PostBlack = new(0.1f, 0.1f, 0.12f);

    private bool _placingPost;

    private void BuildHookPosts()
    {
        _placingPost = true;
        foreach (var p in HookPosts.For(Biome))
            Place(HookPost(), new Vector3(p.X, 0, p.Y));
        _placingPost = false;
    }

    /// <summary>Arena-Prop im freien Kreis um einen Greif-Poller? Dann entsteht es nicht (der Schwung braucht Platz).</summary>
    private bool BlockedByHookPost(Node3D node, Vector3 pos) =>
        !_placingPost && node is BreakableProp && HookPosts.InClearing(Biome, new System.Numerics.Vector2(pos.X, pos.Z));

    private static BreakableProp HookPost()
    {
        const float h = 2.4f;
        var post = BreakableProp.Create(CollisionTier.Heavy, new Vector3(0.9f, h, 0.9f), PostYellow, cylinder: true);
        post.Name = "GreifPoller";
        // Schwarze Ringel, Kappe und Ring, an dem der Haken hängt.
        for (int k = 0; k < 3; k++)
            post.AddChild(Greybox.Cylinder(0.47f, 0.28f, PostBlack, new Vector3(0, 0.45f + k * 0.7f, 0)));
        post.AddChild(Greybox.Cylinder(0.55f, 0.2f, PostBlack, new Vector3(0, h + 0.1f, 0)));
        post.AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.35f, OuterRadius = 0.6f, Rings = 12, RingSegments = 6, Material = Greybox.Mat(PostYellow) },
            Position = new Vector3(0, h + 0.65f, 0),
            RotationDegrees = new Vector3(90f, 0, 0),
        });
        // Gelber Kreis am Boden: flacher Torus, liegt frei über jedem Untergrund (kein Flimmern mit Wegen und Rasen).
        post.AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = HookPosts.ClearRadius - 0.45f, OuterRadius = HookPosts.ClearRadius - 0.1f, Rings = 24, RingSegments = 4, Material = Greybox.Mat(PostYellow, unshaded: true) },
            Position = new Vector3(0, 0.08f, 0),
            Scale = new Vector3(1f, 0.15f, 1f),
        });
        return post;
    }
}
