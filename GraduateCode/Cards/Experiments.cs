namespace Graduate.GraduateCode.Cards;

public sealed class Replicate() : ResearchCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(4), new DynamicVar("Research", 1)];
    protected override Task BeforeResearch(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, 2);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class LabNotes() : ResearchCard(0, CardType.Skill, CardRarity.Common)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Research", 1)];
    protected override async Task BeforeResearch(PlayerChoiceContext ctx, CardPlay play)
    {
        if (LabState.Fight.ThisTurn > 0) await CardPileCmd.Draw(ctx, Owner);
    }
    protected override void OnUpgrade() => DynamicVars["Research"].UpgradeValueBy(1);
}

public sealed class ControlVariables() : GraduateCard(1, CardType.Skill, CardRarity.Common)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(6), new DynamicVar("ExtraBlock", 3)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) =>
        Guard(play, DynamicVars["ExtraBlock"].IntValue * LabState.Fight.ThisTurn);
    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["ExtraBlock"].UpgradeValueBy(2);
    }
}

public sealed class LargeSample() : GraduateCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(3)];
    private int HitCount => IsMutable && Owner?.PlayerCombatState != null ? 1 + LabState.Fight.Actions : 1;

    protected override void AddExtraArgsToDescription(LocString description)
    {
        int hits = HitCount;
        // The game rounds down each hit before applying the next one.
        description.Add("HitCount", hits);
        description.Add("TotalDamage", decimal.Truncate(DynamicVars.Damage.PreviewValue) * hits);
    }

    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, HitCount);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}

public sealed class NegativeResult() : GraduateCard(1, CardType.Power, CardRarity.Uncommon)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Stacks", 2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<NegativePower>(ctx);
    protected override void OnUpgrade() => DynamicVars["Stacks"].UpgradeValueBy(1);
}

public sealed class TraceSource() : GraduateCard(1, CardType.Skill, CardRarity.Common)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(7)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play);
        await Retrieve(ctx, false);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class CrossCitation() : ResearchCard(0, CardType.Skill, CardRarity.Uncommon)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Research", 1)];
    protected override Task BeforeResearch(PlayerChoiceContext ctx, CardPlay play) => Retrieve(ctx, true);
    protected override void OnUpgrade() => DynamicVars["Research"].UpgradeValueBy(1);
}
