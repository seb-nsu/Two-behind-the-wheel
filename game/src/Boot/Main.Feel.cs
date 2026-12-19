using Godot;
using ZweiAmSteuer.Controls;
using ZweiAmSteuer.Core.Cards;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.Run;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Treffer-Gefühl: Kamerawackeln, Gamepad-Rütteln und Töne aus dem, was der Renderer pro Bild sieht
/// (geplatzte und weggerammte Gegner, besiegte Bosse) plus Schaden und Explosionen.
/// Nur Optik und Gefühl, ändert keinen Spielzustand; läuft auf Host und Gast gleich.
/// </summary>
public partial class Main
{
    private float _feelHp = -1f;
    private float _ramChain;      // Sekunden, in denen eine Ramm-Kette noch weiterläuft
    private int _ramChainCount;
    private float _popSoundCooldown;
    private float _screechCooldown;

    // Hit-Stop (Prüfbericht 09.12.2026): nur für seltene, große Momente, nur an einem Rechner (Solo und Couch-Koop).
    // Online bleibt die Zeit gleichmäßig, sonst liefen Host und Gast auseinander. Kein Einfrieren bei jedem Treffer.
    internal const int HitStopElite = 6, HitStopEnrage = 12, HitStopBig = 20;
    private const float HitStopScale = 0.05f;   // fast stehend; 0 würde Teile mit dt-Teilung stolpern lassen
    private const float EliteHitStopCooldown = 1.5f;
    private int _hitStopTicks;
    private float _eliteHitStopCooldown;
    private int _feelEnrages;
    private bool _feelWrecked;
    /// <summary>Hit-Stops dieser Runde (Spieltest).</summary>
    internal int HitStops { get; private set; }

    private void HitStop(int ticks)
    {
        if (_mode != SessionMode.Local) return;
        if (ticks > _hitStopTicks) _hitStopTicks = ticks;
        HitStops++;
    }

    /// <summary>Zeitfaktor dieses Ticks: 1, Kartenwahl-Zeitlupe oder Hit-Stop. Zählt den Hit-Stop herunter.</summary>
    private float TickTimeScale()
    {
        if (_draft.Active) return _draft.CurrentTimeScale;
        if (_hitStopTicks > 0)
        {
            _hitStopTicks--;
            return HitStopScale;
        }
        return 1f;
    }

    /// <summary>Ramm-Kette (für Tests und spätere Anzeige): Abschüsse durch Rammen ohne Pause über 0,6 s.</summary>
    internal int RamChain => _ramChainCount;

    private void TickFeel(float dt)
    {
        _vehicle.UpdateGhost(_vehicle.RoofJump.IsInvulnerable || _combat.InvulnerableTime > 0f);
        int rams = _renderer.RamFlyersThisFrame;
        int pops = _renderer.PopsThisFrame;
        int bosses = _renderer.BossPopsThisFrame;

        _ramChain -= dt;
        if (rams > 0)
        {
            _ramChainCount = _ramChain > 0f ? _ramChainCount + rams : rams;
            _ramChain = 0.6f;
            // Je länger die Kette, desto höher der Ramm-Ton: Durchpflügen klingt nach Fortschritt.
            _sfx.RamPitch = 1f + 0.05f * Mathf.Min(_ramChainCount, 14);
            _rig.AddTrauma(Mathf.Min(0.06f * rams, 0.22f));
            Rumble(0.25f, 0.5f, 0.09f);
        }
        else if (_ramChain <= 0f)
        {
            _ramChainCount = 0;
            _sfx.RamPitch = 1f;
        }

        _popSoundCooldown -= dt;
        if (pops > 0)
        {
            _rig.AddTrauma(Mathf.Min(0.012f * pops, 0.06f));
            if (_popSoundCooldown <= 0f)
            {
                _sfx.Play(SfxId.Pop);
                _popSoundCooldown = 0.05f;
            }
        }

        // Möwen-Sturzflug: Kreischen, damit man den Angriff hört, bevor er trifft (höchstens zweimal pro Sekunde).
        _screechCooldown -= dt;
        if (_renderer.GullDivesThisFrame > 0 && _screechCooldown <= 0f)
        {
            _sfx.Play(SfxId.GullScreech);
            _screechCooldown = 0.5f;
        }

        _eliteHitStopCooldown -= dt;
        if (_renderer.ElitePopsThisFrame > 0 && _eliteHitStopCooldown <= 0f)
        {
            HitStop(HitStopElite);
            _eliteHitStopCooldown = EliteHitStopCooldown;
        }
        if (_combat.BossEnrages > _feelEnrages) HitStop(HitStopEnrage);
        _feelEnrages = _combat.BossEnrages;
        bool wrecked = _combat.Resources.IsWrecked;
        if (wrecked && !_feelWrecked)
        {
            HitStop(HitStopBig);
            _sfx.PlayKi("crash_metal", -8f); // Blech und Glas aus dem SFX-Modell; ohne Datei still
            _sfx.Play(SfxId.MotifWreck); // danach läuft die Bimmel als Spieluhr ab (MUSIKLISTE 6, stinger_wrack)
        }
        _feelWrecked = wrecked;

        if (bosses > 0)
        {
            HitStop(HitStopBig);
            _rig.AddTrauma(0.85f);
            Rumble(0.9f, 1f, 0.6f);
            _sfx.Play(SfxId.Explosion);
        }

        float hp = _combat.Resources.Hp;
        if (_feelHp >= 0f && hp < _feelHp - 0.5f)
        {
            float hit = _feelHp - hp;
            _rig.AddTrauma(Mathf.Clamp(0.12f + hit * 0.012f, 0.12f, 0.5f));
            Rumble(0.6f, 0.3f, 0.15f + Mathf.Min(hit * 0.01f, 0.2f));
        }
        _feelHp = hp;
    }

    /// <summary>Explosionen wackeln umso stärker, je näher und größer sie sind.</summary>
    private void FeelExplosion(Vector3 center, float radius)
    {
        if (_vehicle == null) return;
        float dist = (center - _vehicle.GlobalPosition).Length();
        float near = 1f - Mathf.Clamp(dist / 40f, 0f, 1f);
        if (near <= 0f) return;
        float t = near * Mathf.Clamp(radius / 8f, 0.25f, 1f) * 0.55f;
        _rig.AddTrauma(t);
        if (t > 0.15f) Rumble(0.5f * near, 0.8f * near, 0.2f);
    }

    /// <summary>Rüttelt alle Gamepads an diesem Rechner (solo und lokal beide, online nur das eigene).</summary>
    private void Rumble(float weak, float strong, float seconds)
    {
        int devices = _mode == SessionMode.Local ? _devices.Length : 1;
        for (int i = 0; i < devices; i++)
        {
            if (_devices[i].Kind != InputDeviceKind.Gamepad) continue;
            if (i > 0 && _devices[i] == _devices[0]) continue;
            Input.StartJoyVibration(_devices[i].JoyId, Mathf.Clamp(weak, 0f, 1f), Mathf.Clamp(strong, 0f, 1f), seconds);
        }
    }
}
