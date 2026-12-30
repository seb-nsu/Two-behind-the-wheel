using System.Collections.Generic;
using Godot;

namespace ZweiAmSteuer.World;

/// <summary>
/// Badegast aus wenigen Kästen (1,7 m hoch, Füße im Ursprung, Blick nach −Z) für Kunden in Arena und Duell, statt eines
/// Zylinders (Grafikrunde 30.12.2026). Farben stehen in den Eckpunkten, damit ein Mesh je Kleidung reicht und
/// die Figur auch in einem MultiMesh läuft.
/// </summary>
public static class PersonFigure
{
    private static readonly Color Skin = new(0.93f, 0.74f, 0.58f), Hair = new(0.36f, 0.23f, 0.14f), Straw = new(0.93f, 0.8f, 0.45f);
    private static readonly (Color Shirt, Color Shorts, bool Hat)[] Outfits =
    {
        (new(0.95f, 0.95f, 0.92f), new(0.2f, 0.45f, 0.75f), true),
        (new(0.98f, 0.75f, 0.25f), new(0.75f, 0.25f, 0.25f), false),
        (new(0.35f, 0.72f, 0.65f), new(0.93f, 0.9f, 0.8f), true),
        (new(0.9f, 0.45f, 0.5f), new(0.25f, 0.3f, 0.45f), false),
    };

    private static readonly Dictionary<int, ArrayMesh> s_cache = new();

    /// <summary>Figur mit der Kleidung Nummer <paramref name="outfit"/> (läuft im Kreis); gleiche Nummern teilen ein Mesh.</summary>
    public static ArrayMesh Get(int outfit)
    {
        int key = Mathf.PosMod(outfit, Outfits.Length);
        if (s_cache.TryGetValue(key, out var cached)) return cached;
        var (shirt, shorts, hat) = Outfits[key];
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        foreach (float s in new[] { -1f, 1f })
        {
            Box(st, new Vector3(0.2f, 0.4f, 0.24f), new Vector3(s * 0.15f, 0.2f, 0f), Skin);
            Box(st, new Vector3(0.26f, 0.3f, 0.32f), new Vector3(s * 0.15f, 0.5f, 0f), shorts);
            Box(st, new Vector3(0.16f, 0.5f, 0.2f), new Vector3(s * 0.4f, 0.88f, 0f), Skin);
            Box(st, new Vector3(0.2f, 0.18f, 0.24f), new Vector3(s * 0.4f, 1.08f, 0f), shirt);
        }
        Box(st, new Vector3(0.62f, 0.56f, 0.36f), new Vector3(0f, 0.9f, 0f), shirt);
        Box(st, new Vector3(0.44f, 0.4f, 0.42f), new Vector3(0f, 1.38f, 0f), Skin);
        foreach (float s in new[] { -1f, 1f }) Box(st, new Vector3(0.07f, 0.09f, 0.03f), new Vector3(s * 0.11f, 1.4f, -0.22f), Hair);
        if (hat)
        {
            Box(st, new Vector3(0.78f, 0.06f, 0.76f), new Vector3(0f, 1.58f, 0f), Straw);
            Box(st, new Vector3(0.44f, 0.16f, 0.42f), new Vector3(0f, 1.67f, 0f), Straw);
        }
        else Box(st, new Vector3(0.5f, 0.16f, 0.48f), new Vector3(0f, 1.62f, 0.02f), Hair);
        st.SetMaterial(Greybox.Mat(Colors.White, vertexColor: true));
        return s_cache[key] = st.Commit();
    }

    private static readonly Vector3[] Normals = { Vector3.Right, Vector3.Left, Vector3.Up, Vector3.Down, Vector3.Back, Vector3.Forward };

    /// <summary>Kasten mit fester Eckfarbe (die eingebauten Meshes bringen keine Eckfarben mit).</summary>
    internal static void Box(SurfaceTool st, Vector3 size, Vector3 center, Color color)
    {
        foreach (var n in Normals)
        {
            Vector3 u = Mathf.Abs(n.Y) > 0.5f ? Vector3.Right : Vector3.Up, v = n.Cross(u);
            Vector3 h = size / 2f, mid = center + n * h, du = u * h, dv = v * h;
            Vector3 a = mid - du - dv, b = mid - du + dv, c = mid + du + dv, d = mid + du - dv;
            foreach (var p in new[] { a, c, b, a, d, c }) // im Uhrzeigersinn von außen gesehen
            {
                st.SetColor(color.SrgbToLinear()); // der Shader nimmt Eckfarben linear
                st.SetNormal(n);
                st.SetUV(Vector2.Zero);
                st.AddVertex(p);
            }
        }
    }
}
