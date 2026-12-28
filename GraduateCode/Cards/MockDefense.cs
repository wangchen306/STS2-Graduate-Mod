namespace Graduate.GraduateCode.Cards;

public sealed class MockDefense() : GraduateCard(1, CardType.Skill, CardRarity.Uncommon)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Retain)];
    private static bool Eligible(CardModel card) => card.Type == CardType.Attack && !card.EnergyCost.CostsX;
    protected override bool IsPlayable => Owner?.PlayerCombatState?.Hand.Cards.Any(Eligible) == true;

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var attack = await ChooseHand(ctx, "MOCK_DEFENSE", Eligible);
        if (attack != null) LabState.CombatHooks.Rehearse(attack);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
