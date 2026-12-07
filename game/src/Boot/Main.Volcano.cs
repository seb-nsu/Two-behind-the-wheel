using Godot;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Vulkan-Freizeitpark (Biom 5): Flammen an der Stoßstange, solange der Feuer-Rammbock brennt (Magma-Fass oder Lava).
/// Läuft bei Host und Gast; der Gast bekommt den Zustand als Bit im Snapshot.
/// </summary>
public partial class Main
{
    private Node3D? _fireRam;

    /// <summary>Brennt die Stoßstange gerade (Tests)?</summary>
    internal bool FireRamVisible => _fireRam?.Visible == true;

    private void UpdateFireRam()
    {
        bool on = _combat.FireRamTimer > 0f;
        if (_fireRam == null)
        {
            if (!on) return;
            _fireRam = new Node3D { Name = "FeuerRammbock", Position = new Vector3(0, 0.7f, -2.7f) };
            for (int k = 0; k < 5; k++)
            {
                var flame = new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(0.5f, 0.9f, 0.5f), Material = Greybox.Mat(k % 2 == 0 ? new Color(1f, 0.45f, 0.08f) : new Color(1f, 0.85f, 0.2f), unshaded: true) },
                    Position = new Vector3(-1f + k * 0.5f, 0.3f, 0),
                };
                _fireRam.AddChild(flame);
            }
            _vehicle.AddChild(_fireRam);
        }
        _fireRam.Visible = on;
        if (!on) return;
        float t = Time.GetTicksMsec() / 1000f;
        int i = 0;
        foreach (var child in _fireRam.GetChildren())
            if (child is MeshInstance3D m)
            {
                float f = 0.7f + 0.5f * Mathf.Abs(Mathf.Sin(t * 13f + i++ * 1.7f));
                m.Scale = new Vector3(1f, f, 1f);
                m.Position = m.Position with { Y = 0.45f * f };
            }
    }
}
