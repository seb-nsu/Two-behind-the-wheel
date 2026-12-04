using Godot;
using GdUnit4;
using ZweiAmSteuer.CameraRig;
using static GdUnit4.Assertions;

namespace ZweiAmSteuer.Tests;

/// <summary>Beispiel für Godot-Tests mit gdUnit4Net: echte Nodes im Szenenbaum.</summary>
[TestSuite]
[RequireGodotRuntime]
public class KoopCameraRigTest
{
    private static Node Root => ((SceneTree)Engine.GetMainLoop()).Root;

    [TestCase]
    public void AttachSetztKameraUndStartposition()
    {
        var vehicle = AutoFree(new Node3D { Position = new Vector3(3, 0, -7) })!;
        var camera = AutoFree(new Camera3D())!;
        var rig = AutoFree(new KoopCameraRig())!;
        Root.AddChild(vehicle);
        Root.AddChild(camera);
        Root.AddChild(rig);

        rig.Attach(vehicle, camera);

        AssertThat(camera.Fov).IsEqual(45.0f);
        AssertThat(camera.Projection).IsEqual(Camera3D.ProjectionType.Perspective);
        AssertThat(rig.GlobalPosition).IsEqual(vehicle.GlobalPosition);
        AssertThat(rig.UseSteepAngle).IsFalse();
    }
}
