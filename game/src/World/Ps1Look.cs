using Godot;

namespace ZweiAmSteuer.World;

/// <summary>
/// PS1-Render-Pipeline (Aufgabe 3.1): Das Spiel rendert intern mit 960 × 540 und skaliert mit harten Pixeln hoch
/// (project.godot, Stretch-Modus „viewport“). Dazu kommen Vertex-Snapping und affine Texturen in den Materialien
/// (<see cref="Greybox.Mat"/>) und diese Ebene mit 15-Bit-Farbtiefe und geordnetem Dithering unter dem HUD.
/// F5 schaltet alles außer der Auflösung ab (Vergleich, später Option „Retro-Effekte“ in den Einstellungen).
/// </summary>
public partial class Ps1Look : CanvasLayer
{
    private ColorRect _rect = null!;

    public bool Enabled { get; private set; } = true;

    public override void _Ready()
    {
        Layer = 0; // über dem 3D-Bild, unter HUD (1), Zonen-Pfeil (3) und Kartenwahl (5)
        _rect = new ColorRect
        {
            Name = "Farbtiefe",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/ps1_post.gdshader") },
        };
        _rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_rect);
        Apply();
    }

    public void Toggle()
    {
        Enabled = !Enabled;
        Apply();
    }

    private void Apply()
    {
        _rect.Visible = Enabled;
        RenderingServer.GlobalShaderParameterSet("ps1_jitter", Enabled ? 1f : 0f);
    }
}
