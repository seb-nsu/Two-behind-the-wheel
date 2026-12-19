using System;
using System.Numerics;

namespace ZweiAmSteuer.Core.Combat;

/// <summary>Was der Greifhaken werfen kann (GDD 6, erweitert 06.12.2026 nach Sebastians Testlauf).</summary>
public enum ThrowableKind : byte
{
    /// <summary>Explosives Fass: große Explosion.</summary>
    Barrel,
    /// <summary>Gezündete Propangas-Flasche (Campingplatz): Explosion, zündet Flaschen in der Nähe.</summary>
    Propane,
    /// <summary>Sonnencreme-Fass: platzt, kleine Wucht, Rutschspur in Wurfrichtung.</summary>
    Sunscreen,
    /// <summary>Kühlbox: friert Gegner im Umkreis ein (Rammen zersplittert sie danach).</summary>
    Cooler,
    /// <summary>Wasserball: wenig Schaden, aber großer Rückstoß und kurze Betäubung.</summary>
    BeachBall,
    /// <summary>Gepackter Gegner als Abrissbirne.</summary>
    Enemy,
    /// <summary>Düngersack (Kleingarten): platzt zur ätzenden Wolke, die Panzer schmilzt.</summary>
    Fertilizer,
    /// <summary>Container vom Ladekran (Hafen): schwerer Aufschlag, gegen Bosse besonders stark.</summary>
    Container,
    /// <summary>Fischfass (Hafen): platzt zum Köder, der Möwen auf den Boden lockt.</summary>
    FishBait,
}

/// <summary>Aufprall geworfener Gegenstände. Die Szene meldet nur Art, Ort und Wurfrichtung.</summary>
public sealed partial class CombatWorld
{
    public const float BarrelBlastRadius = 4.5f;
    public const float CoolerRadius = 5f;
    public const float CoolerFreezeSeconds = 3f;
    public const float BeachBallRadius = 5.5f;
    public const float BeachBallStunSeconds = 1.2f;

    /// <summary>
    /// Ein geworfener Gegenstand schlägt auf. <paramref name="blastScale"/> ist die Karte Greifhaken-Katapult.
    /// Liefert den Radius für die Anzeige.
    /// </summary>
    public float ThrowImpact(ThrowableKind kind, Vector2 pos, Vector2 dir, float blastScale = 1f)
    {
        blastScale *= BlastScale; // Knallzucker
        float r;
        switch (kind)
        {
            case ThrowableKind.Barrel:
                r = BarrelBlastRadius * blastScale;
                Explode(pos, r, 40f, 16f);
                break;
            case ThrowableKind.Propane:
                r = 5f * blastScale;
                Explode(pos, r, 45f, 18f);
                break;
            case ThrowableKind.Sunscreen:
                r = 2.8f * blastScale;
                Explode(pos, r, 15f, 8f, DamageSource.Prop);
                SpillSunscreen(pos, dir);
                break;
            case ThrowableKind.Cooler:
                r = CoolerRadius * blastScale;
                Explode(pos, r, 12f, 4f, DamageSource.Prop);
                Freeze(pos, r, CoolerFreezeSeconds);
                break;
            case ThrowableKind.BeachBall:
                r = BeachBallRadius * blastScale;
                Explode(pos, r, 12f, 26f, DamageSource.Prop);
                Stun(pos, r, BeachBallStunSeconds);
                break;
            case ThrowableKind.Fertilizer:
                r = AcidRadius * blastScale;
                Explode(pos, 2.5f * blastScale, 12f, 6f, DamageSource.Prop);
                AcidCloud(pos, r);
                break;
            case ThrowableKind.Container:
                r = ContainerRadius * blastScale;
                ContainerImpact(pos, r);
                break;
            case ThrowableKind.FishBait:
                r = 2.5f * blastScale;
                Explode(pos, r, 8f, 4f, DamageSource.Prop);
                FishBait(pos);
                break;
            default:
                r = 2.8f * blastScale;
                Explode(pos, r, 25f, 12f, DamageSource.Hook);
                break;
        }
        OnThrowImpact(pos, dir, r);
        return r;
    }

    /// <summary>Gegner im Umkreis einfrieren (Kühlbox). Eingefrorene zersplittern beim Rammen.</summary>
    public int Freeze(Vector2 center, float radius, float seconds)
    {
        Enemies.QueryRadius(center, radius, _query);
        int n = 0;
        foreach (int i in _query)
        {
            ref var e = ref Enemies[i];
            if (e.Hp <= 0f || e.Immune(EnemyImmunity.Freeze)) continue;
            e.FrozenTimer = Math.Max(e.FrozenTimer, seconds);
            n++;
        }
        return n;
    }

    /// <summary>Gegner im Umkreis kurz betäuben (Wasserball).</summary>
    public int Stun(Vector2 center, float radius, float seconds)
    {
        Enemies.QueryRadius(center, radius, _query);
        int n = 0;
        foreach (int i in _query)
        {
            ref var e = ref Enemies[i];
            if (e.Hp <= 0f || e.Immune(EnemyImmunity.Stun)) continue;
            e.StunTimer = Math.Max(e.StunTimer, seconds);
            n++;
        }
        return n;
    }
}

public sealed partial class CombatWorld
{
    /// <summary>Halber Öffnungswinkel der Wurf-Zielhilfe für Gamepads (Grad).</summary>
    public const float PadThrowConeDeg = 25f;
    /// <summary>Ohne Gegner in Wurfrichtung fliegt ein Pad-Wurf so weit.</summary>
    public const float PadThrowDefault = 18f;

    /// <summary>
    /// Zielhilfe für Würfe mit dem Gamepad (06.12.2026): Der rechte Stick gibt nur eine Richtung, keine Weite.
    /// Gesucht wird im Kegel um die Richtung der Gegner mit den meisten Nachbarn (bis zur Wurfweite, nicht zu nah);
    /// ohne Gegner landet der Wurf <see cref="PadThrowDefault"/> Meter weit.
    /// </summary>
    public Vector2 PadThrowTarget(Vector2 from, Vector2 dir, float maxRange = HookController.MaxThrowRange)
    {
        if (dir.LengthSquared() < 1e-4f) dir = new Vector2(0f, -1f);
        dir = Vector2.Normalize(dir);
        float cos = MathF.Cos(PadThrowConeDeg * MathF.PI / 180f);
        int best = -1, bestScore = 0;
        for (int i = 0; i < Enemies.Count; i++)
        {
            ref readonly var e = ref Enemies[i];
            if (e.Hp <= 0f || e.Aloft) continue;
            Vector2 d = e.Pos - from;
            float len = d.Length();
            if (len < 6f || len > maxRange || Vector2.Dot(d / len, dir) < cos) continue;
            Enemies.QueryRadius(e.Pos, BarrelBlastRadius, _query);
            if (_query.Count > bestScore) { bestScore = _query.Count; best = i; }
        }
        return best >= 0 ? Enemies[best].Pos : from + dir * PadThrowDefault;
    }
}
