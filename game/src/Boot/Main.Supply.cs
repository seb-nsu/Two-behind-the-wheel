using System.Linq;
using Godot;
using ZweiAmSteuer.Core.Combat;
using ZweiAmSteuer.Core.Net;
using ZweiAmSteuer.Core.World;
using ZweiAmSteuer.Net;
using ZweiAmSteuer.UI;
using ZweiAmSteuer.World;
using CVec2 = System.Numerics.Vector2;

namespace ZweiAmSteuer.Boot;

/// <summary>
/// Nachschub während der Runde (06.12.2026): zufällige Abwürfe irgendwo auf der Karte und langsames Auffüllen der festen
/// Lagerplätze. Der Host entscheidet und schickt beides als Netz-Ereignis; der Gast baut dieselben Teile in derselben
/// Reihenfolge, damit die Prop-Nummern passen.
/// </summary>
public partial class Main
{
    private readonly SupplyDrops _supply = new();
    private DepotRefill _depotRefill = new(BeachLayout.Depots);
    private DeterministicRandom _supplyRng = new(1);
    private ArenaBuilder? _arena;

    /// <summary>Abwürfe für die Minikarte.</summary>
    public SupplyDrops Supply => _supply;

    private void InitSupply()
    {
        _supplyRng = new DeterministicRandom(NetSession.Seed ^ 0xD20Bu);
        _arena = GetChildren().OfType<ArenaBuilder>().FirstOrDefault();
    }

    private static bool CampingDropFree(CVec2 p) => CampingLayout.OnLane(p) && !CampingLayout.IsReserved(p);

    /// <summary>Host bzw. lokal, nur in der laufenden Runde (nicht im Hof, nicht in Testskripten).</summary>
    private void TickSupply(float dt, CVec2 vehiclePos)
    {
        if (_arena == null || _script != null) return;
        bool camping = NetSession.Biome == BiomeId.Camping;
        if (_supply.Tick(dt, vehiclePos, _combat.ArenaHalfExtent, _supplyRng, camping ? CampingDropFree : BeachLayout.FreeForDrop, camping) is { } drop)
            ApplySupplyDrop(drop);
        if (!camping)
        {
            int i = _depotRefill.Tick(dt, _arena.DepotPresent);
            if (i >= 0) ApplyDepotRefill(i);
        }
    }

    /// <summary>Testskripte: sofort einen Abwurf neben dem Wagen.</summary>
    public void ForceSupplyDrop(CVec2 at, DepotKind kind)
    {
        var drop = new SupplyDrop(at, kind, 3);
        _supply.Receive(drop);
        ApplySupplyDrop(drop);
    }

    private void ApplySupplyDrop(SupplyDrop drop)
    {
        _arena?.DropSupply(drop);
        _hud.Flash(Loc.T("SUPPLY_DROP"), 1.2);
        if (_mode != SessionMode.Host) return;
        _events.Byte((byte)NetEvent.SupplyDrop);
        _events.Pos(drop.Pos);
        _events.Byte((byte)drop.Kind);
        _events.Byte((byte)drop.Count);
        _eventCount++;
    }

    private void ApplyDepotRefill(int i)
    {
        _arena?.RefillDepot(i);
        if (_mode != SessionMode.Host) return;
        _events.Byte((byte)NetEvent.DepotRefill);
        _events.Byte((byte)i);
        _eventCount++;
    }

    /// <summary>Gast: Ereignisse vom Host übernehmen.</summary>
    private void GuestSupplyDrop(CVec2 pos, DepotKind kind, int count)
    {
        var drop = new SupplyDrop(pos, kind, count);
        _supply.Receive(drop);
        _arena?.DropSupply(drop);
        _hud.Flash(Loc.T("SUPPLY_DROP"), 1.2);
    }

    private void GuestDepotRefill(int i) => _arena?.RefillDepot(i);
}
