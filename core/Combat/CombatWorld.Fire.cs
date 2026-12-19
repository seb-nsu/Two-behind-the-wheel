using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Stats;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>Düse am Wasserwerfer der Feuerwehr: was der Schütze mit dem Wasserdruck macht (Gutachten 18.12., Punkt 23).</summary>
public enum WaterNozzle : byte
{
    /// <summary>Breiter Fächer aus drei Strahlen: wenig Schaden, voller Schub. Zum Freiräumen.</summary>
    Wide,
    /// <summary>Ein gebündelter Strahl: weit, viel Schaden, kaum Schub, löscht schnell. Gegen einzelne gefährliche Gegner.</summary>
    Focused,
    /// <summary>Kein Dauerstrahl: Druck sammeln und als Druckstoß im Kegel entladen.</summary>
    Surge,
}

/// <summary>
/// Feuerwehr-Oldtimer (08.12.2026, GDD 4.2, 4.3, 9). Der Schütze steht am Wasserwerfer auf dem Dach:
/// <list type="bullet">
/// <item><b>Wasserwerfer</b> statt Softeis: schadet wenig (<see cref="Vehicle.Vehicles.FireShotDamage"/>), schiebt Gegner
/// dafür weit weg (<see cref="WaterPush"/>). Stärke und Schub hängen am Wasserdruck.</item>
/// <item><b>Düse wählen</b> (Sortentaste, seit 19.12.2026 statt Pumpen im Takt): <see cref="WaterNozzle.Wide"/> räumt
/// frei, <see cref="WaterNozzle.Focused"/> trifft einzelne Gegner und löscht schnell, <see cref="WaterNozzle.Surge"/>
/// sammelt Druck für einen starken Stoß. Die Pumpe füllt den Druck von selbst nach (<see cref="PressureRefill"/>); jeder
/// Strahl kostet Druck, ohne Druck spritzt nur ein Rinnsal (<see cref="WaterMinJet"/>).</item>
/// <item><b>Brennende Gartenlauben</b> statt Eiskunden: Der Strahl löscht sie. Solange eine brennt, springt alle
/// <see cref="FireGnomeInterval"/> s ein Feuer-Zwerg (Böller-Zwerg) heraus; brennt sie ab, zählt das wie ein verpasster Kunde.</item>
/// <item><b>Löschschaum-Flut</b> (Sonderwaffe): breiter Kegel in Zielrichtung, schiebt alles weg, lässt es lange
/// ausrutschen, löscht Lauben im Kegel und füllt den Druck auf.</item>
/// </list>
/// </summary>
public sealed partial class CombatWorld
{
    public const float WaterMinJet = 0.35f;
    /// <summary>Rückstoß des Strahls bei vollem Druck (Softeis: 2).</summary>
    public const float WaterPush = 7f;
    /// <summary>Die Pumpe läuft von selbst: Druck je Sekunde (leer bis voll gut 8 s).</summary>
    public const float PressureRefill = 0.12f;
    /// <summary>Mit der Stoß-Düse spritzt nichts, die Pumpe füllt schneller (leer bis voll gut 5 s).</summary>
    public const float SurgeRefillFactor = 1.6f;

    /// <summary>Breit: Druck je Salve (alle 0,15 s), Fächerwinkel, Schaden und Schub je Strahl.</summary>
    public const float WideWaterPerShot = 0.03f;
    public const int WideJets = 3;
    public const float WideSpread = 0.2f;
    public const float WideDamage = 0.45f;
    public const float WidePush = 1f;
    public const float WideDouse = 0.6f;
    /// <summary>Gebündelt: Druck je Strahl, Schaden, Schub, Reichweite und Löschkraft.</summary>
    public const float FocusedWaterPerShot = 0.02f;
    public const float FocusedDamage = 1.6f;
    public const float FocusedPush = 0.3f;
    public const float FocusedRange = 1.35f;
    public const float FocusedDouse = 1.6f;
    /// <summary>Stoß: ab diesem Druck löst Feuern den Stoß aus, er verbraucht den ganzen Druck.</summary>
    public const float SurgeMinPressure = 0.5f;
    public const float SurgeRange = 10f;
    public const float SurgeHalfAngle = 0.5f;
    public const float SurgeDamage = 40f;
    public const float SurgePush = 20f;
    public const float SurgeStun = 0.5f;
    /// <summary>Löschfortschritt eines vollen Stoßes an einer Laube im Kegel.</summary>
    public const float SurgeDouse = 0.6f;

    /// <summary>Solo: so oft wählt die Automatik die Düse neu.</summary>
    public const float AutoNozzleInterval = 0.5f;
    /// <summary>So viele Gegner in <see cref="NozzleCrowdRadius"/> machen aus „gebündelt“ ein Freiräumen.</summary>
    public const int NozzleCrowd = 5;
    public const float NozzleCrowdRadius = 8f;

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
    /// <summary>Gewählte Düse.</summary>
    public WaterNozzle Nozzle { get; private set; } = WaterNozzle.Wide;
    public int NozzleSwitches { get; private set; }
    /// <summary>Strahlen und Stöße je Düse (Auswertung der Bot-Tests).</summary>
    public int WideShots { get; private set; }
    public int FocusedShots { get; private set; }
    public int Surges { get; private set; }
    public int FiresOut { get; private set; }
    public int FireGnomes { get; private set; }
    public int FoamShots { get; private set; }
    public bool FoamReady => VehicleSpecial == VehicleSpecialWeapon.Foam && SpecialCharge >= 1f;
    /// <summary>Schaum dieses Ticks für die Optik: Start, Richtung (Aufrufer leert).</summary>
    public List<(Vector2 From, Vector2 Dir)> FoamLaunches { get; } = new(2);

    private float _autoNozzle;
    /// <summary>Löschfortschritt je Laube (nach Kunden-Id) und Zeit bis zum nächsten Feuer-Zwerg.</summary>
    private readonly Dictionary<byte, (float Doused, float Gnome)> _fires = new();

    /// <summary>Gast: Druck und Düse vom Host.</summary>
    public void SetReplicaPressure(float pressure, WaterNozzle nozzle)
    {
        WaterPressure = pressure;
        Nozzle = nozzle;
    }

    /// <summary>Löschfortschritt einer Laube (Kunden-Id), 0..1. Host und lokal.</summary>
    public float DousedOf(byte id) => _fires.TryGetValue(id, out var f) ? f.Doused : 0f;

    /// <summary>Für Tests: Druck setzen.</summary>
    public void SetWaterPressure(float p) => WaterPressure = Math.Clamp(p, 0f, 1f);

    /// <summary>Sortentaste bei der Feuerwehr: nächste Düse (breit → gebündelt → Stoß → breit).</summary>
    public void CycleNozzle()
    {
        if (!IsFireEngine) return;
        Nozzle = Nozzle switch { WaterNozzle.Wide => WaterNozzle.Focused, WaterNozzle.Focused => WaterNozzle.Surge, _ => WaterNozzle.Wide };
        NozzleSwitches++;
    }

    /// <summary>Für Tests und Werkzeuge: Düse direkt setzen.</summary>
    public void SetNozzle(WaterNozzle n) => Nozzle = n;

    /// <summary>Die Pumpe füllt den Druck nach, mit der Stoß-Düse schneller.</summary>
    private void RefillWater(float dt)
    {
        float rate = PressureRefill * (Nozzle == WaterNozzle.Surge ? SurgeRefillFactor : 1f);
        WaterPressure = MathF.Min(1f, WaterPressure + rate * dt);
    }

    /// <summary>Ein Strahl verbraucht Druck. Zurück kommt die Stärke des Strahls (Rinnsal bis voll).</summary>
    private float TakeWaterPressure(float cost)
    {
        float jet = WaterMinJet + (1f - WaterMinJet) * WaterPressure;
        WaterPressure = MathF.Max(0f, WaterPressure - cost);
        return jet;
    }

    /// <summary>
    /// Wasserwerfer feuert mit der gewählten Düse. <paramref name="damage"/> ist der Grundschaden eines Softeis-Schusses
    /// (Schussfeld, Karten und Krit schon eingerechnet). Gibt false zurück, wenn nichts herauskam (Stoß ohne genug Druck).
    /// </summary>
    private bool FireWater(in VehicleSnapshot v, Vector2 dir, float damage)
    {
        if (Nozzle == WaterNozzle.Surge)
        {
            if (WaterPressure < SurgeMinPressure) return false;
            WaterSurge(v.Pos, dir, WaterPressure, damage / SoftServeDamage);
            WaterPressure = 0f;
            Surges++;
            return true;
        }
        bool wide = Nozzle == WaterNozzle.Wide;
        float jet = TakeWaterPressure(wide ? WideWaterPerShot : FocusedWaterPerShot);
        int jets = wide ? WideJets : 1;
        for (int k = 0; k < jets; k++)
        {
            float turn = wide ? (k - (jets - 1) * 0.5f) * WideSpread : 0f;
            Vector2 d = turn == 0f ? dir : new Vector2(dir.X * MathF.Cos(turn) - dir.Y * MathF.Sin(turn), dir.X * MathF.Sin(turn) + dir.Y * MathF.Cos(turn));
            Projectiles.Fire(new Projectile
            {
                Pos = v.Pos + d * 1.5f,
                Vel = d * SoftServeSpeed + v.Velocity * 0.5f,
                Life = 0.8f * ShotRangeFactor * (wide ? 1f : FocusedRange),
                Damage = damage * jet * (wide ? WideDamage : FocusedDamage),
                Radius = 0.35f,
                Kind = ProjectileKind.Water,
                Flavor = Flavor,
                Push = WaterPush * jet * (wide ? WidePush : FocusedPush),
                Heat = jet * (wide ? WideDouse : FocusedDouse),
            });
        }
        if (wide) WideShots++; else FocusedShots++;
        return true;
    }

    /// <summary>
    /// Druckstoß: Kegel vor dem Werfer, Stärke nach gesammeltem Druck. Schadet, betäubt kurz, schiebt weit und löscht
    /// Lauben im Kegel ein gutes Stück. Gibt die Anzahl getroffener Gegner zurück.
    /// </summary>
    public int WaterSurge(Vector2 from, Vector2 dir, float pressure, float damageScale = 1f)
    {
        float cos = MathF.Cos(SurgeHalfAngle);
        float range = SurgeRange * (0.6f + 0.4f * pressure);
        Enemies.QueryRadius(from + dir * (range * 0.5f), range * 0.5f + 3f, _query);
        int n = 0;
        foreach (int i in _query)
        {
            ref var e = ref Enemies[i];
            if (e.Hp <= 0f || e.Hidden) continue;
            Vector2 d = e.Pos - from;
            float len = d.Length();
            if (len > range + e.Radius || (len > 1.5f && Vector2.Dot(d / len, dir) < cos)) continue;
            Enemies.DamageFrom(i, SurgeDamage * pressure * damageScale, DamageSource.Water, from);
            if (!e.Immune(EnemyImmunity.Knockback)) e.Knock += (len > 0.1f ? d / len : dir) * SurgePush * pressure * (1f - 0.4f * len / range);
            if (!e.Immune(EnemyImmunity.Stun)) e.StunTimer = MathF.Max(e.StunTimer, SurgeStun);
            n++;
        }
        for (int i = Customers.Count - 1; i >= 0; i--)
        {
            ref var c = ref Customers[i];
            if (c.State != CustomerState.Waiting) continue;
            Vector2 d = c.Pos - from;
            float len = d.Length();
            if (len <= range + 1.5f && (len < 1.5f || Vector2.Dot(d / len, dir) >= cos)) Douse(i, SurgeDouse / DousePerHit * pressure);
        }
        Blasts.Add(new BlastEvent(from + dir * (range * 0.55f), range * 0.4f, BlastKind.WaterSurge));
        return n;
    }

    /// <summary>
    /// Welche Düse passt gerade? Brennende Laube in Reichweite: gebündelt (löscht schnell). Pulk nah am Wagen: Stoß, wenn
    /// der Druck reicht, sonst breit. Sonst gebündelt auf Elite und Boss, breit auf den Rest. Nutzen die Solo-Automatik
    /// und der Bot-Schütze.
    /// </summary>
    public WaterNozzle SuggestNozzle(Vector2 pos, float heading, bool eliteTarget)
    {
        float reach = SoftServeSpeed * 0.8f * ShotRangeFactor * FocusedRange;
        foreach (ref readonly var c in Customers.Items)
        {
            if (c.State != CustomerState.Waiting || Vector2.Distance(c.Pos, pos) > reach) continue;
            Vector2 d = c.Pos - pos;
            if (Arc.Allows(FiringArc.Wrap(MathF.Atan2(-d.X, -d.Y) - heading))) return WaterNozzle.Focused;
        }
        Enemies.QueryRadius(pos, NozzleCrowdRadius, _query);
        // Im Pulk: Stoß. Wer schon auf Stoß steht, bleibt dabei und sammelt; leerer Druck lädt mit der Stoß-Düse schneller.
        if (_query.Count >= NozzleCrowd)
            return Nozzle == WaterNozzle.Surge || WaterPressure >= 0.6f || WaterPressure < 0.15f ? WaterNozzle.Surge : WaterNozzle.Wide;
        return eliteTarget ? WaterNozzle.Focused : WaterNozzle.Wide;
    }

    /// <summary>Solo-Automatik: Düse alle <see cref="AutoNozzleInterval"/> s neu wählen.</summary>
    private void AutoNozzle(in VehicleSnapshot v, float dt)
    {
        _autoNozzle -= dt;
        if (_autoNozzle > 0f) return;
        _autoNozzle = AutoNozzleInterval;
        var want = SuggestNozzle(v.Pos, v.Heading, false);
        if (want != Nozzle)
        {
            Nozzle = want;
            NozzleSwitches++;
        }
    }

    /// <summary>Feuer brennen, Feuer-Zwerge springen heraus.</summary>
    private void TickFires(float dt)
    {
        if (!IsFireEngine) return;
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

    /// <summary>
    /// Wasser trifft eine brennende Laube; bei vollem Löschfortschritt ist sie aus. <paramref name="strength"/> 1 ist ein
    /// Strahl mit vollem Druck alter Art (<see cref="DousePerHit"/>), gebündelt löscht mehr, ein Fächerstrahl weniger.
    /// </summary>
    private void Douse(int i, float strength)
    {
        ref var c = ref Customers[i];
        if (c.State != CustomerState.Waiting) return;
        (float Doused, float Gnome) f = _fires.TryGetValue(c.Id, out var old) ? old : (0f, GnomeInterval * 0.5f);
        f.Doused += DousePerHit * MathF.Max(0f, strength);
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
