using Godot;
using ZweiAmSteuer.Core.World;

namespace ZweiAmSteuer.World;

/// <summary>Was ein Prop beim Zerbrechen im Kampf auslöst (Strandpromenade, Campingplatz, Kleingarten, GDD 10.2).</summary>
public enum PropKind
{
    Plain,
    /// <summary>Fliegt gerammt als Speer weiter.</summary>
    Umbrella,
    /// <summary>Hinterlässt eine Rutschspur.</summary>
    Sunscreen,
    /// <summary>Trinkgeld-Truhe mit Eiswürfeln.</summary>
    Sandcastle,
    /// <summary>Propangas-Flasche (Campingplatz): explodiert und zündet Flaschen in der Nähe (Kettenreaktion).</summary>
    Propane,
    /// <summary>Dixi-Klo (Campingplatz): umgefahren bleibt eine Stinkwolke, die Gegner betäubt.</summary>
    Toilet,
    /// <summary>Kühlbox (Strand): mit dem Haken geworfen friert sie Gegner ein.</summary>
    Cooler,
    /// <summary>Wasserball (Strand): mit dem Haken geworfen stößt er Gegner weg und betäubt kurz.</summary>
    BeachBall,
    /// <summary>Schwimmmeister-Hütte (Strand): schwer, Greifhaken-Anker, Deko-Landmarke.</summary>
    LifeguardHut,
    /// <summary>Gartenzwerg-Statue (Kleingarten): zerspringt beim Überfahren in Splitter, die Gegner rundum treffen.</summary>
    GnomeStatue,
    /// <summary>Düngersack (Kleingarten): platzt zur ätzenden Wolke, die Panzer schmilzt; auch werfbar.</summary>
    Fertilizer,
    /// <summary>Rasensprenger (Kleingarten): umgefahren sprüht er eine Fontäne, die Möwen vom Himmel holt.</summary>
    Sprinkler,
    /// <summary>Hydrant (Kleingarten, mittel): im Drift oder Turbo umgefahren gibt es eine große Fontäne.</summary>
    Hydrant,
    /// <summary>Fischfass (Hafen): platzt zum Köder, der Möwen auf den Boden lockt; auch werfbar.</summary>
    FishBarrel,
    /// <summary>Container vom Ladekran (Hafen): nur zum Werfen, schwerer Aufschlag gegen Bosse.</summary>
    Container,
    /// <summary>Magma-Fass (Vulkan-Freizeitpark): drüberfahren macht die Stoßstange 8 s zum Feuer-Rammbock.</summary>
    MagmaBarrel,
    /// <summary>Riesen-Maskottchen-Piñata (Vulkan-Freizeitpark, mittel): gibt garantiert eine Chaotische Sonderkarte.</summary>
    Pinata,
}

/// <summary>
/// Greybox-Prop mit Kollisionsstufe (GDD 5.4). Leicht und mittel zerbrechen in Trümmer,
/// schwer bleibt stehen (Poller, Felsen) und ist Greifhaken-Anker (Gruppe <see cref="AnchorGroup"/>).
/// </summary>
public partial class BreakableProp : StaticBody3D
{
    public const string Group = "props";
    public const string AnchorGroup = "greifhaken_anker";
    /// <summary>Kann vom Greifhaken gepackt und geschleudert werden.</summary>
    public const string HookableGroup = "greifhaken_wurf";

    /// <summary>Ein explosives Prop ist zerbrochen (Rammen, Druckwelle). Der Kampf macht daraus Flächenschaden.</summary>
    public static event System.Action<Vector3>? Exploded;
    /// <summary>Ein Strand-Prop mit Wirkung ist zerbrochen (Art, Position, Stoß des Verursachers).</summary>
    public static event System.Action<PropKind, Vector3, Vector3>? Broke;
    /// <summary>Prop ist weg (zerbrochen oder vom Haken gepackt). Der Netz-Host meldet das dem Gast.</summary>
    public static event System.Action<BreakableProp>? Removed;

    /// <summary>Feste Nummer aus dem Arena-Aufbau (gleich auf Host und Gast, gleicher Seed).</summary>
    public int PropId { get; set; } = -1;
    private const int MaxDebris = 80; // GDD 15.1: max. 80 dynamische Props

    private static int s_activeDebris;

    [Export] public CollisionTier Tier { get; set; } = CollisionTier.Light;
    [Export] public Color Color { get; set; } = Colors.White;
    [Export] public Vector3 Size { get; set; } = Vector3.One;
    [Export] public bool Explosive { get; set; }
    [Export] public PropKind Kind { get; set; }

    public bool IsBroken { get; private set; }
    /// <summary>Gast: Fass nur optisch zerlegen, die Explosion rechnet der Host.</summary>
    public bool SuppressExplosion { get; set; }

    public static BreakableProp Create(CollisionTier tier, Vector3 size, Color color, bool cylinder = false, bool explosive = false, PropKind kind = PropKind.Plain)
    {
        var prop = new BreakableProp { Tier = tier, Size = size, Color = color, Explosive = explosive, Kind = kind, Name = explosive ? "Fass" : kind != PropKind.Plain ? kind.ToString() : $"{tier}Prop" };
        prop.CollisionLayer = tier switch
        {
            CollisionTier.Light => PhysicsLayers.PropLight,
            CollisionTier.Medium => PhysicsLayers.PropMedium,
            _ => PhysicsLayers.PropHeavy,
        };
        prop.CollisionMask = 0;
        var center = new Vector3(0, size.Y / 2f, 0);
        if (cylinder)
        {
            prop.AddChild(Greybox.Cylinder(size.X / 2f, size.Y, color, center));
            prop.AddChild(Greybox.CylinderShape(size.X / 2f, size.Y, center));
        }
        else
        {
            prop.AddChild(Greybox.Box(size, color, center));
            prop.AddChild(Greybox.BoxShape(size, center));
        }
        return prop;
    }

    public override void _Ready()
    {
        AddToGroup(Group);
        if (Tier == CollisionTier.Heavy) AddToGroup(AnchorGroup);
        if (Throwable) AddToGroup(HookableGroup);
    }

    /// <summary>Kann vom Greifhaken gepackt und geworfen werden (Fässer, Gasflaschen, Sonnencreme, Kühlbox, Wasserball).</summary>
    public bool Throwable => Tier == CollisionTier.Light && (Explosive || Kind is PropKind.Sunscreen or PropKind.Cooler or PropKind.BeachBall or PropKind.Propane or PropKind.Fertilizer or PropKind.FishBarrel or PropKind.Container);

    /// <summary>Was beim Aufprall eines Wurfs passiert.</summary>
    public ZweiAmSteuer.Core.Combat.ThrowableKind ThrowKind => Kind switch
    {
        PropKind.Propane => ZweiAmSteuer.Core.Combat.ThrowableKind.Propane,
        PropKind.Sunscreen => ZweiAmSteuer.Core.Combat.ThrowableKind.Sunscreen,
        PropKind.Cooler => ZweiAmSteuer.Core.Combat.ThrowableKind.Cooler,
        PropKind.BeachBall => ZweiAmSteuer.Core.Combat.ThrowableKind.BeachBall,
        PropKind.Fertilizer => ZweiAmSteuer.Core.Combat.ThrowableKind.Fertilizer,
        PropKind.FishBarrel => ZweiAmSteuer.Core.Combat.ThrowableKind.FishBait,
        PropKind.Container => ZweiAmSteuer.Core.Combat.ThrowableKind.Container,
        _ => ZweiAmSteuer.Core.Combat.ThrowableKind.Barrel,
    };

    /// <summary>Zerlegt das Prop. <paramref name="push"/> ist die Geschwindigkeit des Verursachers.</summary>
    public void Break(Vector3 push)
    {
        if (IsBroken || Tier == CollisionTier.Heavy) return;
        IsBroken = true;
        SpawnDebris(push);
        if (Explosive && !SuppressExplosion) Exploded?.Invoke(GlobalPosition);
        if (Kind != PropKind.Plain && !SuppressExplosion) Broke?.Invoke(Kind, GlobalPosition, push);
        Removed?.Invoke(this);
        QueueFree();
    }

    /// <summary>Vom Greifhaken gepackt: verschwindet ohne Explosion, der Haken übernimmt die Darstellung.</summary>
    public void TakeByHook()
    {
        if (IsBroken) return;
        IsBroken = true;
        Removed?.Invoke(this);
        QueueFree();
    }

    private void SpawnDebris(Vector3 push)
    {
        var parent = GetParent();
        if (parent == null) return;
        int pieces = Tier == CollisionTier.Medium ? 5 : 3;
        var rng = new RandomNumberGenerator { Seed = (ulong)GetInstanceId() };
        var pieceSize = Size / 2.2f;
        for (int i = 0; i < pieces && s_activeDebris < MaxDebris; i++)
        {
            var body = new RigidBody3D
            {
                CollisionLayer = PhysicsLayers.Debris,
                CollisionMask = PhysicsLayers.World,
                Mass = 0.5f,
            };
            body.AddChild(Greybox.Box(pieceSize, Color));
            body.AddChild(Greybox.BoxShape(pieceSize));
            parent.AddChild(body);
            body.GlobalPosition = GlobalPosition + new Vector3(rng.RandfRange(-0.5f, 0.5f), Size.Y * 0.5f + 0.2f * i, rng.RandfRange(-0.5f, 0.5f));
            var dir = push * 0.6f + new Vector3(rng.RandfRange(-4f, 4f), rng.RandfRange(4f, 9f), rng.RandfRange(-4f, 4f));
            body.LinearVelocity = dir;
            body.AngularVelocity = new Vector3(rng.RandfRange(-8f, 8f), rng.RandfRange(-8f, 8f), rng.RandfRange(-8f, 8f));
            s_activeDebris++;
            var timer = body.GetTree().CreateTimer(2.5);
            timer.Timeout += () =>
            {
                s_activeDebris--;
                if (GodotObject.IsInstanceValid(body)) body.QueueFree();
            };
        }
    }
}

public static class BreakablePropExtensions
{
    /// <summary>Zusätzliches Deko-Mesh anhängen (Deckel, Lampe …) und das Prop zurückgeben.</summary>
    public static BreakableProp With(this BreakableProp prop, Node3D child)
    {
        prop.AddChild(child);
        return prop;
    }
}
