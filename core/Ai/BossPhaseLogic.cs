using System;
using Chickensoft.LogicBlocks;

namespace ZweiAmSteuer.Core.Ai;

/// <summary>
/// Boss-Phasen als hierarchische Zustandsmaschine (Chickensoft LogicBlocks, MIT).
/// Beispiel für einen Boss mit Auftritt, zwei Kampfphasen und Niederlage:
/// Auftritt → Phase 1 → (Leben ≤ <see cref="BossPhaseSettings.RageBelowHp"/>) Phase 2 „Wut“ → Besiegt.
/// <para>Die Kampf-Logik schickt Eingaben (<see cref="BossPhaseState.Input"/>) und reagiert auf Ausgaben
/// (<see cref="BossPhaseState.Output"/>), etwa für Kamera, Funkspruch der Chefin oder neue Angriffsmuster.</para>
/// </summary>
public partial class BossPhaseLogic : LogicBlock
{
    public BossPhaseLogic(BossPhaseSettings settings)
    {
        Set(settings);
        Set(new BossPhaseState.Intro());
        Set(new BossPhaseState.PhaseOne());
        Set(new BossPhaseState.Enraged());
        Set(new BossPhaseState.Defeated());
    }
}

/// <summary>Einstellbare Werte, über das Blackboard der Logik für alle Zustände sichtbar.</summary>
public sealed record BossPhaseSettings(float IntroSeconds = 3f, float RageBelowHp = 0.5f);

/// <summary>Die Phasen. Welche Phase aktiv ist, steht in <c>logic.State</c>.</summary>
public abstract partial record BossPhaseState : LogicBlockState
{
    public static class Input
    {
        /// <summary>Zeit vergeht (aus dem Physik-Tick).</summary>
        public readonly record struct Tick(float Delta);
        /// <summary>Boss hat Schaden genommen; Restleben als Anteil 0..1.</summary>
        public readonly record struct Damaged(float HpFraction);
    }

    public static class Output
    {
        /// <summary>Neue Phase hat begonnen (Kamera, Funk, Musik).</summary>
        public readonly record struct PhaseStarted(string Phase);
        public readonly record struct BossDefeated;
    }

    /// <summary>Auftritt: unverwundbar, Kamera zeigt den Boss. Endet nach <see cref="BossPhaseSettings.IntroSeconds"/>.</summary>
    public record Intro : BossPhaseState, IGet<Input.Tick>
    {
        private float _elapsed;

        public Intro()
        {
            this.OnEnter(() =>
            {
                _elapsed = 0f;
                Output(new Output.PhaseStarted("Auftritt"));
            });
        }

        public Type On(in Input.Tick input)
        {
            _elapsed += input.Delta;
            return _elapsed >= Get<BossPhaseSettings>().IntroSeconds ? To<PhaseOne>() : ToSelf();
        }
    }

    /// <summary>Gemeinsame Oberphase für alles, worin der Boss Schaden nehmen kann.</summary>
    public abstract record Fighting : BossPhaseState, IGet<Input.Damaged>
    {
        public virtual Type On(in Input.Damaged input) =>
            input.HpFraction <= 0f ? To<Defeated>() : ToSelf();
    }

    public record PhaseOne : Fighting
    {
        public PhaseOne()
        {
            this.OnEnter(() => Output(new Output.PhaseStarted("Phase 1")));
        }

        public override Type On(in Input.Damaged input) =>
            input.HpFraction > 0f && input.HpFraction <= Get<BossPhaseSettings>().RageBelowHp
                ? To<Enraged>()
                : base.On(input);
    }

    /// <summary>Phase 2: schneller, neue Angriffe. Kommt aus Phase 1, nie zurück.</summary>
    public record Enraged : Fighting
    {
        public Enraged()
        {
            this.OnEnter(() => Output(new Output.PhaseStarted("Wut")));
        }
    }

    public record Defeated : BossPhaseState
    {
        public Defeated()
        {
            this.OnEnter(() => Output(new Output.BossDefeated()));
        }
    }
}
