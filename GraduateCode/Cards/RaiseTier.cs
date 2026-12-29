using MegaCrit.Sts2.Core.Models.Powers;

namespace Graduate.GraduateCode.Cards;

public sealed class ConferenceWater() : GraduateCard(1, CardType.Skill, CardRarity.Common)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER")];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(6), new CalculationExtraVar(3),
        new CalculatedBlockVar(ValueProp.Move).WithMultiplier(static (card, _) =>
            Lab.For(card.Owner).InHand.Select(c => 5 - c.Tier).DefaultIfEmpty().Max())
    ];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) =>
        CreatureCmd.GainBlock(Owner.Creature, DynamicVars.CalculatedBlock.Calculate(null), ValueProp.Move, play);
    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(3);
}

public abstract class TierCard(int cost, CardType type, CardRarity rarity, TargetType target = TargetType.Self)
    : GraduateCard(cost, type, rarity, target)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("CHANGE_TIER")];
    protected bool HasPaper(Func<Manuscript, bool> filter) =>
        Owner?.PlayerCombatState != null && LabState.InHand.Any(filter);
}

public sealed class RedrawFigure() : TierCard(1, CardType.Skill, CardRarity.Common)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(5)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        bool hasQ4 = HasPaper(m => m.Tier == 4);
        await Guard(play);
        if (hasQ4) await LabState.Shift(ctx, this, -1, optional: true, minTier: 4);
        else await Draw(ctx, 1);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class ExtraControl() : TierCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(7)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (LabState.Fight.ThisTurn >= (IsUpgraded ? 1 : 2))
            await LabState.Shift(ctx, this, -1, optional: true);
        await Hit(ctx, play);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class SeniorGuidance() : TierCard(2, CardType.Power, CardRarity.Uncommon)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Stacks", 1)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<GuidancePower>(ctx);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class OvernightPolish() : TierCard(0, CardType.Skill, CardRarity.Uncommon)
{
    protected override bool IsPlayable => HasPaper(m => m.Tier > 1);
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("CHANGE_TIER"), HoverTipFactory.FromPower<TaintedPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Tainted", 3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (!IsPlayable) return;
        await PowerCmd.Apply<TaintedPower>(ctx, Owner.Creature, DynamicVars["Tainted"].BaseValue, Owner.Creature, this);
        if (Owner.Creature.IsAlive) await LabState.Shift(ctx, this, -1);
    }
    protected override void OnUpgrade() => DynamicVars["Tainted"].UpgradeValueBy(-1);
}

public sealed class MajorRevision() : ResearchCard(2, CardType.Skill, CardRarity.Uncommon)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("RESEARCH"), Tip("CHANGE_TIER")];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Research", 2)];
    protected override async Task AfterResearch(PlayerChoiceContext ctx, CardPlay play, int written)
    {
        var paper = await LabState.SelectPaper(ctx, this, "RAISE", m => m.Tier > 1, optional: true);
        if (paper == null) return;
        int tier = await LabState.PickTier(ctx, paper, paper.Tier - 1, paper.Tier - 2);
        await LabState.ChangeTier(ctx, paper.PaperNumber, tier);
    }
    protected override void OnUpgrade() => DynamicVars["Research"].UpgradeValueBy(2);
}

public sealed class AdvisorSignature() : TierCard(3, CardType.Skill, CardRarity.Rare)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override bool IsPlayable => HasPaper(m => m.Tier > 1);
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var paper = await LabState.SelectPaper(ctx, this, "RAISE", m => m.Tier > 1);
        if (paper != null) await LabState.ChangeTier(ctx, paper.PaperNumber, 1);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
