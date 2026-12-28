using MegaCrit.Sts2.Core.Combat;

namespace Graduate.GraduateCode.Research;

public sealed partial class GraduateCombat
{
    // Match the exact combat instance, never its template or a later copy.
    private Dictionary<CardModel, int> pendingRehearsals = [];
    private Dictionary<CardModel, int> activeRehearsals = [];

    internal void ClearRehearsals()
    {
        // Run models start as shallow clones. Give each student their own combat state.
        pendingRehearsals = [];
        activeRehearsals = [];
    }

    internal void Rehearse(CardModel attack)
    {
        pendingRehearsals[attack] = pendingRehearsals.GetValueOrDefault(attack) + 1;
        attack.InvokeKeywordsChanged();
    }

    // Retain expires on early departure, independently of any other source of Retain.
    public override bool TryModifyKeywordsInCombat(CardModel card, ISet<CardKeyword> keywords) =>
        pendingRehearsals.ContainsKey(card) && keywords.Add(CardKeyword.Retain);

    private void AdvanceRehearsals()
    {
        activeRehearsals.Clear();
        foreach (var (card, count) in pendingRehearsals)
            if (card.Owner == Student && card.Pile?.Type == PileType.Hand)
                activeRehearsals.Add(card, count);
        pendingRehearsals.Clear();
        foreach (var card in activeRehearsals.Keys) card.InvokeKeywordsChanged();
    }

    public override Task AfterSideTurnEndLate(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Student.Creature))
            activeRehearsals.Clear();
        return Task.CompletedTask;
    }
}
