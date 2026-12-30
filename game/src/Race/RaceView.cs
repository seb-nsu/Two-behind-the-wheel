using Godot;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Race;
using ZweiAmSteuer.UI;
using ZweiAmSteuer.World;
using NVec2 = System.Numerics.Vector2;

namespace ZweiAmSteuer.Race;

/// <summary>
/// Blick auf einen Wagen: Verfolgerkamera, Anzeige und die Geräte, die ihn steuern. Allein oder zu zweit in einem Wagen
/// gibt es einen über das ganze Bild, mit zwei Wagen an einem Rechner zwei nebeneinander (je ein SubViewport, der die
/// Welt der Szene mitbenutzt).
/// </summary>
public sealed class RaceView
{
    private readonly bool _split;
    private float _yaw, _height, _tunnel, _lift, _shake;
    private readonly MeshInstance3D? _reticle;

    /// <summary>Nummer des Wagens in <see cref="RaceSimulation.Racers"/>.</summary>
    public int Car { get; }
    /// <summary>Gerät des Fahrers und des Schützen; null = sitzt am anderen Rechner oder ist ein Computer.</summary>
    public InputDevice? Driver { get; }
    public InputDevice? Gunner { get; }
    /// <summary>Einer macht beides.</summary>
    public bool Alone => Driver != null && Driver == Gunner;
    public Camera3D Camera { get; }
    public RaceHud Hud { get; }
    /// <summary>Kamera sitzt im Blickfeld dieses Containers (nur geteilter Bildschirm).</summary>
    public SubViewportContainer? Container { get; }

    /// <param name="world">Knoten für Kamera (ganzes Bild) und Fadenkreuz.</param>
    /// <param name="back">Ebene hinter dem PS1-Filter für die Teilbilder.</param>
    /// <param name="front">HUD-Ebene.</param>
    /// <param name="slot">−1 = ganzes Bild, 0 = linke, 1 = rechte Hälfte.</param>
    public RaceView(Node3D world, CanvasLayer back, CanvasLayer front, int car, InputDevice? driver, InputDevice? gunner, int slot, bool shots)
    {
        Car = car;
        Driver = driver;
        Gunner = gunner;
        _split = slot >= 0;
        Camera = new Camera3D { Name = "Kamera" + car, Fov = BaseFov, Far = 900f, Position = new Vector3(0, 40, 40) };
        Hud = new RaceHud(_split ? 480f : 960f, shots) { Name = "RennHud" + car, Position = new Vector2(slot == 1 ? 480 : 0, 0) };
        if (_split)
        {
            Container = new SubViewportContainer { Name = "Bild" + car, Stretch = true, Position = new Vector2(slot * 480, 0), Size = new Vector2(480, 540), MouseFilter = Control.MouseFilterEnum.Ignore };
            var view = new SubViewport { RenderTargetUpdateMode = SubViewport.UpdateMode.Always, PositionalShadowAtlasSize = 0 };
            Container.AddChild(view);
            view.AddChild(Camera);
            back.AddChild(Container);
        }
        else world.AddChild(Camera);
        Camera.Current = true;
        front.AddChild(Hud);
        if (shots)
        {
            _reticle = new MeshInstance3D
            {
                Name = "Fadenkreuz",
                Mesh = new TorusMesh { InnerRadius = 0.75f, OuterRadius = 1f, Rings = 12, RingSegments = 4, Material = Greybox.Mat(LightEffects.Bright(HudStyle.Pink, 1.3f), unshaded: true) },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            world.AddChild(_reticle);
        }
    }

    private float BaseFov => _split ? 76f : 62f;

    public void Free()
    {
        Container?.QueueFree();
        if (Container == null) Camera.QueueFree();
        Hud.QueueFree();
        _reticle?.QueueFree();
    }

    public void Shake(float amount) => _shake = Mathf.Max(_shake, amount);

    /// <summary>Verfolgerkamera hinter dem Wagen, dreht weich mit; Dreher drehen die Kamera nicht mit.</summary>
    public void Sync(RaceSimulation sim, Vector3 offset, NVec2 aim, float delta, bool snap)
    {
        var me = sim.Racers[Car];
        float Ease(float rate) => snap ? 1f : 1f - Mathf.Exp(-rate * delta);
        _yaw = Mathf.LerpAngle(_yaw, me.Heading, Ease(5f));
        var fwd = new Vector3(-Mathf.Sin(_yaw), 0, -Mathf.Cos(_yaw));
        // Kamera folgt der Höhe (Hügel, Brücken, Sprünge) etwas gedämpft.
        _height = Mathf.Lerp(_height, me.Height, Ease(6f));
        var pos = new Vector3(me.Position.X, _height, me.Position.Y) + offset;
        float speedPull = Mathf.Clamp(me.Model.Speed / 30f, 0f, 1f);

        // Im Tunnel tiefer und näher. Zählt auch, solange nur die Kamera noch drin ist oder der Eingang gleich kommt.
        bool tunnel = !me.OnShortcut && (sim.Track.IsTunnel(sim.Track.Wrap(me.S - 13f)) || sim.Track.IsTunnel(me.S) || sim.Track.IsTunnel(sim.Track.Wrap(me.S + 5f)));
        _tunnel = Mathf.Lerp(_tunnel, tunnel ? 1f : 0f, Ease(7f));
        // Hebt sich hinter dem Wagen die Klappbrücke, schaut die Kamera darüber hinweg statt gegen die Klappe.
        bool leaf = false;
        foreach (var o in sim.Objects)
            if (o.Kind == TrackFeatureKind.Drawbridge && Mathf.Abs(o.Angle) > 0.15f && sim.Track.Delta(o.S, me.S) is > -12f and < 34f) leaf = true;
        _lift = Mathf.Lerp(_lift, leaf ? 1f : 0f, Ease(4f));

        float back = Mathf.Lerp(10f + 3f * speedPull, 7f, _tunnel);
        float up = Mathf.Lerp(5.6f + speedPull, 3.2f, _tunnel) + 9f * _lift;
        var want = pos - fwd * back + Vector3.Up * up;
        if (_tunnel > 0.3f)
        {
            // Zwischen den Wänden bleiben, auch wenn der Wagen quer steht.
            var at = new NVec2(want.X, want.Z);
            var pr = sim.Track.Project(at, sim.Track.HintAt(me.S));
            float room = sim.Track.HalfWidth - 1.2f;
            if (Mathf.Abs(pr.Lateral) > room) at = sim.Track.ToWorld(pr.S, Mathf.Clamp(pr.Lateral, -room, room));
            want = new Vector3(at.X, want.Y, at.Y);
        }
        // Nicht unter den Boden der Strecke (hinter einer Kuppe liegt die Fahrbahn höher als die Kamera).
        if (!me.OnShortcut)
            want.Y = Mathf.Max(want.Y, sim.Track.HeightAt(sim.Track.Project(new NVec2(want.X, want.Z), sim.Track.HintAt(me.S)).S) + 2.4f);
        Camera.Position = snap ? want : Camera.Position.Lerp(want, Ease(9f));
        _shake = Mathf.Max(0f, _shake - delta * 2f);
        var jitter = new Vector3((float)GD.RandRange(-1, 1), (float)GD.RandRange(-1, 1), 0) * _shake * 0.4f;
        Camera.LookAt(pos + fwd * 8f + Vector3.Up * 1.5f + jitter, Vector3.Up);
        Camera.Fov = Mathf.Lerp(Camera.Fov, BaseFov + (me.Model.IsTurbo ? 12f : 0f), Ease(6f));

        if (_reticle == null) return;
        var dir = aim.LengthSquared() > 1e-4f ? NVec2.Normalize(aim) : me.Forward;
        _reticle.Position = pos with { Y = me.Height + 1.2f } + new Vector3(dir.X, 0, dir.Y) * 16f;
        _reticle.Visible = !me.Finished;
    }
}
