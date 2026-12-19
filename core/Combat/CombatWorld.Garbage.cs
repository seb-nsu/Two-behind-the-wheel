using System;
using System.Collections.Generic;
using System.Numerics;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>Was da rollt: Müllblock (Müllwagen), Heuballen-Walze (Sonderwaffe Traktor) oder kleiner Heuballen aus dem Korb.</summary>
public enum RollKind : byte { Press, HayBale, Bale }

/// <summary>Ein rollender Block auf seiner Bahn: Müllblock der Pressladung oder Heuballen-Walze.</summary>
public struct PressBlock
{
    public RollKind Kind;
    public Vector2 Pos;
    public Vector2 Dir;
    public float Life;
    /// <summary>Kleiner Heuballen: Stärke nach Korbfüllung (sonst 1).</summary>
    public float Power;
    /// <summary>Ids der Gegner, die der Block schon getroffen hat (jeder nur einmal).</summary>
    public List<ushort> Hit;
}

public readonly record struct PressLaunch(Vector2 From, Vector2 Dir, RollKind Kind = RollKind.Press);

/// <summary>
/// Müllwagen (07.12.2026, GDD 4.2, 4.3, 9). Zwei Aufgaben des Schützen neben dem Zielen, gebaut wie Eissorten und
/// Bestellungen beim Eiswagen, aber mit eigenem Takt:
/// <list type="bullet">
/// <item><b>Mülltrennung am Förderband:</b> Gegner, die nah am Wagen sterben (Rammen, Schüsse, Räder), werfen ihre
/// Reste in den Einfüllschacht. Die Reste laufen über ein Band und fallen im Takt in die Tonne, deren Klappe der
/// Schütze gerade offen hat (dieselbe Taste wie die Eissorte). Richtig sortiert lädt die Pressladung, falsch sortiert
/// ist ein Fehlwurf; jeder zehnte schickt das Ordnungsamt. Ist das Band voll, fällt Müll daneben.</item>
/// <item><b>Anwohner mit Tonne</b> statt Eiskunden: wollen ihre Tonne in einer Farbe geleert haben, der Schütze trifft
/// sie mit der passenden Klappe. Das Schussfeld liegt nur vorn, der Fahrer muss die Nase zum Anwohner drehen.</item>
/// </list>
/// Die Mützen der Zwerge zeigen die Müllfarbe; beim Müllwagen ändern sie den Schaden nicht (keine Sorten-Munition).
/// Tonnen: Gelb = <see cref="IceFlavor.Strawberry"/>, Grün (Glas) = <see cref="IceFlavor.Pistachio"/>,
/// Blau (Papier) = <see cref="IceFlavor.Blueberry"/>.
/// </summary>
public sealed partial class CombatWorld
{
    /// <summary>Gegner, die so nah am Wagen sterben, landen im Einfüllschacht.</summary>
    public const float ScrapRange = 7f;
    public const int BandCapacity = 6;
    /// <summary>Takt des Bands: so oft fällt ein Teil in die offene Tonne.</summary>
    public const float BandInterval = 1.4f;
    /// <summary>Ladung der Pressladung je richtig sortiertem Teil.</summary>
    public const float PressChargePerSort = 0.02f;
    /// <summary>Rammbock-Nachlader beim Müllwagen: je 12 Ramm-Kills dieser Anteil statt einer vollen Ladung.</summary>
    public const float PressChargePerRamReload = 0.02f;
    /// <summary>So viele Fehlwürfe, dann kommt das Ordnungsamt.</summary>
    public const int WrongSortsPerInspector = 10;
    public const int EliteScrap = 2;
    public const int BossScrap = 5;

    public const float PressSpeed = 20f;
    public const float PressRange = 34f;
    public const float PressHalfWidth = 1.8f;
    public const float PressDamage = 80f;
    public const float PressKnockback = 12f;
    public const float PressBurstRadius = 4.5f;
    public const float PressBurstDamage = 40f;

    private readonly IceFlavor[] _band = new IceFlavor[BandCapacity];
    private float _bandTimer = BandInterval;
    private readonly List<PressBlock> _press = new(2);
    private VehicleKind _vehicleKind = VehicleKind.IceCreamTruck;

    /// <summary>Gewählter Wagen: setzt Schussfeld und Sonderwaffe. Die Grundwerte legt <see cref="Vehicles.Apply"/> auf <see cref="Stats"/>.</summary>
    public VehicleKind Vehicle
    {
        get => _vehicleKind;
        set
        {
            _vehicleKind = value;
            Arc = Vehicles.Arc(value);
            VehicleSpecial = Vehicles.Special(value);
            ShotRangeFactor = Vehicles.ShotRange(value);
        }
    }

    public bool IsGarbageTruck => _vehicleKind == VehicleKind.GarbageTruck;

    public bool IsIceCreamTruck => _vehicleKind == VehicleKind.IceCreamTruck;
    public bool IsTractor => _vehicleKind == VehicleKind.LawnTractor;
    public bool IsLimo => _vehicleKind == VehicleKind.WeddingLimo;
    public bool IsPizza => _vehicleKind == VehicleKind.PizzaScooter;
    public bool IsFireEngine => _vehicleKind == VehicleKind.FireEngine;

    /// <summary>Eissorten treffen passende Mützen doppelt; nur der Eiswagen hat Sorten-Munition.</summary>
    public bool CapsMatter => IsIceCreamTruck;

    /// <summary>Flugzeit des Hauptschusses relativ zum Eiswagen (Traktor kürzer).</summary>
    public float ShotRangeFactor { get; private set; } = 1f;

    /// <summary>Teile auf dem Band, vorderstes zuerst.</summary>
    public int BandCount { get; private set; }
    public ReadOnlySpan<IceFlavor> Band => _band.AsSpan(0, BandCount);
    /// <summary>Anteil des Takts bis zum nächsten Fall (0 = fällt gleich), für die Anzeige.</summary>
    public float BandProgress => 1f - Math.Clamp(_bandTimer / BandInterval, 0f, 1f);
    public int Sorted { get; private set; }
    public int WrongSorts { get; private set; }
    public int BandOverflow { get; private set; }
    public int PressShots { get; private set; }
    public int PressInspectors { get; private set; }
    public bool PressReady => VehicleSpecial == VehicleSpecialWeapon.Press && SpecialCharge >= 1f;
    public ReadOnlySpan<PressBlock> PressBlocks => System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_press);

    /// <summary>Abschüsse dieses Ticks für die Optik (Aufrufer leert).</summary>
    public List<PressLaunch> PressLaunches { get; } = new(2);
    /// <summary>Teil fiel in eine Tonne: true = richtig (für Ton und Aufblitzen, Aufrufer leert).</summary>
    public List<bool> SortEvents { get; } = new(4);
    /// <summary>Ein Fehlwurf zu viel: das Ordnungsamt ist unterwegs.</summary>
    public event Action? SortingInspector;

    /// <summary>Gast: Band und Zähler vom Host.</summary>
    public void SetReplicaBand(ReadOnlySpan<IceFlavor> band, int sorted, int wrong)
    {
        BandCount = Math.Min(band.Length, BandCapacity);
        band[..BandCount].CopyTo(_band);
        Sorted = sorted;
        WrongSorts = wrong;
    }

    /// <summary>Teil auf das Band legen. False, wenn es voll ist (Überlauf).</summary>
    public bool PushScrap(IceFlavor color)
    {
        if (BandCount >= BandCapacity)
        {
            BandOverflow++;
            return false;
        }
        _band[BandCount++] = color == IceFlavor.None ? IceFlavors.FromIndex((int)Rng.Range(0f, IceFlavors.Count)) : color;
        return true;
    }

    /// <summary>Gegnerreste nahe am Wagen gehen in den Schacht; Elite und Boss bringen mehr. Die Pressladung füttert sich nicht selbst.</summary>
    private void FeedBand(in EnemyDeath d)
    {
        if (!IsGarbageTruck || d.Source == DamageSource.Press) return;
        bool near = d.Source == DamageSource.Ram || Vector2.DistanceSquared(d.Pos, _vehicle.Pos) <= ScrapRange * ScrapRange;
        if (!near && !d.Boss) return;
        int n = d.Boss ? BossScrap : d.Elite ? EliteScrap : 1;
        for (int k = 0; k < n; k++) PushScrap(d.Cap);
    }

    private void TickBand(float dt)
    {
        if (!IsGarbageTruck) return;
        if (BandCount == 0) { _bandTimer = BandInterval; return; }
        _bandTimer -= dt;
        if (_bandTimer > 0f) return;
        _bandTimer = BandInterval;
        var item = _band[0];
        Array.Copy(_band, 1, _band, 0, BandCount - 1);
        BandCount--;
        if (item == Flavor)
        {
            Sorted++;
            AddSpecialCharge(PressChargePerSort);
            SortEvents.Add(true);
            return;
        }
        WrongSorts++;
        SortEvents.Add(false);
        if (WrongSorts % WrongSortsPerInspector == 0)
        {
            PressInspectors++;
            SpawnInspector(_vehicle);
            SortingInspector?.Invoke();
        }
    }

    /// <summary>Solo-Automatik beim Müllwagen: Klappe auf die Farbe des vordersten Teils (Anwohner auf der Schusslinie gehen vor).</summary>
    private IceFlavor AutoBinFor(Vector2 origin, Vector2 aim)
    {
        var want = AutoFlavorFor(origin, aim, customersOnly: true);
        if (want != IceFlavor.None) return want;
        return BandCount > 0 ? _band[0] : IceFlavor.None;
    }

    /// <summary>Sondertaste: Pressladung nach vorn, wenn sie geladen ist.</summary>
    private bool TryFirePress(in VehicleSnapshot v)
    {
        if (!PressReady) return false;
        var from = v.Pos + v.Forward * 2.6f;
        _press.Add(new PressBlock { Kind = RollKind.Press, Pos = from, Dir = v.Forward, Life = PressRange / PressSpeed, Hit = new List<ushort>(32) });
        PressLaunches.Add(new PressLaunch(from, v.Forward));
        SpecialCharge = 0f;
        PressShots++;
        return true;
    }

    private void TickPress(float dt)
    {
        for (int k = _press.Count - 1; k >= 0; k--)
        {
            var b = _press[k];
            bool small = b.Kind == RollKind.Bale;
            bool hay = b.Kind == RollKind.HayBale || small;
            float speed = small ? BaleSpeed : hay ? HayBaleSpeed : PressSpeed;
            float halfWidth = small ? BaleHalfWidth : hay ? HayBaleHalfWidth : PressHalfWidth;
            float damage = small ? BaleDamage * b.Power : hay ? HayBaleDamage : PressDamage;
            var source = small ? DamageSource.Bale : hay ? DamageSource.HayBale : DamageSource.Press;
            b.Pos += b.Dir * speed * dt;
            b.Life -= dt;
            Vector2 side = new(-b.Dir.Y, b.Dir.X);
            Enemies.QueryRadius(b.Pos, halfWidth + 1.5f, _query);
            foreach (int i in _query)
            {
                ref var e = ref Enemies[i];
                if (e.Hidden || b.Hit.Contains(e.Id)) continue;
                Vector2 d = e.Pos - b.Pos;
                if (MathF.Abs(Vector2.Dot(d, side)) > halfWidth + e.Radius || MathF.Abs(Vector2.Dot(d, b.Dir)) > 1.2f + e.Radius) continue;
                b.Hit.Add(e.Id);
                Enemies.KnockOffArmor(i);
                Enemies.DamageFrom(i, damage, source, b.Pos - b.Dir * 2f);
                if (e.Immune(EnemyImmunity.Knockback)) continue;
                if (hay)
                {
                    // Die Walze drückt platt und schiebt mit: Überlebende kullern vor dem Ballen her.
                    e.Knock += b.Dir * (small ? BaleKnockback : HayBaleKnockback);
                    if (!e.Immune(EnemyImmunity.Stun)) e.StunTimer = MathF.Max(e.StunTimer, 0.6f);
                    continue;
                }
                // Zur Seite und nach vorn wegpressen: die Gasse bleibt frei.
                float s = Vector2.Dot(d, side) >= 0f ? 1f : -1f;
                e.Knock += (side * s * 0.8f + b.Dir * 0.6f) * PressKnockback;
            }
            if (b.Life > 0f) { _press[k] = b; continue; }
            _press.RemoveAt(k);
            if (small)
            {
                // Kleiner Ballen: platzt zu einer kleinen Schnittgut-Wolke.
                Explode(b.Pos, BaleBurstRadius, BaleBurstDamage * b.Power, 4f, DamageSource.Bale);
                Clippings(b.Pos, BaleBurstRadius + 1f);
                Blasts.Add(new BlastEvent(b.Pos, BaleBurstRadius, BlastKind.Bale));
                continue;
            }
            if (hay)
            {
                Explode(b.Pos, HayBaleBurstRadius, HayBaleBurstDamage, 6f, DamageSource.HayBale);
                Clippings(b.Pos, HayBaleBurstRadius + 1.5f);
                Blasts.Add(new BlastEvent(b.Pos, HayBaleBurstRadius, BlastKind.HayBale));
                continue;
            }
            Explode(b.Pos, PressBurstRadius, PressBurstDamage, 8f, DamageSource.Press);
            Blasts.Add(new BlastEvent(b.Pos, PressBurstRadius, BlastKind.Press));
        }
    }
}
