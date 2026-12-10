using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Feuerwehr-Oldtimer (08.12.2026, GDD 4.2, 4.3, 9). Der Schütze steht am Wasserwerfer auf dem Dach:
/// <list type="bullet">
/// <item><b>Wasserwerfer</b> statt Softeis: schadet wenig (<see cref="Vehicle.Vehicles.FireShotDamage"/>), schiebt Gegner
/// dafür weit weg (<see cref="WaterPush"/>). Stärke und Schub hängen am Wasserdruck.</item>
/// <item><b>Wasserdruck pumpen</b> (Sortentaste): jeder Strahl kostet Druck. Ein Pumpstoß im Takt (Abstand zum letzten
/// zwischen <see cref="PumpBeatMin"/> und <see cref="PumpBeatMax"/>) bringt viel, hektisches oder verschlepptes Pumpen
/// wenig. Ohne Druck spritzt nur ein Rinnsal (<see cref="WaterMinJet"/>).</item>
/// <item><b>Brennende Gartenlauben</b> statt Eiskunden: Der Strahl löscht sie. Solange eine brennt, springt alle
/// <see cref="FireGnomeInterval"/> s ein Feuer-Zwerg (Böller-Zwerg) heraus; brennt sie ab, zählt das wie ein verpasster Kunde.</item>
/// <item><b>Löschschaum-Flut</b> (Sonderwaffe): breiter Kegel in Zielrichtung, schiebt alles weg, lässt es lange
/// ausrutschen, löscht Lauben im Kegel und füllt den Druck auf.</item>
/// </list>
/// </summary>
public sealed partial class CombatWorld
{
    /// <summary>Druck je Strahl (Wasserwerfer feuert alle 0,15 s: voller Druck reicht für knapp 6 s Dauerfeuer).</summary>
    public const float WaterPerShot = 0.025f;
    public const float WaterMinJet = 0.35f;
    /// <summary>Rückstoß des Strahls bei vollem Druck (Softeis: 2).</summary>
    public const float WaterPush = 7f;
    public const float PumpBeatMin = 0.3f;
    public const float PumpBeatMax = 0.8f;
    public const float PumpInBeat = 0.14f;
    public const float PumpOffBeat = 0.05f;
    /// <summary>Solo: die Automatik pumpt gleichmäßig, aber nur halb so ergiebig wie ein Mensch im Takt.</summary>
    public const float AutoPumpInterval = 0.6f;
    public const float AutoPumpAmount = 0.07f;
    public const float AutoPumpUntil = 0.75f;

    /// <summary>Gartenlauben brennen länger, als Kunden warten.</summary>
    public const float FirePatience = 40f;
    public const float FireGnomeInterval = 7f;
    /// <summary>
    /// Solo (automatische Sorte): Feuer-Zwerge springen nur halb so oft heraus. Allein löscht man im Bot-Test halb so viele
    /// Lauben, und die übrigen Feuer-Zwerge machten den Solo-Feuerwehrwagen zum schwächsten Wagen (Ausgleich 10.12.2026).
    /// </summary>
    public const float SoloFireGnomeInterval = 14f;

    /// <summary>Abstand der Feuer-Zwerge aus einer brennenden Laube (solo länger, siehe <see cref="SoloFireGnomeInterval"/>).</summary>
    public float GnomeInterval => AutoFlavor ? SoloFireGnomeInterval : FireGnomeInterval;
    /// <summary>Löschfortschritt je Treffer bei vollem Druck (etwa 12 Treffer = knapp 2 s Strahl).</summary>
    public const float DousePerHit = 0.085f;
    /// <summary>Zusätzliche Ladung je gelöschter Laube (zur allgemeinen <see cref="SpecialChargePerOrder"/>).</summary>
    public const float FoamChargePerFire = 0.2f;

    public const float FoamRange = 15f;
    public const float FoamHalfAngle = 0.6f;
    public const float FoamDamage = 20f;
    public const float FoamPush = 16f;
    public const float FoamSlipSeconds = 4f;

    /// <summary>Wasserdruck 0..1.</summary>
    public float WaterPressure { get; private set; } = 1f;
    /// <summary>Der letzte Pumpstoß war im Takt (HUD).</summary>
    public bool LastPumpInBeat { get; private set; }
    public int Pumps { get; private set; }
    public int PumpsInBeat { get; private set; }
    public int FiresOut { get; private set; }
    public int FireGnomes { get; private set; }
    public int FoamShots { get; private set; }
    public bool FoamReady => VehicleSpecial == VehicleSpecialWeapon.Foam && SpecialCharge >= 1f;
    /// <summary>Schaum dieses Ticks für die Optik: Start, Richtung (Aufrufer leert).</summary>
    public List<(Vector2 From, Vector2 Dir)> FoamLaunches { get; } = new(2);

    private float _sinceLastPump = 99f;
    private float _autoPump;
    /// <summary>Löschfortschritt je Laube (nach Kunden-Id) und Zeit bis zum nächsten Feuer-Zwerg.</summary>
    private readonly Dictionary<byte, (float Doused, float Gnome)> _fires = new();

    /// <summary>Gast: Druck vom Host.</summary>
    public void SetReplicaPressure(float pressure) => WaterPressure = pressure;

    /// <summary>Löschfortschritt einer Laube (Kunden-Id), 0..1. Host und lokal.</summary>
    public float DousedOf(byte id) => _fires.TryGetValue(id, out var f) ? f.Doused : 0f;

    /// <summary>Für Tests: Druck setzen.</summary>
    public void SetWaterPressure(float p) => WaterPressure = Math.Clamp(p, 0f, 1f);

    /// <summary>Ein Strahl verbraucht Druck. Zurück kommt die Stärke des Strahls (Rinnsal bis voll).</summary>
    private float TakeWaterPressure()
    {
        float jet = WaterMinJet + (1f - WaterMinJet) * WaterPressure;
        WaterPressure = MathF.Max(0f, WaterPressure - WaterPerShot);
        return jet;
    }

    /// <summary>Pumpstoß des Schützen. Im Takt bringt er fast dreimal so viel.</summary>
    public void Pump()
    {
        if (!IsFireEngine) return;
        bool beat = _sinceLastPump >= PumpBeatMin && _sinceLastPump <= PumpBeatMax;
        WaterPressure = MathF.Min(1f, WaterPressure + (beat ? PumpInBeat : PumpOffBeat));
        LastPumpInBeat = beat;
        _sinceLastPump = 0f;
        Pumps++;
        if (beat) PumpsInBeat++;
    }

    private void AutoPump(float dt)
    {
        _autoPump -= dt;
        if (_autoPump > 0f || WaterPressure >= AutoPumpUntil) return;
        _autoPump = AutoPumpInterval;
        WaterPressure = MathF.Min(1f, WaterPressure + AutoPumpAmount);
    }

    /// <summary>Feuer brennen, Feuer-Zwerge springen heraus; Takt der Pumpe läuft.</summary>
    private void TickFires(float dt)
    {
        if (!IsFireEngine) return;
        _sinceLastPump += dt;
        for (int i = 0; i < Customers.Count; i++)
        {
            ref var c = ref Customers[i];
            if (c.State != CustomerState.Waiting) { _fires.Remove(c.Id); continue; }
            if (!_fires.TryGetValue(c.Id, out var f)) f = (0f, GnomeInterval * 0.5f);
            f.Gnome -= dt;
            if (f.Gnome <= 0f && SpawningEnabled)
            {
                f.Gnome = GnomeInterval;
                float a = Rng.Range(0f, MathF.Tau);
                if (Enemies.Spawn(c.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 2.5f, EnemyArchetype.Kamikaze))
                {
                    FireGnomes++;
                    Blasts.Add(new BlastEvent(c.Pos, 2.2f, BlastKind.Fire));
                }
            }
            _fires[c.Id] = f;
        }
    }

    /// <summary>Wasser trifft eine brennende Laube; bei vollem Löschfortschritt ist sie aus.</summary>
    private void Douse(int i, float strength)
    {
        ref var c = ref Customers[i];
        if (c.State != CustomerState.Waiting) return;
        (float Doused, float Gnome) f = _fires.TryGetValue(c.Id, out var old) ? old : (0f, GnomeInterval * 0.5f);
        f.Doused += DousePerHit * Math.Clamp(strength, WaterMinJet, 1f);
        if (f.Doused < 1f) { _fires[c.Id] = f; return; }
        Extinguish(i);
    }

    private void Extinguish(int i)
    {
        ref var c = ref Customers[i];
        _fires.Remove(c.Id);
        FiresOut++;
        Blasts.Add(new BlastEvent(c.Pos, 2.5f, BlastKind.Extinguish));
        Serve(i, c.Wants);
        AddSpecialCharge(FoamChargePerFire);
    }

    /// <summary>Sondertaste: Löschschaum-Flut im Kegel (im Schussfeld auf den Zielpunkt, sonst nach vorn).</summary>
    private bool TryFireFoam(in VehicleSnapshot v, Vector2 aim)
    {
        if (!FoamReady) return false;
        Vector2 dir = aim - v.Pos;
        if (dir.LengthSquared() < 0.01f || !Arc.Allows(FiringArc.Wrap(MathF.Atan2(-dir.X, -dir.Y) - v.Heading))) dir = v.Forward;
        else dir = Vector2.Normalize(dir);
        Foam(v.Pos, dir);
        FoamLaunches.Add((v.Pos, dir));
        SpecialCharge = 0f;
        WaterPressure = 1f;
        FoamShots++;
        return true;
    }

    /// <summary>Schaumkegel: schiebt weg, lässt ausrutschen, löscht Lauben. Gibt die Anzahl getroffener Gegner zurück.</summary>
    public int Foam(Vector2 from, Vector2 dir)
    {
        float cos = MathF.Cos(FoamHalfAngle);
        Enemies.QueryRadius(from + dir * (FoamRange * 0.5f), FoamRange * 0.5f + 4f, _query);
        int n = 0;
        foreach (int i in _query)
        {
            ref var e = ref Enemies[i];
            if (e.Hp <= 0f || e.Hidden) continue;
            Vector2 d = e.Pos - from;
            float len = d.Length();
            if (len > FoamRange + e.Radius || (len > 1.5f && Vector2.Dot(d / len, dir) < cos)) continue;
            Enemies.DamageFrom(i, FoamDamage, DamageSource.Foam, from);
            if (!e.Immune(EnemyImmunity.Knockback)) e.Knock += (len > 0.1f ? d / len : dir) * FoamPush * (1f - 0.5f * len / FoamRange);
            if (!e.Immune(EnemyImmunity.Slow)) e.SlowTimer = MathF.Max(e.SlowTimer, FoamSlipSeconds);
            n++;
        }
        for (int i = Customers.Count - 1; i >= 0; i--)
        {
            ref var c = ref Customers[i];
            if (c.State != CustomerState.Waiting) continue;
            Vector2 d = c.Pos - from;
            float len = d.Length();
            if (len <= FoamRange + 1.5f && (len < 1.5f || Vector2.Dot(d / len, dir) >= cos)) Extinguish(i);
        }
        Blasts.Add(new BlastEvent(from + dir * (FoamRange * 0.55f), FoamRange * 0.45f, BlastKind.Foam));
        return n;
    }
}
