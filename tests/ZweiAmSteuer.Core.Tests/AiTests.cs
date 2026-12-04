using System.Collections.Generic;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Ai;

namespace ZweiAmSteuer.Core.Tests;

public class EliteBrainTests
{
    private const float Dt = 1f / 60f;

    [Fact]
    public void WeitWegWartet_InSichtVerfolgt()
    {
        var brain = EliteBrain.Create();
        Assert.Equal(EnemyIntent.Idle, brain.Think(new Vector2(0, 0), new Vector2(100, 0), 1f, Dt));
        Assert.Equal(EnemyIntent.Chase, brain.Think(new Vector2(0, 0), new Vector2(10, 0), 1f, Dt));
    }

    [Fact]
    public void InReichweiteGreiftAn_DannAbklingzeit()
    {
        var brain = EliteBrain.Create();
        Assert.Equal(EnemyIntent.Attack, brain.Think(Vector2.Zero, new Vector2(1, 0), 1f, Dt));
        // Während der Abklingzeit fällt der Baum auf „verfolgen“ zurück
        Assert.Equal(EnemyIntent.Chase, brain.Think(Vector2.Zero, new Vector2(1, 0), 1f, Dt));
        // 1,2 s später darf er wieder zuschlagen
        EnemyIntent last = EnemyIntent.Idle;
        for (int i = 0; i < 80 && last != EnemyIntent.Attack; i++)
            last = brain.Think(Vector2.Zero, new Vector2(1, 0), 1f, Dt);
        Assert.Equal(EnemyIntent.Attack, last);
    }

    [Fact]
    public void WenigLebenFliehtSofort_AuchMittenImKampf()
    {
        var brain = EliteBrain.Create();
        brain.Think(Vector2.Zero, new Vector2(1, 0), 1f, Dt);
        Assert.Equal(EnemyIntent.Flee, brain.Think(Vector2.Zero, new Vector2(1, 0), 0.1f, Dt));
    }
}

public class BossPhaseLogicTests
{
    private static (BossPhaseLogic logic, List<string> phases, List<bool> defeated) Start()
    {
        var logic = new BossPhaseLogic(new BossPhaseSettings(IntroSeconds: 1f, RageBelowHp: 0.5f));
        var phases = new List<string>();
        var defeated = new List<bool>();
        var binding = logic.Bind();
        binding
            .OnOutput((in BossPhaseState.Output.PhaseStarted o) => phases.Add(o.Phase))
            .OnOutput((in BossPhaseState.Output.BossDefeated _) => defeated.Add(true));
        logic.Start<BossPhaseState.Intro>();
        return (logic, phases, defeated);
    }

    [Fact]
    public void AuftrittEndetNachZeit()
    {
        var (logic, phases, _) = Start();
        logic.Input(new BossPhaseState.Input.Tick(0.6f));
        Assert.IsType<BossPhaseState.Intro>(logic.State);
        logic.Input(new BossPhaseState.Input.Tick(0.6f));
        Assert.IsType<BossPhaseState.PhaseOne>(logic.State);
        Assert.Equal(new[] { "Auftritt", "Phase 1" }, phases);
    }

    [Fact]
    public void ImAuftrittUnverwundbar()
    {
        var (logic, _, defeated) = Start();
        logic.Input(new BossPhaseState.Input.Damaged(0f));
        Assert.IsType<BossPhaseState.Intro>(logic.State);
        Assert.Empty(defeated);
    }

    [Fact]
    public void HalbesLebenWut_DannBesiegt()
    {
        var (logic, phases, defeated) = Start();
        logic.Input(new BossPhaseState.Input.Tick(2f));
        logic.Input(new BossPhaseState.Input.Damaged(0.8f));
        Assert.IsType<BossPhaseState.PhaseOne>(logic.State);
        logic.Input(new BossPhaseState.Input.Damaged(0.4f));
        Assert.IsType<BossPhaseState.Enraged>(logic.State);
        logic.Input(new BossPhaseState.Input.Damaged(0.3f));
        Assert.IsType<BossPhaseState.Enraged>(logic.State);
        logic.Input(new BossPhaseState.Input.Damaged(0f));
        Assert.IsType<BossPhaseState.Defeated>(logic.State);
        Assert.Equal(new[] { "Auftritt", "Phase 1", "Wut" }, phases);
        Assert.Single(defeated);
    }

    [Fact]
    public void EinTrefferVonVollAufNullBesiegtDirekt()
    {
        var (logic, _, defeated) = Start();
        logic.Input(new BossPhaseState.Input.Tick(2f));
        logic.Input(new BossPhaseState.Input.Damaged(0f));
        Assert.IsType<BossPhaseState.Defeated>(logic.State);
        Assert.Single(defeated);
    }
}
