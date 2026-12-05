using Godot;

namespace ZweiAmSteuer.World;

/// <summary>
/// Lädt ein Blockbench-Modell (.glb aus <c>res://assets/modelle/</c>) und ersetzt dessen Materialien durch das
/// PS1-Material aus <see cref="Greybox.Mat"/>, damit Modelle und Greybox gleich aussehen (Art-Bible Kapitel 5).
/// Die Textur des glTF-Materials wird übernommen und mit „Nearest“ gefiltert (macht der Shader).
/// </summary>
public static class Ps1Model
{
    /// <summary>Gibt <c>null</c> zurück, wenn die Datei fehlt; dann bleibt die Greybox stehen.</summary>
    public static Node3D? Load(string path)
    {
        if (!ResourceLoader.Exists(path))
            return null;
        if (GD.Load<PackedScene>(path)?.Instantiate() is not Node3D root)
            return null;
        Convert(root);
        return root;
    }

    private static void Convert(Node node)
    {
        if (node is MeshInstance3D mi && mi.Mesh != null)
        {
            for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
            {
                var src = mi.GetActiveMaterial(i) as BaseMaterial3D;
                var mat = Greybox.Mat(src?.AlbedoColor ?? Colors.White);
                if (src?.AlbedoTexture != null)
                    mat.SetShaderParameter("albedo_texture", src.AlbedoTexture);
                mi.SetSurfaceOverrideMaterial(i, mat);
            }
        }
        foreach (Node child in node.GetChildren())
            Convert(child);
    }
}
