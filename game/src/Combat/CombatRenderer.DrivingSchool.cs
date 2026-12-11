using System.Collections.Generic;
using Godot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Combat;

/// <summary>
/// Fahrschulwagen (08.12.2026): Leitkegel des Pylonen-Parcours und das Schild des Fahrlehrers über dem Wagen, damit
/// auch der Fahrer die Ansage sieht. Liest nur den Kampfzustand, läuft auf Host und Gast gleich.
/// </summary>
public partial class CombatRenderer
{
    private static readonly Color ConeOrange = new(1f, 0.45f, 0.08f);
    private readonly List<Node3D> _coneNodes = new();
    private Node3D? _sign;
    private MeshInstance3D? _signBoard;
    private Label3D? _signLabel;

    /// <summary>Sichtbare Leitkegel (Tests).</summary>
    public int ConesShown { get; private set; }
    /// <summary>Text des Schilds, leer, wenn keins oben ist (Tests).</summary>
    public string SignShown => _sign is { Visible: true } && _signLabel != null ? _signLabel.Text : "";

    private void RenderDrivingSchool(CombatWorld w, Vector3 vehiclePos)
    {
        var cones = w.Cones;
        while (_coneNodes.Count < cones.Length) _coneNodes.Add(MakeCone());
        for (int i = 0; i < _coneNodes.Count; i++)
        {
            var node = _coneNodes[i];
            node.Visible = i < cones.Length;
            if (!node.Visible) continue;
            var c = cones[i];
            node.Position = new Vector3(c.Pos.X, c.Flying ? 0.9f : 0f, c.Pos.Y);
            // Fliegende Kegel kippen und drehen sich, stehende wackeln, wenn sie abgenutzt sind.
            node.Rotation = c.Flying ? new Vector3(Mathf.Pi / 2f, _time * 14f + i, 0f) : new Vector3(0f, 0f, c.Hp < CombatWorld.ConeHp * 0.5f ? Mathf.Sin(_time * 18f + i) * 0.15f : 0f);
        }
        ConesShown = cones.Length;

        if (!w.IsDrivingSchool || w.SignPhase == SignPhase.Idle)
        {
            if (_sign != null) _sign.Visible = false;
            return;
        }
        if (_sign == null) MakeSign();
        _sign!.Visible = true;
        bool shown = w.SignPhase == SignPhase.Shown;
        _sign.Position = vehiclePos + new Vector3(0f, 4.2f + Mathf.Sin(_time * 4f) * 0.08f, 0f);
        _signLabel!.Text = w.Sign switch
        {
            DrivingSign.Left => "←",
            DrivingSign.Right => "→",
            DrivingSign.Stop => "STOP",
            DrivingSign.Fork => "← ?  →",
            _ => "",
        };
        // Wartend (nur der Schütze weiß Bescheid): klein und grau. Hochgehalten: groß, rot bei Stopp, sonst blau.
        _signBoard!.MaterialOverride = CachedMat(!shown ? new Color(0.55f, 0.55f, 0.6f) : w.Sign == DrivingSign.Stop ? new Color(0.85f, 0.1f, 0.1f) : new Color(0.15f, 0.35f, 0.9f));
        // Tafel zur Kamera drehen (nur um die Hochachse), damit beide sie von vorn sehen.
        if (GetViewport()?.GetCamera3D() is { } cam)
        {
            var to = cam.GlobalPosition - _sign.Position;
            _sign.Rotation = new Vector3(0f, Mathf.Atan2(to.X, to.Z), 0f);
        }
        _sign.Scale = Vector3.One * (shown ? 1f : 0.45f);
    }

    private Node3D MakeCone()
    {
        var node = new Node3D { Name = "Leitkegel" };
        node.AddChild(Greybox.Box(new Vector3(0.9f, 0.08f, 0.9f), ConeOrange, new Vector3(0f, 0.04f, 0f)));
        node.AddChild(Greybox.Cylinder(0.38f, 1.1f, ConeOrange, new Vector3(0f, 0.6f, 0f), topRadius: 0.06f));
        node.AddChild(Greybox.Cylinder(0.27f, 0.16f, Colors.White, new Vector3(0f, 0.68f, 0f), topRadius: 0.22f));
        AddChild(node);
        return node;
    }

    private void MakeSign()
    {
        _sign = new Node3D { Name = "Fahrlehrer-Schild", TopLevel = true };
        _sign.AddChild(Greybox.Box(new Vector3(0.12f, 1.4f, 0.12f), new Color(0.3f, 0.3f, 0.32f), new Vector3(0f, -0.9f, 0f)));
        _signBoard = Greybox.Box(new Vector3(2.4f, 1.5f, 0.15f), Colors.White);
        _sign.AddChild(_signBoard);
        _signLabel = new Label3D
        {
            FontSize = 160,
            OutlineSize = 24,
            PixelSize = 0.008f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Position = new Vector3(0f, 0f, 0.1f),
        };
        _sign.AddChild(_signLabel);
        AddChild(_sign);
    }
}
