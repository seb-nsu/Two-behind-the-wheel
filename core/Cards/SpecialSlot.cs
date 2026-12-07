using System;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Cards;

/// <summary>
/// Spezial-Slot für Chaotische Sonderkarten (GDD 7.3): eine Karte, die zündet, wenn <b>beide</b> fast gleichzeitig
/// die Hupe drücken (Solo: einmal). Rechnet auch die laufende Wirkung (Unverwundbarkeit, Overdrive, Fresskoma).
/// </summary>
public sealed class SpecialSlot
{
    /// <summary>So nah müssen die beiden Hupen-Drücke beieinander liegen.</summary>
    public const float PressWindow = 0.35f;
    public const float GrenadeInvulnerable = 3f;
    public const float GrenadeRadius = 32f;
    public const float SugarRushDuration = 10f;
    public const float FoodComaDuration = 3f;
    public const float FoodComaHealPerSecond = 0.08f;
    public const float GhostTowDuration = 5f;
    public const float GhostTowRepair = 0.4f;
    public const float TaxStrikeDamage = 600f;
    public const float TaxStrikeRange = 60f;
    public const float PitCrewRepair = 0.5f;
    public const float PitCrewInvulnerable = 2f;
    private const string Source = "special";

    private readonly float[] _pressAge = { float.MaxValue, float.MaxValue };

    /// <summary>Karten-Index im Slot, -1 = leer.</summary>
    public int CardIndex { get; set; } = -1;
    public SpecialEffect Loaded { get; set; }
    public SpecialEffect Running { get; private set; }
    public float RunningTimeLeft { get; private set; }
    public bool FoodComa { get; private set; }
    /// <summary>Ein Spieler hat gedrückt, der Partner ist dran (für die Anzeige).</summary>
    public bool WaitingForPartner => CardIndex >= 0 && Math.Min(_pressAge[0], _pressAge[1]) <= PressWindow;

    public event Action<SpecialEffect>? Fired;

    public void Load(int cardIndex, SpecialEffect effect)
    {
        CardIndex = cardIndex;
        Loaded = effect;
    }

    /// <summary>Hupe gedrückt (Kante). Zündet, wenn der Partner innerhalb des Fensters auch gedrückt hat.</summary>
    public bool Press(int player, bool solo, RunStats stats, CombatWorld combat, System.Numerics.Vector2 vehiclePos)
    {
        if (CardIndex < 0 || Loaded == SpecialEffect.GhostTow) return false; // Abschleppwagen zündet von selbst
        _pressAge[player] = 0f;
        bool both = solo || (_pressAge[0] <= PressWindow && _pressAge[1] <= PressWindow);
        if (!both) return false;
        Fire(stats, combat, vehiclePos);
        return true;
    }

    private void Fire(RunStats stats, CombatWorld combat, System.Numerics.Vector2 vehiclePos)
    {
        var effect = Loaded;
        CardIndex = -1;
        Loaded = SpecialEffect.None;
        _pressAge[0] = _pressAge[1] = float.MaxValue;
        EndRunning(stats);
        switch (effect)
        {
            case SpecialEffect.HolyGrenade:
                Running = effect;
                RunningTimeLeft = GrenadeInvulnerable;
                combat.InvulnerableTime = Math.Max(combat.InvulnerableTime, GrenadeInvulnerable);
                combat.ConvertEnemiesToXp(vehiclePos, GrenadeRadius);
                break;
            case SpecialEffect.SugarRush:
                Running = effect;
                RunningTimeLeft = SugarRushDuration;
                stats.Add(StatId.FuelConsumption, new StatModifier(StatModifierKind.PercentMultiplicative, -1f, Source));
                stats.Add(StatId.SoftServeFireRate, new StatModifier(StatModifierKind.PercentAdditive, 0.8f, Source));
                stats.Add(StatId.SprinkleFireRate, new StatModifier(StatModifierKind.PercentAdditive, 0.8f, Source));
                stats.Add(StatId.MoveSpeed, new StatModifier(StatModifierKind.PercentMultiplicative, 1f, Source));
                break;
            case SpecialEffect.GhostTow:
                Running = effect;
                RunningTimeLeft = GhostTowDuration;
                combat.Resources.Repair(GhostTowRepair);
                combat.InvulnerableTime = Math.Max(combat.InvulnerableTime, GhostTowDuration);
                stats.Add(StatId.MoveSpeed, new StatModifier(StatModifierKind.PercentMultiplicative, 1f, Source));
                break;
            case SpecialEffect.TaxStrike:
                combat.TaxStrike(vehiclePos, TaxStrikeRange, TaxStrikeDamage);
                break;
            case SpecialEffect.PitCrew:
                combat.Resources.Repair(PitCrewRepair);
                combat.InvulnerableTime = Math.Max(combat.InvulnerableTime, PitCrewInvulnerable);
                break;
        }
        Fired?.Invoke(effect);
    }

    public void Tick(float dt, RunStats stats, CombatWorld combat, System.Numerics.Vector2 vehiclePos = default)
    {
        // Geister-Abschleppwagen: verhindert einmalig das Wrack.
        if (Loaded == SpecialEffect.GhostTow && combat.Resources.IsWrecked) Fire(stats, combat, vehiclePos);
        for (int p = 0; p < 2; p++) if (_pressAge[p] < float.MaxValue) _pressAge[p] += dt;
        if (Running == SpecialEffect.None) return;
        RunningTimeLeft -= dt;
        if (FoodComa) combat.Resources.Repair(FoodComaHealPerSecond * dt);
        if (RunningTimeLeft > 0f) return;

        if (Running == SpecialEffect.SugarRush && !FoodComa)
        {
            // Danach 3 s „Fresskoma“: langsames Rollen, heilende Donuts.
            stats.RemoveSource(Source);
            stats.Add(StatId.MoveSpeed, new StatModifier(StatModifierKind.PercentMultiplicative, -0.6f, Source));
            FoodComa = true;
            RunningTimeLeft = FoodComaDuration;
            return;
        }
        EndRunning(stats);
    }

    private void EndRunning(RunStats stats)
    {
        stats.RemoveSource(Source);
        Running = SpecialEffect.None;
        RunningTimeLeft = 0f;
        FoodComa = false;
    }

    public void Write(Net.ByteWriter w)
    {
        w.Byte((byte)(CardIndex + 1));
        w.Byte((byte)Loaded);
        w.Byte((byte)((byte)Running | (FoodComa ? 0x80 : 0) | (WaitingForPartner ? 0x40 : 0)));
        w.Half(RunningTimeLeft);
    }

    /// <summary>Gast: nur Anzeige-Zustand übernehmen.</summary>
    public void Read(ref Net.ByteReader r)
    {
        CardIndex = r.Byte() - 1;
        Loaded = (SpecialEffect)r.Byte();
        byte b = r.Byte();
        Running = (SpecialEffect)(b & 0x3F);
        FoodComa = (b & 0x80) != 0;
        RemoteWaiting = (b & 0x40) != 0;
        RunningTimeLeft = r.Half();
    }

    /// <summary>Gast: Partner hat schon gehupt (vom Host gemeldet).</summary>
    public bool RemoteWaiting { get; private set; }
}
