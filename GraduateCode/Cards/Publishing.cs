namespace Graduate.GraduateCode.Cards;

public sealed class FormatBrush() : GraduateCard(0, CardType.Skill, CardRarity.Common)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("DrawCount", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CardPileCmd.Draw(ctx, DynamicVars["DrawCount"].IntValue, Owner);
        LabState.Fight.BrushUses++;
        LabState.Update();
    }
    protected override void OnUpgrade() => DynamicVars["DrawCount"].UpgradeValueBy(1);
}

public sealed class PointByPoint() : GraduateCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(7)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) =>
        Hit(ctx, play, LabState.InHand.Any(c => c is Revision) ? 2 : 1);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class Bulletin() : GraduateCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(7)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class BatchSubmission() : GraduateCard(1, CardType.Skill, CardRarity.Uncommon)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        LabState.Fight.FreePapers = true;
        LabState.Update();
        return Task.CompletedTask;
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class Reimbursement() : GraduateCard(2, CardType.Power, CardRarity.Rare)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Stacks", 2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<ReimbursementPower>(ctx);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
