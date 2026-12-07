using Godot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Run;
using ZweiAmSteuer.UI;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Bimmel des Eiswagens als Spielelement (Spielgefühl Maßnahme 5, 07.12.2026): Hupe stimmt die Melodie an, die Kunden
/// und Gegner im Umkreis anlockt (Regeln in <see cref="CombatWorld"/>, Datei CombatWorld.Chime.cs).
/// Rechnen auf Host/lokal (<see cref="PressChime"/>), Ton, Schallwelle und Anzeige auf allen (<see cref="WatchChime"/>).
/// </summary>
public partial class Main
{
    private int _honks;
    private byte _wChimeSeq;
    private MeshInstance3D? _chimeWave;
    private float _chimeWaveTime = -1f;
    private const float ChimeWaveSeconds = 1.1f;

    /// <summary>Hupen, während die Bimmel Pause hatte (für die Chefin).</summary>
    internal int Honks => _honks;

    /// <summary>Hupen-Kante eines Spielers, nur wo gerechnet wird. Im Hof und während der Kartenwahl bimmelt nichts.</summary>
    private void PressChime()
    {
        if (_director.Hof.Active || _draft.Active) return;
        var pos = new System.Numerics.Vector2(_vehicle.GlobalPosition.X, _vehicle.GlobalPosition.Z);
        switch (_combat.Chime(pos))
        {
            case ChimeResult.CoolingDown:
                _honks++;
                _sfx.Play(SfxId.Horn);
                break;
            case ChimeResult.NoChime:
                _sfx.Play(SfxId.Horn);
                break;
        }
    }

    /// <summary>Melodie und Schallwelle, wenn der Zähler springt; Zeile im HUD. Gleich auf Host, lokal und Gast.</summary>
    private void WatchChime(float dt)
    {
        if (_combat.ChimeSeq != _wChimeSeq)
        {
            _wChimeSeq = _combat.ChimeSeq;
            _sfx.Play(SfxId.Chime);
            _chimeWaveTime = 0f;
            _rig.AddTrauma(0.08f);
        }
        TickChimeWave(dt);

        string text = "";
        if (!_director.Hof.Active && _combat.HasChime)
        {
            text = _combat.ChimeTime > 0f ? Loc.T("HUD_CHIME_PLAYING")
                : _combat.ChimeReady ? Loc.T("HUD_CHIME_READY")
                : Loc.F("HUD_CHIME_WAIT", Mathf.CeilToInt(_combat.ChimeCooldownLeft));
        }
        _hud.SetChime(text, _combat.ChimeReady && !_director.Hof.Active);
    }

    /// <summary>
    /// Flacher Ring, der in gut einer Sekunde auf den Bimmel-Umkreis wächst: zeigt, wen die Melodie erreicht.
    /// Normales Material statt PS1-Shader: mit dem PS1-Material blieb der skalierte Ring unsichtbar (Bildtest 07.12.2026).
    /// </summary>
    private void TickChimeWave(float dt)
    {
        if (_chimeWaveTime < 0f) { if (_chimeWave != null) _chimeWave.Visible = false; return; }
        if (_chimeWave == null)
        {
            _chimeWave = new MeshInstance3D
            {
                Name = "BimmelWelle",
                Mesh = new TorusMesh { InnerRadius = 0.9f, OuterRadius = 1f, Rings = 48, RingSegments = 4 },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.9f, 1f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(_chimeWave);
        }
        _chimeWaveTime += dt;
        float t = _chimeWaveTime / ChimeWaveSeconds;
        if (t >= 1f) { _chimeWaveTime = -1f; _chimeWave.Visible = false; return; }
        float r = Mathf.Max(0.5f, CombatWorld.ChimeRadius * Mathf.Sqrt(t));
        _chimeWave.Visible = true;
        _chimeWave.GlobalPosition = _vehicle.GlobalPosition with { Y = _vehicle.GlobalPosition.Y + 0.2f };
        _chimeWave.Scale = new Vector3(r, 4f + 8f * (1f - t), r);
    }

    /// <summary>Für Testskripte: Welle gerade sichtbar.</summary>
    internal bool ChimeWaveVisible => _chimeWave is { Visible: true };
}
