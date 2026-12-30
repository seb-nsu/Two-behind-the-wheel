using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Combat;

/// <summary>
/// Blockbench-Modelle der Gegner (Plan 3.5, C-08) als MultiMesh je Modell. Jedes Modell nutzt die 32-Farben-Palette
/// als einzige Textur; beim Laden werden alle Meshes einer Datei zu einem verschmolzen, damit auch ein Blockbench-Export
/// mit einem Mesh je Würfel funktioniert. Fehlt eine Datei, zeichnet <see cref="CombatRenderer"/> wie bisher Kapseln.
/// </summary>
public sealed class EnemyModels
{
    public const string Folder = "res://assets/modelle/";

    private readonly Dictionary<string, MultiMesh> _byFile = new();
    private readonly Dictionary<MultiMesh, int> _count = new();

    /// <summary>Welche Datei ein Typ nutzt. Elite und Inspektor sind eingefärbte, größere Zwerge.</summary>
    public static string? FileFor(in Enemy e) => e.Type switch
    {
        EnemyArchetype.Gnome or EnemyArchetype.Elite or EnemyArchetype.Inspector or EnemyArchetype.Bucket => "gegner_zwerg",
        EnemyArchetype.Kamikaze => "gegner_boeller",
        EnemyArchetype.Gull => "gegner_moewe",
        EnemyArchetype.Crab => "gegner_krabbe",
        EnemyArchetype.Spitter => "gegner_spucker",
        EnemyArchetype.Lifeguard => "gegner_rettungsschwimmer",
        EnemyArchetype.Mole => e.Hidden ? "gegner_maulwurf_huegel" : "gegner_maulwurf",
        EnemyArchetype.Jelly => "gegner_qualle",
        EnemyArchetype.Octopus => "gegner_krake",
        _ => null,
    };

    /// <summary>Datei eines Typs ohne Zustand (Codex-Vorschau): Maulwurf über der Erde.</summary>
    public static string? FileFor(EnemyArchetype t) => FileFor(new Enemy { Type = t, State = EnemyState.Dazed });

    private static readonly Dictionary<string, ArrayMesh?> s_previewCache = new();

    /// <summary>Verschmolzenes Modell einer Datei für die Vorschau (zwischengespeichert), null wenn sie fehlt.</summary>
    public static ArrayMesh? LoadMesh(string file)
    {
        if (!s_previewCache.TryGetValue(file, out var mesh)) s_previewCache[file] = mesh = LoadMerged($"{Folder}{file}.glb");
        return mesh;
    }

    public int Loaded => _byFile.Count;

    /// <summary>Lädt alle Modelle, die es gibt, und hängt je eine MultiMeshInstance3D an <paramref name="parent"/>.</summary>
    public void Load(Node parent, int capacity)
    {
        foreach (string file in new[] { "gegner_zwerg", "gegner_boeller", "gegner_moewe", "gegner_krabbe", "gegner_spucker",
                     "gegner_rettungsschwimmer", "gegner_maulwurf", "gegner_maulwurf_huegel", "gegner_qualle", "gegner_krake" })
        {
            var mesh = LoadMerged($"{Folder}{file}.glb");
            if (mesh == null) continue;
            var mm = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseColors = true,
                Mesh = mesh,
                InstanceCount = capacity,
                VisibleInstanceCount = 0,
            };
            parent.AddChild(new MultiMeshInstance3D { Name = $"Modell_{file}", Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            _byFile[file] = mm;
            _count[mm] = 0;
        }
    }

    /// <summary>MultiMesh für einen Gegner oder null (dann Kapsel).</summary>
    public MultiMesh? For(in Enemy e) => FileFor(e) is { } f && _byFile.TryGetValue(f, out var mm) ? mm : null;

    /// <summary>MultiMesh für einen gerammten Gegner: wie <see cref="For"/>, der Maulwurf aber immer als Tier statt als Erdhügel.</summary>
    public MultiMesh? InFlight(EnemyArchetype type) => FileFor(type) is { } f && _byFile.TryGetValue(f, out var mm) ? mm : null;

    /// <summary>Einzelnes Modell zum Anhängen (Beute am Haken), Körpermitte im Ursprung; null, wenn die Datei fehlt.</summary>
    public static Node3D? MakeNode(EnemyArchetype type, float scale, Color tint)
    {
        if (FileFor(type) is not { } file || LoadMesh(file) is not { } mesh) return null;
        var mat = Greybox.Mat(tint);
        if (mesh.SurfaceGetMaterial(0) is ShaderMaterial src) mat.SetShaderParameter("albedo_texture", src.GetShaderParameter("albedo_texture"));
        var root = new Node3D();
        root.AddChild(new MeshInstance3D
        {
            Mesh = mesh, MaterialOverride = mat, Scale = Vector3.One * scale,
            Position = new Vector3(0f, -mesh.GetAabb().GetCenter().Y * scale, 0f),
        });
        return root;
    }

    private static readonly Dictionary<Mesh, Aabb> s_bounds = new();

    /// <summary>Hülle des Modells ohne Lage (für den Bewegungsprüfer: Unterkante über dem Boden).</summary>
    public static Aabb BoundsOf(MultiMesh mm)
    {
        if (!s_bounds.TryGetValue(mm.Mesh, out var box)) s_bounds[mm.Mesh] = box = mm.Mesh.GetAabb();
        return box;
    }

    public void Begin()
    {
        foreach (var mm in _byFile.Values) _count[mm] = 0;
    }

    public void Add(MultiMesh mm, in Transform3D t, Color c)
    {
        int i = _count[mm];
        if (i >= mm.InstanceCount) return;
        mm.SetInstanceTransform(i, t);
        mm.SetInstanceColor(i, c);
        _count[mm] = i + 1;
    }

    public void End()
    {
        foreach (var mm in _byFile.Values) mm.VisibleInstanceCount = _count[mm];
    }

    private static ArrayMesh? LoadMerged(string path)
    {
        if (!ResourceLoader.Exists(path) || GD.Load<PackedScene>(path)?.Instantiate() is not Node3D root)
            return null;
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        Texture2D? texture = null;
        bool any = false;
        Collect(root, Transform3D.Identity, st, ref texture, ref any);
        root.Free();
        if (!any) return null;
        var mat = Greybox.Mat(Colors.White, vertexColor: true);
        if (texture != null) mat.SetShaderParameter("albedo_texture", texture);
        st.SetMaterial(mat);
        return st.Commit();
    }

    private static void Collect(Node node, Transform3D parent, SurfaceTool st, ref Texture2D? texture, ref bool any)
    {
        var t = node is Node3D n3 ? parent * n3.Transform : parent;
        if (node is MeshInstance3D mi && mi.Mesh != null)
        {
            for (int s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
            {
                st.AppendFrom(mi.Mesh, s, t);
                any = true;
                if (texture == null && mi.Mesh.SurfaceGetMaterial(s) is BaseMaterial3D bm) texture = bm.AlbedoTexture;
            }
        }
        foreach (Node child in node.GetChildren()) Collect(child, t, st, ref texture, ref any);
    }
}
