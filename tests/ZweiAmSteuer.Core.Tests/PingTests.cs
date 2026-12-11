using System.Linq;
using System.Numerics;
using Xunit;
using ZweiAmSteuer.Core.Input;
using ZweiAmSteuer.Core.Run;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Drei Pings (Lesbarkeit 11.12.2026): einer je Spieler, Sperre, Ablauf, Ziel.</summary>
public class PingTests
{
    [Fact]
    public void Ein_Ping_je_Spieler_der_neue_ersetzt_den_alten()
    {
        var b = new PingBoard();
        Assert.True(b.Add(0, PingKind.Here, new Vector2(1, 2)));
        Assert.True(b.Add(1, PingKind.Danger, new Vector2(3, 4)));
        Assert.Equal(2, b.Active.Count());
        b.Tick(PingBoard.Cooldown + 0.01f);
        Assert.True(b.Add(0, PingKind.Fuel, new Vector2(5, 6)));
        Assert.Equal(PingKind.Fuel, b.Of(0)!.Value.Kind);
        Assert.Equal(new Vector2(5, 6), b.Of(0)!.Value.Pos);
        Assert.Equal(2, b.Active.Count());
        Assert.Equal(3, b.Seq);
    }

    [Fact]
    public void Sperre_verhindert_Dauerfeuer()
    {
        var b = new PingBoard();
        Assert.True(b.Add(0, PingKind.Here, Vector2.Zero));
        Assert.False(b.Add(0, PingKind.Danger, Vector2.Zero));
        Assert.Equal(PingKind.Here, b.Of(0)!.Value.Kind);
        b.Tick(PingBoard.Cooldown + 0.01f);
        Assert.True(b.Add(0, PingKind.Danger, Vector2.Zero));
    }

    [Fact]
    public void Ping_laeuft_ab()
    {
        var b = new PingBoard();
        b.Add(1, PingKind.Danger, Vector2.One);
        for (int i = 0; i < 60 * 3; i++) b.Tick(1f / 60f);
        Assert.NotNull(b.Of(1));
        Assert.InRange(b.Of(1)!.Value.Age, 2.9f, 3.1f);
        for (int i = 0; i < 70; i++) b.Tick(1f / 60f);
        Assert.Null(b.Of(1));
        Assert.Empty(b.Active);
    }

    [Fact]
    public void Ungueltige_Pings_werden_abgelehnt()
    {
        var b = new PingBoard();
        Assert.False(b.Add(2, PingKind.Here, Vector2.Zero));
        Assert.False(b.Add(-1, PingKind.Here, Vector2.Zero));
        Assert.False(b.Add(0, PingKind.None, Vector2.Zero));
        Assert.False(b.Add(0, PingKind.Here, new Vector2(float.NaN, 0f)));
        b.Apply(5, PingKind.Here, Vector2.Zero);
        Assert.Empty(b.Active);
        Assert.Null(b.Of(7));
    }

    [Fact]
    public void Gast_uebernimmt_ohne_Sperre_und_Clear_leert()
    {
        var b = new PingBoard();
        b.Apply(0, PingKind.Here, Vector2.One);
        b.Apply(0, PingKind.Fuel, Vector2.UnitX);
        Assert.Equal(PingKind.Fuel, b.Of(0)!.Value.Kind);
        Assert.Equal(2, b.Seq);
        b.Clear();
        Assert.Empty(b.Active);
        Assert.True(b.Add(0, PingKind.Here, Vector2.Zero));
    }

    [Fact]
    public void Ziel_Schuetze_zielt_Fahrer_markiert_vorn_Tanken_zum_Kanister()
    {
        var aim = new Vector2(10, 20);
        var car = new Vector2(100, 100);
        var fwd = new Vector2(0, -2);
        Assert.Equal(aim, PingBoard.Target(PingKind.Danger, true, aim, car, fwd, null));
        var ahead = PingBoard.Target(PingKind.Here, false, aim, car, fwd, null, 10f);
        Assert.Equal(new Vector2(100, 90), ahead);
        var fuel = new Vector2(-5, 7);
        Assert.Equal(fuel, PingBoard.Target(PingKind.Fuel, false, aim, car, fwd, fuel));
        Assert.Equal(aim, PingBoard.Target(PingKind.Fuel, true, aim, car, fwd, null));
        // Ohne Richtung: nach vorn (−Z).
        Assert.Equal(new Vector2(100, 78), PingBoard.Target(PingKind.Here, false, aim, car, Vector2.Zero, null));
    }

    [Fact]
    public void Pings_haben_eigene_Tasten_im_Paket()
    {
        var p = new PlayerInputPacket { Buttons = InputButtons.Ping | InputButtons.PingDanger | InputButtons.PingFuel };
        var buf = new byte[PlayerInputPacket.SerializedSize];
        p.WriteTo(buf);
        var back = PlayerInputPacket.ReadFrom(buf);
        Assert.True(back.Has(InputButtons.Ping));
        Assert.True(back.Has(InputButtons.PingDanger));
        Assert.True(back.Has(InputButtons.PingFuel));
        Assert.Equal(PingKind.Here, PingInput.Kind(InputButtons.Ping));
        Assert.Equal(PingKind.Danger, PingInput.Kind(InputButtons.PingDanger));
        Assert.Equal(PingKind.Fuel, PingInput.Kind(InputButtons.PingFuel));
        Assert.Equal(PingKind.None, PingInput.Kind(InputButtons.Horn));
        // Flanke: nur beim Drücken, nicht beim Halten.
        Assert.Equal(PingKind.Danger, PingInput.Pressed(InputButtons.PingDanger, InputButtons.None));
        Assert.Equal(PingKind.None, PingInput.Pressed(InputButtons.PingDanger, InputButtons.PingDanger));
    }
}
