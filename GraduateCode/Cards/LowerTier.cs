using MegaCrit.Sts2.Core.Models.Powers;

namespace Graduate.GraduateCode.Cards;

public sealed class ShortReport() : TierCard(0, CardType.Skill, CardRarity.Common)
{
    protected override bool IsPlayable => HasPaper(m => m.Tier < 4);
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (await LabState.Shift(ctx, this, 1)) await Draw(ctx, DynamicVars.Cards.IntValue);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class LetItGo() : TierCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(7)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        bool lowered = await LabState.Shift(ctx, this, 1, optional: true);
        await Hit(ctx, play, lowered ? 2 : 1);
        if (lowered) await PlayerCmd.GainEnergy(1, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class SafeJournal() : TierCard(0, CardType.Skill, CardRarity.Common)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override bool IsPlayable => HasPaper(m => m.Tier < 4);
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var paper = await LabState.SelectPaper(ctx, this, "LOWER", m => m.Tier < 4);
        if (paper == null || !await LabState.ChangeTier(ctx, paper.PaperNumber, paper.Tier + 1)) return;
        LabState.Fight.Guarantee(paper.PaperNumber, IsUpgraded);
        LabState.Update();
        await Draw(ctx, 1);
    }
}

public sealed class LowerExpectations() : TierCard(1, CardType.Skill, CardRarity.Uncommon)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(7), new DynamicVar("WeakCount", 1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("CHANGE_TIER"), HoverTipFactory.FromPower<WeakPower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play);
        if (await LabState.Shift(ctx, this, 1, optional: true))
            await PowerCmd.Apply<WeakPower>(ctx, CombatState!.HittableEnemies, DynamicVars["WeakCount"].IntValue,
                Owner.Creature, this);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
        DynamicVars["WeakCount"].UpgradeValueBy(1);
    }
}

public sealed class SplitProject() : ResearchCard(2, CardType.Skill, CardRarity.Rare)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override bool IsPlayable => Owner?.PlayerCombatState != null && LabState.InHand.Any(m => m.Tier <= 2);
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("RESEARCH"), Tip("CHANGE_TIER")];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Research", 6)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (!await LabState.Shift(ctx, this, 2)) return;
        await LabState.Research(ctx, DynamicVars["Research"].IntValue);
        if (Owner.Creature.IsAlive) await LabState.Research(ctx, DynamicVars["Research"].IntValue);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class GraduateFirst() : TierCard(0, CardType.Skill, CardRarity.Rare)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override bool IsPlayable => HasPaper(m => m.Tier < 4);
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var paper = await LabState.SelectPaper(ctx, this, "LOWER", m => m.Tier < 4);
        if (paper == null) return;
        int lost = 4 - paper.Tier;
        if (!await LabState.ChangeTier(ctx, paper.PaperNumber, 4)) return;
        await PlayerCmd.GainEnergy(lost, Owner);
        if (IsUpgraded) await Draw(ctx, lost);
    }
}
