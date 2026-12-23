namespace Graduate.GraduateCode.Cards;

public sealed class ClearDesk() : GraduateCard(1, CardType.Skill, CardRarity.Common)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(6)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play);
        await Draw(ctx, 2);
        if (PileType.Hand.GetPile(Owner).IsEmpty) return;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.DiscardSelectionPrompt, 1);
        var choices = await CardSelectCmd.FromHandForDiscard(ctx, Owner, prefs, null, this);
        if (choices.FirstOrDefault() is { } selected) await CardCmd.Discard(ctx, selected);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class RollCall() : GraduateCard(1, CardType.Attack, CardRarity.Common, TargetType.RandomEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(4)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var attack = await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play)
            .TargetingRandomOpponents(CombatState!).WithHitCount(2).WithHitFx("vfx/vfx_attack_slash").Execute(ctx);
        var hits = attack.Results.Take(2).Select(group => group.FirstOrDefault()?.Receiver).ToArray();
        if (hits.Length == 2 && hits[0] != null && hits[0] == hits[1])
            await Draw(ctx, 1);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class StipendAdvance() : GraduateCard(0, CardType.Skill, CardRarity.Uncommon)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PlayerCmd.GainEnergy(1, Owner);
        if (!IsUpgraded)
        {
            LabState.Fight.AdvanceDebt++;
            LabState.Update();
        }
    }
}

public sealed class WorkingCode() : GraduateCard(2, CardType.Power, CardRarity.Rare)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [Tip("RESEARCH"), HoverTipFactory.FromKeyword(CardKeyword.Exhaust), HoverTipFactory.FromKeyword(CardKeyword.Ethereal)];
    private static bool Eligible(CardModel c) => c is ResearchCard && !c.EnergyCost.CostsX;
    protected override bool IsPlayable => Owner?.PlayerCombatState?.Hand.Cards.Any(Eligible) == true;

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var chosen = await ChooseHand(ctx, "TEMPLATE", Eligible);
        if (chosen == null) return;
        var power = (WorkingCodePower)ModelDb.Power<WorkingCodePower>().ToMutable();
        power.Remember(chosen);
        await PowerCmd.Apply(ctx, power, Owner.Creature, 1, Owner.Creature, this);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
