using HarmonyLib;

namespace Graduate.GraduateCode.Cards;

public sealed class LongAppendix() : GraduateCard(0, CardType.Skill, CardRarity.Uncommon)
{
    protected override bool HasEnergyCostX => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(4)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER")];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // Resolve the captured cost once. Each block event gets its own Dexterity modifier.
        int count = ResolveEnergyXValue();
        for (int i = 0; i < count && Owner.Creature.IsAlive; i++)
            await Guard(play, LabState.InHand.Count());
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2);
}

public sealed class RetrospectiveStudy() : GraduateCard(0, CardType.Skill, CardRarity.Rare)
{
    protected override bool HasEnergyCostX => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("RESEARCH")];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        static bool Eligible(CardModel card) => card is ResearchCard && !card.EnergyCost.CostsX;
        var discard = PileType.Discard.GetPile(Owner);
        int space = CardPile.MaxCardsInHand - PileType.Hand.GetPile(Owner).Cards.Count;
        int limit = Math.Min(ResolveEnergyXValue(), Math.Min(space, discard.Cards.Count(Eligible)));
        if (limit <= 0) return;
        var prefs = new CardSelectorPrefs(new LocString("card_selection", "GRADUATE_RETROSPECTIVE"), 0, limit)
            { Cancelable = true };
        var choices = await CardSelectCmd.FromCombatPile(ctx, discard, Owner, prefs, Eligible);
        foreach (var card in choices.ToArray())
        {
            card.EnergyCost.SetThisTurn(0);
            await CardPileCmd.Add(card, PileType.Hand);
        }
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}

// Keep upgrades and deck history on old runs without putting a second model in the reward pool.
[HarmonyPatch(typeof(CardModel), nameof(CardModel.FromSerializable))]
internal static class LegacyGridSearch
{
    [HarmonyPrefix]
    private static void Redirect(SerializableCard save)
    {
        if (save.Id is { Category: "CARD", Entry: "GRADUATE-GRID_SEARCH" })
            save.Id = ModelDb.Card<LongAppendix>().Id;
    }
}
