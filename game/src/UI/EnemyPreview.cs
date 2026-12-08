using Godot;
using ZweiAmSteuer.Combat;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.UI;

/// <summary>
/// Drehende Modellvorschau eines Gegners für Codex und Einsatz-Briefing (Testrunde 07.12.2026). Eigene kleine Welt
/// in einem SubViewport mit Kamera und Licht; nutzt dieselben Blockbench-Modelle wie das Spiel. Unbekannte Gegner
/// erscheinen im Codex als schwarzer Schattenriss. Der Boss hat kein Einzelmodell und wird aus Greybox-Teilen gebaut.
/// </summary>
public partial class EnemyPreview : SubViewportContainer
{
    private SubViewport _viewport = null!;
    private Node3D _pivot = null!;
    private MeshInstance3D _mesh = null!;
    private Node3D? _boss;
    private EnemyArchetype? _shown;
    private bool _silhouette;

    public bool HasModel => _mesh.Mesh != null || _boss != null;

    public override void _Ready()
    {
        Stretch = true;
        _viewport = new SubViewport { TransparentBg = true, OwnWorld3D = true, Size = new Vector2I(340, 150), RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible };
        AddChild(_viewport);
        var cam = new Camera3D { Fov = 35f };
        _viewport.AddChild(cam);
        cam.LookAtFromPosition(new Vector3(0f, 1.7f, 4.2f), new Vector3(0f, 0.75f, 0f));
        var sun = new DirectionalLight3D { LightEnergy = 1.2f };
        _viewport.AddChild(sun);
        sun.LookAtFromPosition(new Vector3(2f, 4f, 3f), Vector3.Zero);
        _viewport.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment { AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.9f, 0.88f, 0.95f), AmbientLightEnergy = 0.6f },
        });
        _pivot = new Node3D();
        _viewport.AddChild(_pivot);
        _mesh = new MeshInstance3D();
        _pivot.AddChild(_mesh);
    }

    public override void _Process(double delta)
    {
        if (Visible) _pivot.RotateY((float)delta * 0.9f);
    }

    /// <summary>Gegner zeigen; <paramref name="silhouette"/> färbt ihn schwarz (noch nicht begegnet).</summary>
    public void ShowEnemy(EnemyArchetype type, bool silhouette)
    {
        if (_shown == type && _silhouette == silhouette) return;
        _shown = type;
        _silhouette = silhouette;
        _boss?.QueueFree();
        _boss = null;
        _mesh.Mesh = null;
        if (type == EnemyArchetype.CrabBoss)
        {
            _boss = BossBlockout(silhouette);
            _boss.Scale = Vector3.One * 0.4f;
            _pivot.AddChild(_boss);
            return;
        }
        bool finalBoss = EnemyArchetypes.Get(type).IsBoss;
        string? file = finalBoss ? CombatRenderer.BossPreviewFile(type) : EnemyModels.FileFor(type);
        if (file == null || EnemyModels.LoadMesh(file) is not { } mesh) return;
        _mesh.Mesh = mesh;
        float scale = finalBoss ? 0.42f : type switch
        {
            EnemyArchetype.Elite => 1.6f,
            EnemyArchetype.Inspector => 2.2f,
            EnemyArchetype.Gull => 1.5f,
            EnemyArchetype.Jelly => 0.8f,
            _ => 1.2f,
        };
        _mesh.Scale = Vector3.One * scale;
        _mesh.Position = type == EnemyArchetype.Gull ? new Vector3(0f, 0.3f, 0f) : Vector3.Zero;
        // Tönung wie im Spiel: dort kommt sie als Instanzfarbe des MultiMesh, hier als Grundfarbe des Materials.
        Color tint = silhouette ? new Color(0.05f, 0.04f, 0.08f)
            : type switch
            {
                EnemyArchetype.Elite => new Color(0.55f, 0.2f, 0.8f).Lerp(Colors.White, 0.3f),
                EnemyArchetype.Inspector => new Color(1f, 0.45f, 0.05f).Lerp(Colors.White, 0.35f),
                EnemyArchetype.Gull => new Color(1f, 0.42f, 0.36f),
                _ => Colors.White,
            };
        _mesh.MaterialOverride = null;
        if (mesh.SurfaceGetMaterial(0) is ShaderMaterial sm)
        {
            var mat = (ShaderMaterial)sm.Duplicate();
            mat.SetShaderParameter("albedo", tint);
            mat.SetShaderParameter("use_vertex_color", false);
            _mesh.MaterialOverride = mat;
        }
    }

    private static Node3D BossBlockout(bool silhouette)
    {
        Color Pick(Color c) => silhouette ? new Color(0.05f, 0.04f, 0.08f) : c;
        var node = new Node3D();
        node.AddChild(Greybox.Box(new Vector3(4.6f, 2.2f, 3.8f), Pick(new Color(0.82f, 0.68f, 0.42f)), new Vector3(0, 1.4f, 0)));
        node.AddChild(Greybox.Box(new Vector3(4.8f, 0.3f, 2.4f), Pick(new Color(0.2f, 0.55f, 0.85f)), new Vector3(0, 2.7f, -0.4f)));
        node.AddChild(Greybox.Box(new Vector3(1.4f, 0.6f, 1.8f), Pick(new Color(0.85f, 0.25f, 0.15f)), new Vector3(-3.0f, 0.6f, -1.6f)));
        node.AddChild(Greybox.Box(new Vector3(1.4f, 0.6f, 1.8f), Pick(new Color(0.85f, 0.25f, 0.15f)), new Vector3(3.0f, 0.6f, -1.6f)));
        return node;
    }
}
