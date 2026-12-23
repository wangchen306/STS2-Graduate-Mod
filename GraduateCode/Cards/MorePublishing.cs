namespace Graduate.GraduateCode.Cards;

public sealed class ExtraTrial() : ResearchCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(6), new DynamicVar("Research", 2)];
    protected override Task BeforeResearch(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class ReminderMail() : GraduateCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(8)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER")];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play);
        if (LabState.Fight.PaperActionThisTurn) await Draw(ctx, 1);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class SimilarityReport() : GraduateCard(1, CardType.Skill, CardRarity.Common)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(6), new DynamicVar("DrawCount", 1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER")];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play);
        if (LabState.InHand.Any(c => c is Revision)) await Draw(ctx, DynamicVars["DrawCount"].IntValue);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["DrawCount"].UpgradeValueBy(1);
    }
}

public sealed class PreflightCheck() : ResearchCard(1, CardType.Skill, CardRarity.Common)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(5), new DynamicVar("Research", 1)];
    protected override Task BeforeResearch(PlayerChoiceContext ctx, CardPlay play) => Guard(play);
    protected override Task AfterResearch(PlayerChoiceContext ctx, CardPlay play, int written)
    {
        if (written > 0)
        {
            LabState.Fight.DraftDiscount++;
            LabState.Update();
        }
        return Task.CompletedTask;
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class EditorLetter() : GraduateCard(1, CardType.Skill, CardRarity.Uncommon)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("DrawCount", 2)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER")];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Draw(ctx, DynamicVars["DrawCount"].IntValue);
    protected override void OnUpgrade() => DynamicVars["DrawCount"].UpgradeValueBy(1);
}

public sealed class ReviewerTwo() : GraduateCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(10), new DamageVar("ExtraHit", 5, ValueProp.Move)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER")];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        int count = LabState.InHand.Count(c => c is Revision);
        await HitAll(ctx, play);
        if (count > 0 && CombatState is { HittableEnemies.Count: > 0 })
            await HitAll(ctx, play, count, DynamicVars["ExtraHit"].BaseValue);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

public sealed class AcceptanceLetter() : GraduateCard(1, CardType.Power, CardRarity.Uncommon)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Stacks", 1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER")];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<AcceptancePower>(ctx);
    protected override void OnUpgrade() => DynamicVars["Stacks"].UpgradeValueBy(1);
}

public sealed class CollectedWorks() : GraduateCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(14), new DynamicVar("PerPaper", 8)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) =>
        Hit(ctx, play, damage: DynamicVars.Damage.BaseValue + LabState.Fight.Publications * DynamicVars["PerPaper"].BaseValue);
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars["PerPaper"].UpgradeValueBy(2);
    }
}

public sealed class SpecialIssue() : ResearchCard(1, CardType.Skill, CardRarity.Rare)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Research", 4)];
    protected override Task AfterResearch(PlayerChoiceContext ctx, CardPlay play, int written) =>
        written > 0 ? Draw(ctx, 2) : Task.CompletedTask;
    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Retain);
        DynamicVars["Research"].UpgradeValueBy(2);
    }
}
