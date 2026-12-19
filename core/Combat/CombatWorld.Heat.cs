using System;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Überhitzung des Softeis-Werfers mit aktivem Nachladen (Entscheidung nach Bot-Test 03.12.2026). Seit dem zweiten
/// ChatGPT-Gutachten (18.12.2026, Punkt 10: Schütze überladen) ist sie standardmäßig aus und kommt nur mit der
/// Kompromiss-Karte Überdruck-Ventil (<see cref="StatId.SoftServeOverheat"/>), die dafür mehr Feuerrate gibt:
/// Dauerfeuer heizt die Maschine auf. Wer rechtzeitig loslässt, kühlt sie ab. Wer sie überhitzt, muss warten,
/// kann aber im grünen Bereich einmal abdrücken: dann ist sie sofort kalt und trifft kurz härter.
/// Daneben gedrückt klemmt sie, und das Abkühlen dauert doppelt so lang.
/// </summary>
public sealed partial class CombatWorld
{
    /// <summary>Hitze pro Schuss: 28 Schüsse (~4 s Dauerfeuer) bis zur Überhitzung.</summary>
    public const float HeatPerShot = 1f / 28f;
    /// <summary>Abkühlen pro Sekunde ohne Feuer.</summary>
    public const float HeatCoolRate = 0.35f;
    /// <summary>Abkühlen pro Sekunde im überhitzten Zustand (2,5 s von voll bis kalt).</summary>
    public const float OverheatCoolRate = 0.4f;
    /// <summary>Grüner Bereich fürs aktive Nachladen (Hitze fällt von oben hindurch, ~0,5 s).</summary>
    public const float ReloadWindowHigh = 0.65f;
    public const float ReloadWindowLow = 0.45f;
    public const float PerfectReloadSeconds = 4f;
    public const float PerfectReloadDamage = 1.3f;

    private bool _fireWasDown, _reloadTried;

    /// <summary>
    /// Überhitzung immer an, auch ohne Karte (wie bis 18.12.2026). Nur für den Duo-Vergleich (<c>--mit-hitze</c>) und Tests.
    /// </summary>
    public bool HeatAlways { get; set; }

    /// <summary>
    /// Überhitzt der Werfer gerade bei Dauerfeuer? Nur mit dem Überdruck-Ventil oder <see cref="HeatAlways"/>;
    /// sonst bleibt er kalt und feuert ohne Pause (Gutachten 18.12.2026, Punkt 10).
    /// </summary>
    public bool HeatEnabled => HeatAlways || Stats[StatId.SoftServeOverheat] >= 0.5f;

    /// <summary>0 = kalt, 1 = überhitzt.</summary>
    public float Heat { get; private set; }
    public bool Overheated { get; private set; }
    /// <summary>Nachladen daneben gedrückt: klemmt bis kalt.</summary>
    public bool Jammed { get; private set; }
    /// <summary>Restzeit des Bonus nach perfektem Nachladen.</summary>
    public float HotStreak { get; private set; }
    public int PerfectReloads { get; private set; }
    public int FailedReloads { get; private set; }
    public int Overheats { get; private set; }

    /// <summary>Gerade im grünen Bereich (für Anzeige und Bots).</summary>
    public bool InReloadWindow => Overheated && !Jammed && !_reloadTried && Heat <= ReloadWindowHigh && Heat >= ReloadWindowLow;

    public void SetReplicaHeat(float heat, bool overheated, bool jammed, bool hotStreak)
    {
        Heat = heat;
        Overheated = overheated;
        Jammed = jammed;
        HotStreak = hotStreak ? 1f : 0f;
    }

    /// <summary>Vor dem Schuss: Abkühlen und aktives Nachladen. Liefert, ob der Werfer feuern darf.</summary>
    private bool UpdateHeat(bool fire, float dt)
    {
        bool edge = fire && !_fireWasDown;
        _fireWasDown = fire;
        if (HotStreak > 0f) HotStreak = Math.Max(0f, HotStreak - dt);
        float cooling = Stats[StatId.SoftServeCooling] * (CoolingFault ? CoolingFaultHeatFactor : 1f);

        if (Overheated)
        {
            if (edge && !_reloadTried && !Jammed)
            {
                _reloadTried = true;
                if (Heat <= ReloadWindowHigh && Heat >= ReloadWindowLow)
                {
                    // Perfekt: sofort kalt, kurz mehr Schaden.
                    Heat = 0f;
                    Overheated = false;
                    HotStreak = PerfectReloadSeconds;
                    PerfectReloads++;
                    _softCooldown = 0f;
                    _fireWasDown = false; // gedrückt halten schießt gleich weiter
                    return true;
                }
                Jammed = true;
                FailedReloads++;
            }
            Heat = Math.Max(0f, Heat - OverheatCoolRate * cooling * (Jammed ? 0.5f : 1f) * dt);
            if (Heat <= 0f)
            {
                Overheated = false;
                Jammed = false;
            }
            return false;
        }

        if (!fire) Heat = Math.Max(0f, Heat - HeatCoolRate * cooling * dt);
        return true;
    }

    /// <summary>Nach jedem Softeis-Schuss.</summary>
    private void AddShotHeat()
    {
        if (!HeatEnabled) return;
        Heat = Math.Min(1f, Heat + HeatPerShot);
        if (Heat < 1f) return;
        Overheated = true;
        _reloadTried = false;
        Overheats++;
    }
}
