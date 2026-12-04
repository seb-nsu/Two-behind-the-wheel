using Godot;
using GdUnit4;
using PhantomCamera;
using static GdUnit4.Assertions;

namespace ZweiAmSteuer.Tests;

/// <summary>
/// Prüft, dass das Phantom-Camera-Addon (GDScript) im .NET-Build lädt und über seine C#-Hüllen steuerbar ist.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PhantomCameraTest
{
    private static Node Root => ((SceneTree)Engine.GetMainLoop()).Root;

    [TestCase]
    public void Kamera3DUeberCSharpHuelleSteuerbar()
    {
        var script = GD.Load<Script>("res://addons/phantom_camera/scripts/phantom_camera/phantom_camera_3d.gd");
        AssertThat(script).IsNotNull();

        var node = AutoFree(new Node3D())!;
        node.SetScript(script);
        // Folgemodus ist in der C#-Hülle nur lesbar, also direkt als Eigenschaft setzen (wie im Inspektor)
        node.Set("follow_mode", (int)FollowMode3D.Simple);
        Root.AddChild(node);
        var target = AutoFree(new Node3D())!;
        Root.AddChild(target);

        var pcam = node.AsPhantomCamera3D();
        pcam.Priority = 7;
        pcam.FollowTarget = target;
        pcam.FollowOffset = new Vector3(0, 12, 18);

        AssertThat(pcam.FollowMode).IsEqual(FollowMode3D.Simple);
        AssertThat(pcam.Priority).IsEqual(7);
        AssertThat(pcam.FollowTarget).IsSame(target);
        AssertThat(pcam.FollowOffset).IsEqual(new Vector3(0, 12, 18));
    }

    [TestCase]
    public void ManagerAutoloadVorhanden()
    {
        AssertThat(Root.GetNodeOrNull("PhantomCameraManager")).IsNotNull();
    }
}
