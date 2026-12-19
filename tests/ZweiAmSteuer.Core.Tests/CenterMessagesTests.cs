using Xunit;
using ZweiAmSteuer.Core.Run;
using ZweiAmSteuer.Core.Vehicle;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Gutachten 18.12.2026, Punkt 6: nur eine große Meldung in der Mitte, Gefahr vor Bestellung vor Hinweis vor Tipp.</summary>
public class CenterMessagesTests
{
    private static void Run(CenterMessages m, float seconds)
    {
        const float dt = 1f / 60f;
        for (float t = 0; t < seconds - 1e-4f; t += dt) m.Tick(dt);
    }

    [Fact]
    public void Gleicher_Rang_ersetzt_die_laufende()
    {
        var m = new CenterMessages();
        Assert.True(m.Post("Stufe 2", 1.2f));
        Assert.True(m.Post("Karte genommen", 2f));
        Assert.Equal("Karte genommen", m.Text);
        Assert.Equal(0, m.WaitingCount);
    }

    [Fact]
    public void Niedriger_Rang_wartet_bis_die_Mitte_frei_ist()
    {
        var m = new CenterMessages();
        m.Post("Boss!", 2f, MessagePriority.Danger);
        Assert.False(m.Post("Stufe 3", 1.2f));
        Assert.Equal("Boss!", m.Text);
        Assert.Equal(1, m.WaitingCount);
        Run(m, 2.05f);
        Assert.Equal("Stufe 3", m.Text);
        Assert.Equal(MessagePriority.Info, m.Current!.Value.Priority);
        Run(m, 1.25f);
        Assert.Null(m.Current);
    }

    [Fact]
    public void Wartende_kommen_nach_Rang_dran()
    {
        var m = new CenterMessages();
        m.Post("Boss!", 1f, MessagePriority.Danger);
        m.Post("Tipp", 3f, MessagePriority.Tip);
        m.Post("Stufe", 1f, MessagePriority.Info);
        m.Post("Kunde wartet", 1f, MessagePriority.Order);
        Run(m, 1.02f);
        Assert.Equal("Kunde wartet", m.Text);
        Run(m, 1.02f);
        Assert.Equal("Stufe", m.Text);
        Run(m, 1.02f);
        Assert.Equal("Tipp", m.Text);
    }

    [Fact]
    public void Zu_lange_gewartet_verfaellt()
    {
        var m = new CenterMessages();
        m.Post("Gerät getrennt", 999f, MessagePriority.System);
        m.Post("Stufe", 1f, MessagePriority.Info);
        m.Post("Gegner-Tipp", 3f, MessagePriority.Tip);
        Run(m, CenterMessages.MaxWait + 0.1f);
        Assert.Equal(1, m.WaitingCount); // Tipps warten länger
        Run(m, CenterMessages.MaxWaitTip);
        Assert.Equal(0, m.WaitingCount);
    }

    [Fact]
    public void Je_Rang_wartet_nur_die_neueste()
    {
        var m = new CenterMessages();
        m.Post("Boss!", 2f, MessagePriority.Danger);
        m.Post("Stufe 2", 1f);
        m.Post("Stufe 3", 1f);
        Assert.Equal(1, m.WaitingCount);
        Run(m, 2.05f);
        Assert.Equal("Stufe 3", m.Text);
    }

    [Fact]
    public void Verdraengte_Bestellung_stellt_sich_mit_Restzeit_wieder_an()
    {
        var m = new CenterMessages();
        m.Post("Lieferstopp offen", 3.5f, MessagePriority.Order);
        Run(m, 1f);
        Assert.True(m.Post("Rollentausch", 1.8f, MessagePriority.Danger));
        Assert.Equal(1, m.WaitingCount);
        Run(m, 1.82f);
        Assert.Equal("Lieferstopp offen", m.Text);
        Assert.InRange(m.TimeLeft, 2.3f, 2.5f);
    }

    [Fact]
    public void Verdraengter_Hinweis_ist_weg()
    {
        var m = new CenterMessages();
        m.Post("Stufe 4", 3f);
        Run(m, 0.5f);
        m.Post("Boss!", 1f, MessagePriority.Danger);
        Assert.Equal(0, m.WaitingCount);
        Run(m, 1.02f);
        Assert.Null(m.Current);
    }

    [Fact]
    public void Leerer_Text_vom_System_raeumt_alles()
    {
        var m = new CenterMessages();
        CenterMessage? last = new CenterMessage("x", 1f, MessagePriority.Info);
        m.Changed += c => last = c;
        m.Post("Pause", 999f, MessagePriority.System);
        m.Post("Stufe", 1f);
        Assert.False(m.Post("", 0.01f, MessagePriority.System));
        Assert.Null(m.Current);
        Assert.Null(last);
        Assert.Equal(0, m.WaitingCount);
        Assert.False(m.Post("", 1f)); // leer ohne System: nichts passiert
    }

    [Fact]
    public void Karte_wird_mitgegeben()
    {
        var m = new CenterMessages();
        m.Post("Spieler 2 fährt · Spieler 1 schießt", 1.8f, MessagePriority.Danger, card: 1);
        Assert.Equal(1, m.Current!.Value.Card);
        Run(m, 2f);
        Assert.Null(m.Current);
        Assert.Equal(0f, m.TimeLeft);
    }

    [Fact]
    public void Zurueckgezogene_Meldung_macht_Platz_fuer_die_naechste()
    {
        var m = new CenterMessages();
        m.Post("Spieler 1 will tauschen", 1.5f, MessagePriority.Danger);
        m.Post("Stufe 2", 1.2f);
        m.Withdraw("Spieler 1 will tauschen");
        Assert.Equal("Stufe 2", m.Text);
        m.Post("Boss!", 2f, MessagePriority.Danger);
        m.Post("Kunde", 1f, MessagePriority.Order);
        m.Withdraw("Kunde");
        Assert.Equal(0, m.WaitingCount);
        m.Withdraw("gibt es nicht");
        Assert.Equal("Boss!", m.Text);
    }

    [Fact]
    public void Einsteiger_Tipp_haelt_an_solange_eine_Meldung_steht()
    {
        var h = new ShiftHints();
        var s = new HintSignals { Time = 10f, Vehicle = VehicleKind.IceCreamTruck };
        h.Tick(1f / 60f, s);
        Assert.Equal(HintId.Roles, h.Current);
        float left = h.TimeLeft;
        s.MessageShowing = true;
        for (int i = 0; i < 120; i++) h.Tick(1f / 60f, s);
        Assert.Equal(left, h.TimeLeft);
        s.MessageShowing = false;
        h.Tick(1f, s);
        Assert.True(h.TimeLeft < left);
    }

    [Fact]
    public void Kein_neuer_Tipp_waehrend_einer_Meldung()
    {
        var h = new ShiftHints();
        var s = new HintSignals { Time = 10f, Vehicle = VehicleKind.IceCreamTruck, MessageShowing = true };
        h.Tick(1f / 60f, s);
        Assert.Null(h.Current);
        s.MessageShowing = false;
        h.Tick(1f / 60f, s);
        Assert.Equal(HintId.Roles, h.Current);
    }
}
