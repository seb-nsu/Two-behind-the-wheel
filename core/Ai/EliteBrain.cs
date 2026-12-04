using System.Numerics;
using GroveGames.BehaviourTree;
using GroveGames.BehaviourTree.Collections;
using GroveGames.BehaviourTree.Nodes;
using GroveGames.BehaviourTree.Nodes.Composites;
using GroveGames.BehaviourTree.Nodes.Decorators;

namespace ZweiAmSteuer.Core.Ai;

/// <summary>Was ein Gegner in diesem Tick tun will. Die Bewegung selbst rechnet weiter der Kampf-Code.</summary>
public enum EnemyIntent : byte { Idle, Chase, Attack, Flee }

/// <summary>Blackboard-Schlüssel für Gegner-Gehirne (GroveGames.BehaviourTree).</summary>
public static class EnemyKeys
{
    public static readonly BlackboardKey<Vector2> Self = new("self");
    public static readonly BlackboardKey<Vector2> Vehicle = new("vehicle");
    public static readonly BlackboardKey<float> HpFraction = new("hp_fraction");
    public static readonly BlackboardKey<EnemyIntent> Intent = new("intent");
}

/// <summary>
/// Beispiel-Gehirn für Elite- und Sondergegner als Behavior Tree (GroveGames.BehaviourTree, MIT).
/// Für die 400 Mob-Gegner im <see cref="Combat.EnemyField"/> bleibt die einfache Struct-Logik, ein Baum je Gegner wäre dort zu teuer.
/// <para>Aufbau (Selector, von oben nach unten, erster Treffer gewinnt):
/// 1. wenig Leben → fliehen, 2. in Reichweite → angreifen (mit Abklingzeit), 3. in Sichtweite → verfolgen, 4. sonst warten.</para>
/// <para>Alle Blätter liefern sofort Erfolg. So wird der Baum jeden Tick von oben neu bewertet und reagiert ohne Verzögerung.</para>
/// </summary>
public sealed class EliteBrain : BehaviourTree
{
    public float FleeBelowHp { get; init; } = 0.25f;
    public float AttackRange { get; init; } = 2.5f;
    public float SightRange { get; init; } = 30f;
    public float AttackCooldown { get; init; } = 1.2f;

    private readonly IBlackboard _board;

    public EliteBrain(Blackboard board) : base(new BehaviourRoot(board))
    {
        _board = board;
    }

    public static EliteBrain Create()
    {
        var brain = new EliteBrain(new Blackboard());
        brain.SetupTree();
        brain.Enable();
        return brain;
    }

    public override void SetupTree()
    {
        var choose = Root.Selector("Wählen");
        choose.Conditional(() => Get(EnemyKeys.HpFraction) < FleeBelowHp, "Wenig Leben?").Attach(new SetIntent(EnemyIntent.Flee));
        choose.Conditional(() => Distance() <= AttackRange, "In Reichweite?").Cooldown(AttackCooldown).Attach(new SetIntent(EnemyIntent.Attack));
        choose.Conditional(() => Distance() <= SightRange, "In Sicht?").Attach(new SetIntent(EnemyIntent.Chase));
        choose.Attach(new SetIntent(EnemyIntent.Idle));
    }

    /// <summary>Einen Tick denken. Liefert die Absicht für diesen Tick.</summary>
    public EnemyIntent Think(Vector2 self, Vector2 vehicle, float hpFraction, float deltaTime)
    {
        _board.SetValue(EnemyKeys.Self, self);
        _board.SetValue(EnemyKeys.Vehicle, vehicle);
        _board.SetValue(EnemyKeys.HpFraction, hpFraction);
        Tick(deltaTime);
        return Get(EnemyKeys.Intent);
    }

    private float Distance() => Vector2.Distance(Get(EnemyKeys.Self), Get(EnemyKeys.Vehicle));

    private T Get<T>(BlackboardKey<T> key) => _board.TryGetValue(key, out var v) ? v : default!;

    private sealed class SetIntent(EnemyIntent intent) : BehaviourNode(intent.ToString())
    {
        public override NodeState Evaluate(float deltaTime)
        {
            Blackboard.SetValue(EnemyKeys.Intent, intent);
            return _nodeState = NodeState.Success;
        }
    }
}
