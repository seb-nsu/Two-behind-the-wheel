using Godot;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.UI;

namespace ZweiAmSteuer.Race;

/// <summary>Drehender Wagen auf einem Podest für die Wagenwahl, eigene kleine Welt wie <see cref="EnemyPreview"/>.</summary>
public partial class RaceCarPreview : SubViewportContainer
{
    private Node3D _pivot = null!;
    private RaceCarView? _car;
    private RaceVehicleId? _shown;
    private RaceVehicleId _want;

    public override void _Ready()
    {
        Stretch = true;
        MouseFilter = MouseFilterEnum.Ignore;
        var view = new SubViewport { TransparentBg = true, OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible };
        AddChild(view);
        var cam = new Camera3D { Fov = 30f };
        view.AddChild(cam);
        cam.LookAtFromPosition(new Vector3(0f, 3.6f, 10.5f), new Vector3(0f, 1.2f, 0f));
        var sun = new DirectionalLight3D { LightEnergy = 1.1f, LightColor = new Color(1f, 0.95f, 0.85f) };
        view.AddChild(sun);
        sun.LookAtFromPosition(new Vector3(3f, 5f, 4f), Vector3.Zero);
        view.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment { AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.85f, 0.82f, 0.95f), AmbientLightEnergy = 0.6f },
        });
        _pivot = new Node3D { Rotation = new Vector3(0, 2.6f, 0) };
        view.AddChild(_pivot);
        _pivot.AddChild(World.Greybox.Cylinder(3.1f, 0.25f, HudStyle.Violet.Darkened(0.45f), new Vector3(0, -0.13f, 0)));
        _pivot.AddChild(World.Greybox.Cylinder(3.25f, 0.12f, HudStyle.Gold.Darkened(0.1f), new Vector3(0, -0.24f, 0)));
        Refresh();
    }

    public void ShowCar(RaceVehicleId id)
    {
        _want = id;
        if (_pivot != null) Refresh();
    }

    private void Refresh()
    {
        if (_shown == _want) return;
        _shown = _want;
        _car?.QueueFree();
        _car = RaceCarView.Create(RaceVehicles.Get(_want), "", Colors.White);
        _pivot.AddChild(_car);
    }

    public override void _Process(double delta)
    {
        if (IsVisibleInTree()) _pivot.RotateY((float)delta * 0.7f);
    }
}
