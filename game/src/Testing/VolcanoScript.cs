using System.Linq;
using Godot;
using ZweiAmSteuer.Audio;
using ZweiAmSteuer.Boot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.World;

namespace ZweiAmSteuer.Testing;

/// <summary>
/// Vulkan-Freizeitpark-Test (<c>--vulkan-test --biom=vulkan</c>, 07.12.2026): Arena ist der Park, Kampf und Musik kennen
/// das Biom, es gibt Vulkan, Achterbahn-Dämme mit Booster-Pads, Piñatas und Magma-Fässer. Ein Magma-Fass macht die
/// Stoßstange zum Feuer-Rammbock, eine Piñata lädt eine Sonderkarte, der Wagen fährt durch die Lava (HP-Verlust) und wird
/// von einem Booster-Pad auf einen Damm katapultiert.
/// </summary>
internal sealed class VolcanoScript : RunScript
{
    private string _error = "";
    private int _propsAtStart, _rails, _pads;
    private bool _fireRam, _special, _flames, _onDeck;
    private float _hpBeforeLava, _hpAfterLava;

    private readonly string? _capture = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--capture="))?["--capture=".Length..];

    public VolcanoScript(Main main) : base(main) { }

    public override bool Fill(uint t, PlayerInputPacket[] packets)
    {
        var p1 = new PlayerInputPacket { Tick = t };
        var p2 = new PlayerInputPacket { Tick = t };
        if (t is > 60 and < 420) p1.Primary = 1f; // geradeaus Gas
        packets[0] = p1;
        packets[1] = p2;
        return true;
    }

    private void Fail(string why) => _error = _error.Length == 0 ? why : _error;

    private static BreakableProp? First(PropKind kind) =>
        ArenaBuilder.Props.FirstOrDefault(p => GodotObject.IsInstanceValid(p) && !p.IsBroken && p.Kind == kind);

    public override void Check(uint t)
    {
        var m = Main;
        if (t == 2)
        {
            var arena = m.GetChildren().OfType<ArenaBuilder>().FirstOrDefault();
            if (arena?.Biome != BiomeId.Volcano) Fail($"Arena ist {arena?.Biome} statt Vulkan-Freizeitpark");
            if (m.Combat.Biome != BiomeId.Volcano) Fail("Kampf kennt das Biom nicht");
            if (MusicPlayer.Current?.Biome.Biome != 5) Fail("Musik nicht im Vulkan-Rahmen");
            _propsAtStart = ArenaBuilder.Props.Count;
            _rails = arena!.GetChildren().Count(n => n is StaticBody3D s && s.Name.ToString().StartsWith("Achterbahndamm"));
            _pads = arena.GetChildren().OfType<BoosterPad>().Count();
            if (_propsAtStart < 300 || _propsAtStart > 1600) Fail($"{_propsAtStart} Props (erwartet 300 bis 1600)");
            if (_pads != VolcanoLayout.Rails.Count * 2) Fail($"{_pads} Booster-Pads statt {VolcanoLayout.Rails.Count * 2}");
            if (ArenaBuilder.Props.Count(p => p.Kind == PropKind.Pinata) != VolcanoLayout.Pinatas.Length) Fail("Piñatas fehlen");
            if (!ArenaBuilder.Props.Any(p => p.Kind == PropKind.MagmaBarrel && !p.Throwable)) Fail("keine Magma-Fässer");
            if (!ArenaBuilder.Props.Any(p => p.Tier == CollisionTier.Heavy && p.Size.X > 50f)) Fail("kein Vulkan");
            if (!ZweiAmSteuer.UI.Loc.Has("MAGMA_RAM") || !ZweiAmSteuer.UI.Loc.Has("BIOME_VOLCANO")) Fail("Vulkan-Texte fehlen (Import?)");
            if (arena.DepotDefs != VolcanoLayout.Depots) Fail("Lagerplätze sind nicht die vom Vulkan-Freizeitpark");
            if (Enumerable.Range(0, arena.DepotDefs.Length).Any(i => arena.DepotPresent(i) != arena.DepotDefs[i].Count)) Fail("Lagerplatz nicht voll");
        }
        if (t == 10)
        {
            First(PropKind.MagmaBarrel)?.Break(Vector3.Zero);
            _fireRam = m.Combat.FireRamTimer > 0f;
            if (m.Special.CardIndex >= 0) Fail("Spezial-Slot schon zu Beginn voll");
            First(PropKind.Pinata)?.Break(new Vector3(8f, 0, 0));
            _special = m.Special.CardIndex >= 0 && m.PinatasBroken == 1;
        }
        if (t == 14) _flames = m.FireRamVisible;
        if (t == 20)
        {
            // In den Ostbach (Lava) stellen, kurz stehen lassen.
            m.Combat.FireRamTimer = 0f;
            _hpBeforeLava = m.Combat.Resources.Hp;
            m.Vehicle.Teleport(new Vector3(78f, 0.3f, -70f), 0f, 0f);
        }
        if (t == 50)
        {
            _hpAfterLava = m.Combat.Resources.Hp;
            if (m.Combat.FireRamTimer <= 0f) Fail("Lava zündet die Stoßstange nicht");
            m.Combat.GodMode = true;
            // Vor das Booster-Pad eines Damms stellen, Blick zum Damm, Gas ab Tick 60.
            var rail = VolcanoLayout.Rails[3];
            var (pos, facing) = rail.Pad(1);
            var start = pos - facing * 10f;
            m.Vehicle.Teleport(new Vector3(start.X, 0.3f, start.Y), Mathf.Atan2(-facing.X, -facing.Y), 6f);
        }
        if (t is > 60 and < 300 && !_onDeck)
        {
            var at = m.Vehicle.GlobalPosition;
            if (at.Y > VolcanoLayout.RailHeight - 0.6f && VolcanoLayout.OnRail(new System.Numerics.Vector2(at.X, at.Z))) _onDeck = true;
        }
        if (_capture != null && t is 40 or 100 or 160)
            m.GetViewport().GetTexture().GetImage().SavePng($"{_capture}/vulkan_{t:000}.png");
        if (t < 320) return;

        if (!_fireRam) Fail("Magma-Fass gab keinen Feuer-Rammbock");
        if (!_flames) Fail("keine Flammen an der Stoßstange");
        if (!_special) Fail("Piñata hat keine Sonderkarte geladen");
        if (_hpAfterLava >= _hpBeforeLava - 3f) Fail($"Lava kostet kaum HP ({_hpBeforeLava:0} -> {_hpAfterLava:0})");
        if (m.Vehicle.Boosts < 1) Fail("Booster-Pad hat nicht gezündet");
        if (!_onDeck) Fail("Wagen kam nicht auf den Achterbahn-Damm");
        string report = $"biom={NetSession.Biome} props={_propsAtStart} daemme={VolcanoLayout.Rails.Count} pads={_pads} feuer={_fireRam} sonderkarte={_special} lava={_hpBeforeLava:0}->{_hpAfterLava:0} boosts={m.Vehicle.Boosts} damm={_onDeck}";
        if (_error.Length == 0) GD.Print($"VULKAN-TEST OK: {report}");
        else GD.PrintErr($"VULKAN-TEST FEHLER: {_error}. {report}");
        m.GetTree().Quit(_error.Length == 0 ? 0 : 1);
    }
}
