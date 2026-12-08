using System;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>
/// Ressourcen einer Runde (GDD 8.1): Fahrzeug-HP, XP und Level, Treibstoff mit Reserve-Stottern und Gummiband-Schutz.
/// </summary>
public sealed class RunResources
{
    public const float LowFuelThreshold = 0.15f;
    /// <summary>Volle Tankfüllung reicht bei Fahrt ca. 150 s; im Stand fast nichts.</summary>
    public const float FuelPerSecond = 1f / 150f;

    public float MaxHp { get; set; } = 100f;
    public float Hp { get; private set; } = 100f;
    public float Fuel { get; private set; } = 1f;
    public int Xp { get; private set; }
    public int Level { get; private set; } = 1;
    public int Kills { get; set; }

    public bool IsWrecked => Hp <= 0f;
    /// <summary>Reserve-Stottern: 50 % Tempo, kein Drift-Boost.</summary>
    public bool IsReserve => Fuel <= 0f;
    /// <summary>Gummiband-Schutz aktiv (unter 15 %).</summary>
    public bool IsLowFuel => Fuel < LowFuelThreshold;
    /// <summary>
    /// XP bis zum nächsten Level. 06.12.2026 nach Sebastians Testlauf („Karten wieder einfacher/früher erreichbar“):
    /// 10 + 8(L−1) + 0,75(L−1)² statt 15 + 12(L−1) + (L−1)². Level 2 nach 10 XP, Level 10 nach 531 statt 771 XP.
    /// </summary>
    public int XpToNext => 10 + (Level - 1) * 8 + (int)(0.75f * (Level - 1) * (Level - 1));

    public event Action<int>? LevelUp;

    public void AddXp(int amount)
    {
        Xp += amount;
        while (Xp >= XpToNext)
        {
            Xp -= XpToNext;
            Level++;
            LevelUp?.Invoke(Level);
        }
    }

    /// <summary>Erfahrung abziehen (König der Möwen klaut Eis), höchstens bis zum Anfang der aktuellen Stufe. Gibt das Abgezogene zurück.</summary>
    public int TakeXp(int amount)
    {
        int taken = Math.Clamp(amount, 0, Xp);
        Xp -= taken;
        return taken;
    }

    public void AddFuel(float fraction) => Fuel = Math.Clamp(Fuel + fraction, 0f, 1f);

    /// <summary>Verbrauch: voll bei Gas, 20 % im Leerlauf.</summary>
    public void ConsumeFuel(float throttle, float dt, float multiplier = 1f) =>
        Fuel = Math.Max(0f, Fuel - FuelPerSecond * multiplier * (0.2f + 0.8f * Math.Clamp(throttle, 0f, 1f)) * dt);

    public void TakeDamage(float amount) => Hp = Math.Max(0f, Hp - amount);

    public void Repair(float fraction) => Hp = Math.Min(MaxHp, Hp + MaxHp * fraction);

    /// <summary>Neue Höchst-HP (Karte Panzerung): Mehr HP kommen gleich dazu, weniger kappt nur.</summary>
    public void SetMaxHp(float maxHp)
    {
        if (MathF.Abs(maxHp - MaxHp) < 0.01f) return;
        if (maxHp > MaxHp) Hp += maxHp - MaxHp;
        MaxHp = maxHp;
        Hp = Math.Min(Hp, MaxHp);
    }

    /// <summary>Lieferstopp (GDD 5.3): Tank voll.</summary>
    public void Refuel() => Fuel = 1f;

    /// <summary>Gast: Anzeige-Werte vom Host übernehmen.</summary>
    public void LoadReplica(float hp, float maxHp, float fuel, int xp, int level, int kills)
    {
        MaxHp = maxHp;
        Hp = hp;
        Fuel = fuel;
        Xp = xp;
        Level = level;
        Kills = kills;
    }
}
