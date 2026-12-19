using System;
using System.Collections.Generic;
using System.Linq;
using ZweiAmSteuer.Core.Cards;

namespace ZweiAmSteuer.Core.Run;

/// <summary>
/// Einstieg über die ersten drei Schichten (Gutachten 11.12.2026, Punkt 7): Wer neu ist, bekommt nicht alle Systeme
/// in der ersten Runde. Die erste Schicht kennt nur Fahren, Schießen, Kunden, Bimmel, Lieferstopps und Kartenwahl
/// mit Standard- und Duo-Karten. Ab der zweiten kommen Tagesaufträge und Funk-Aufträge der Chefin dazu, ab der
/// dritten Kompromiss- und Sonderkarten. Gezählt werden die Runden im Profil (solo und zu zweit).
/// Wer schon eine Schlusslieferung geschafft hat oder eine höhere Schicht fährt, spielt immer mit allem.
/// Die Bimmel gehört seit dem zweiten ChatGPT-Gutachten (18.12.2026, Punkt 13) schon zur ersten Runde: Sie ist das
/// Markenzeichen des Eiswagens. Online bestimmt das Profil des Hosts die Stufe (Punkt 5, Protokoll 31).
/// </summary>
/// <param name="Stage">1 bis <see cref="FullStage"/>.</param>
/// <param name="Fresh">Die Stufe ist in dieser Runde neu erreicht (für die Ansage, was dazukommt).</param>
public readonly record struct OnboardingRules(int Stage, bool Fresh = false)
{
    /// <summary>Ab dieser Stufe ist alles an.</summary>
    public const int FullStage = 3;

    public static readonly OnboardingRules Full = new(FullStage);

    /// <summary>Stufe für ein Profil mit so vielen fertigen Runden.</summary>
    public static OnboardingRules For(int runsBefore, bool experienced) =>
        experienced ? Full : new(Math.Clamp(runsBefore + 1, 1, FullStage), runsBefore < FullStage);

    public static OnboardingRules For(MetaProfile p, ShiftLevel level) =>
        For(p.Runs, p.ShiftCleared >= 0 || level > ShiftLevel.Early);

    public bool IsFull => Stage >= FullStage;
    /// <summary>Drei Tagesaufträge der Chefin (Sterne).</summary>
    public bool DailyGoals => Stage >= 2;
    /// <summary>Zeitaufträge der Chefin per Funk (Bonus-Kartenwahl).</summary>
    public bool ChefOrders => Stage >= 2;
    public bool CompromiseCards => Stage >= 3;
    /// <summary>Chaotische Sonderkarten (Spezial-Slot, Doppel-Hupe).</summary>
    public bool SpecialCards => Stage >= 3;

    /// <summary>Gilt diese Karte in dieser Stufe als gesperrt?</summary>
    public bool Locks(CardDefinition card) => (card.NeedsChime && !Chime) || card.Kind switch
    {
        CardKind.Compromise => !CompromiseCards,
        CardKind.Special => !SpecialCards,
        _ => false,
    };

    /// <summary>Ids der Karten, die in dieser Stufe nicht angeboten werden.</summary>
    public IEnumerable<string> LockedCards(IEnumerable<CardDefinition> cards)
    {
        var self = this;
        return cards.Where(c => self.Locks(c)).Select(c => c.Id);
    }

    /// <summary>Fürs Netz (Welcome und Snapshot, seit Protokoll 31): Stufe in Bit 0–6, Bit 7 = neu erreicht.</summary>
    public byte ToByte() => (byte)(Math.Clamp(Stage, 1, FullStage) | (Fresh ? 0x80 : 0));

    /// <summary>Gegenstück zu <see cref="ToByte"/>. 0 (unbekannt) gilt als volle Stufe.</summary>
    public static OnboardingRules FromByte(byte b)
    {
        int stage = b & 0x7F;
        return stage == 0 ? Full : new(Math.Clamp(stage, 1, FullStage), (b & 0x80) != 0);
    }

    /// <summary>Was in dieser Stufe neu dazukommt (für die Ansage): Schlüssel in <c>texte.csv</c>, leer = nichts Neues.</summary>
    public string NewSystemsKey => Stage switch
    {
        _ when !Fresh => "",
        1 => "ONBOARDING_1",
        2 => "ONBOARDING_2",
        _ => "ONBOARDING_3",
    };
}
