using ZweiAmSteuer.Core.Combat;

namespace ZweiAmSteuer.Core.Run;

/// <summary>
/// Gegner-Codex der Firmenzentrale (Testrunde 07.12.2026): welche Gegner das Duo schon getroffen hat. Ein Bit je
/// <see cref="EnemyArchetype"/>; der erste Auftritt im Spiel schaltet den vollen Eintrag frei.
/// </summary>
public sealed partial class MetaProfile
{
    /// <summary>Bitmaske der gesehenen Gegnertypen.</summary>
    public int CodexSeen { get; private set; }

    public bool HasSeen(EnemyArchetype t) => (CodexSeen & (1 << (int)t)) != 0;

    /// <summary>Gegner zum ersten Mal gesehen: true, wenn der Eintrag damit neu freigeschaltet ist.</summary>
    public bool MarkSeen(EnemyArchetype t)
    {
        if (HasSeen(t)) return false;
        CodexSeen |= 1 << (int)t;
        return true;
    }

    /// <summary>Wie viele Codex-Einträge offen sind.</summary>
    public int CodexCount
    {
        get
        {
            int n = 0;
            foreach (var t in Bestiary.CodexOrder) if (HasSeen(t)) n++;
            return n;
        }
    }

    private void WriteCodex(System.Collections.Generic.Dictionary<string, int> v) => v["codex_gesehen"] = CodexSeen;

    private void ReadCodex(System.Func<string, int> get)
    {
        int all = 0;
        foreach (var t in Bestiary.CodexOrder) all |= 1 << (int)t;
        CodexSeen = get("codex_gesehen") & all;
    }
}
