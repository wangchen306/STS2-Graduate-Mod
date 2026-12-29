namespace Graduate.GraduateCode.Cards;

public sealed class TrackedChanges() : GraduateCard(1, CardType.Power, CardRarity.Uncommon)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Stacks", 4)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("CHANGE_TIER")];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<TrackedChangesPower>(ctx);
    protected override void OnUpgrade() => DynamicVars["Stacks"].UpgradeValueBy(2);
}

public sealed class DeadlinePressure() : GraduateCard(0, CardType.Power, CardRarity.Rare)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("RESEARCH"), Tip("PAPER")];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var power = await PowerCmd.Apply<DeadlinePressurePower>(ctx, Owner.Creature, 1, Owner.Creature, this);
        if (power != null && IsUpgraded) power.AddDraw();
    }
}

public sealed class ResearchSeries() : GraduateCard(1, CardType.Power, CardRarity.Rare)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("CHANGE_TIER")];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) =>
        PowerCmd.Apply<ResearchSeriesPower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
