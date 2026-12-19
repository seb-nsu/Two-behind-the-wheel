using System;
using System.Collections.Generic;

namespace ZweiAmSteuer.Core.Run;

/// <summary>
/// Rang einer großen Meldung in der Bildmitte (ChatGPT-Gutachten 18.12.2026, Punkt 6): Gefahr vor Bestellung vor
/// Hinweis vor Tipp. <see cref="System"/> steht über allem, weil Spieler oder Technik es gerade selbst ausgelöst haben
/// (Pause, Neustart bestätigen, Verbindung, Einstellungen).
/// </summary>
public enum MessagePriority : byte
{
    /// <summary>Erklärung ohne Eile (erster Auftritt eines Gegners, Einstieg).</summary>
    Tip = 0,
    /// <summary>Rückmeldung ohne Handlungsdruck (Stufe, Karte, Requisiten, Sonderkarte).</summary>
    Info = 1,
    /// <summary>Bestellung und Rundenziel (Kunde, Lieferstopp, Schicht, Rollentausch).</summary>
    Order = 2,
    /// <summary>Gefahr oder „jetzt handeln“ (Boss, Schlussbestellung, Tausch-Anfrage, Überstunden).</summary>
    Danger = 3,
    /// <summary>Vom Spieler oder vom System ausgelöst, geht immer sofort.</summary>
    System = 4,
}

/// <summary>
/// Eine Meldung mit Anzeigedauer. <paramref name="Card"/> ≠ 0 heißt: Die Anzeige zeichnet statt des Textes eine eigene
/// Tafel (etwa die Rollenkarte nach dem Dachsprung); <paramref name="Text"/> ist dann die Kurzfassung.
/// </summary>
public readonly record struct CenterMessage(string Text, float Seconds, MessagePriority Priority, int Card = 0);

/// <summary>
/// Regel „nur eine große Meldung in der Mitte“ (Gutachten 18.12.2026, Punkt 6). Eine neue Meldung mit gleichem oder
/// höherem Rang ersetzt die laufende sofort; eine mit niedrigerem Rang wartet, bis die Mitte frei ist. Je Rang wartet
/// höchstens eine (die neueste), und wer zu lange wartet, verfällt, damit keine veralteten Meldungen nachlaufen.
/// Eine verdrängte Bestellung oder Gefahr mit genug Restzeit stellt sich wieder an. Enginefrei, in xUnit getestet.
/// </summary>
public sealed class CenterMessages
{
    /// <summary>So lange darf eine Meldung warten, bevor sie verfällt (Tipps länger, sie veralten langsam).</summary>
    public const float MaxWait = 3f, MaxWaitTip = 8f;
    /// <summary>Verdrängt, aber noch so viel Restzeit: stellt sich wieder an (nur Bestellung und Gefahr).</summary>
    public const float RequeueAbove = 1f;

    private CenterMessage? _current;
    private float _left;
    private readonly (CenterMessage Msg, float Waited)?[] _waiting = new (CenterMessage, float)?[5];

    /// <summary>Was gerade in der Mitte steht, oder null.</summary>
    public CenterMessage? Current => _current;

    /// <summary>Restzeit der laufenden Meldung.</summary>
    public float TimeLeft => _current == null ? 0f : _left;

    /// <summary>Text der laufenden Meldung oder leer.</summary>
    public string Text => _current?.Text ?? "";

    /// <summary>Zahl der wartenden Meldungen.</summary>
    public int WaitingCount
    {
        get
        {
            int n = 0;
            foreach (var w in _waiting) if (w != null) n++;
            return n;
        }
    }

    /// <summary>Die laufende Meldung hat gewechselt (neuer Text, auch leer).</summary>
    public event Action<CenterMessage?>? Changed;

    /// <summary>
    /// Meldung einreichen. Leerer Text mit <see cref="MessagePriority.System"/> räumt die Mitte und alle Wartenden.
    /// Gibt zurück, ob sie sofort steht.
    /// </summary>
    public bool Post(string text, float seconds, MessagePriority priority = MessagePriority.Info, int card = 0)
    {
        if (string.IsNullOrEmpty(text))
        {
            if (priority == MessagePriority.System) Clear();
            return false;
        }
        var msg = new CenterMessage(text, Math.Max(0.05f, seconds), priority, card);
        if (_current is { } cur && priority < cur.Priority)
        {
            _waiting[(int)priority] = (msg, 0f);
            return false;
        }
        // Von höherem Rang verdrängt: Bestellung und Gefahr stellen sich mit ihrer Restzeit wieder an.
        if (_current is { } old && old.Priority < priority && old.Priority >= MessagePriority.Order && _left > RequeueAbove)
            _waiting[(int)old.Priority] ??= (old with { Seconds = _left }, 0f);
        // Gleicher Rang: die neue ersetzt, eine wartende gleichen Rangs ist damit überholt.
        _waiting[(int)priority] = null;
        Show(msg);
        return true;
    }

    /// <summary>
    /// Eine Meldung zurückziehen, die sich erledigt hat (Tausch-Anfrage, sobald der Partner bestätigt). Steht sie gerade,
    /// rückt die nächste Wartende nach; wartet sie, fällt sie heraus.
    /// </summary>
    public void Withdraw(string text)
    {
        for (int i = 0; i < _waiting.Length; i++)
            if (_waiting[i] is { } w && w.Msg.Text == text) _waiting[i] = null;
        if (_current is { } cur && cur.Text == text)
        {
            _left = 0f;
            Tick(0f);
        }
    }

    /// <summary>Mitte und Warteschlange leeren (Endbildschirm, Neustart, Pause zu).</summary>
    public void Clear()
    {
        Array.Clear(_waiting);
        bool had = _current != null;
        _current = null;
        _left = 0f;
        if (had) Changed?.Invoke(null);
    }

    public void Tick(float dt)
    {
        for (int i = 0; i < _waiting.Length; i++)
        {
            if (_waiting[i] is not { } w) continue;
            float waited = w.Waited + dt;
            float limit = i == (int)MessagePriority.Tip ? MaxWaitTip : MaxWait;
            _waiting[i] = waited > limit ? null : (w.Msg, waited);
        }
        if (_current == null) return;
        _left -= dt;
        if (_left > 0f) return;
        _current = null;
        _left = 0f;
        for (int i = _waiting.Length - 1; i >= 0; i--)
        {
            if (_waiting[i] is not { } w) continue;
            _waiting[i] = null;
            Show(w.Msg);
            return;
        }
        Changed?.Invoke(null);
    }

    private void Show(CenterMessage msg)
    {
        _current = msg;
        _left = msg.Seconds;
        Changed?.Invoke(msg);
    }
}
