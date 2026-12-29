using MegaCrit.Sts2.Core.Hooks;

namespace Graduate.GraduateCode.Cards;

public sealed class FullCompute() : GraduateCard(0, CardType.Attack, CardRarity.Rare, TargetType.RandomEnemy)
{
    protected override bool HasEnergyCostX => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(8)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("RESEARCH")];
    private int BonusHits => LabState.Fight.Actions / 3;

    protected override void AddExtraArgsToDescription(LocString description)
    {
        int hits = 0;
        if (IsMutable && Owner?.PlayerCombatState != null && CombatState is { } combat)
        {
            // Energy has already been spent when the card is on the table.
            int x = Pile?.Type == PileType.Play ? EnergyCost.CapturedXValue : EnergyCost.GetAmountToSpend();
            hits = Hook.ModifyXValue(combat, this, x) + BonusHits;
        }
        description.Add("HitCount", hits);
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        int hits = ResolveEnergyXValue() + BonusHits;
        if (hits <= 0) return;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play)
            .TargetingRandomOpponents(CombatState!).WithHitCount(hits).WithHitFx("vfx/vfx_attack_slash").Execute(ctx);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class AccumulatedWork() : GraduateCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER")];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(12), new ExtraDamageVar(9),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (card, _) => Lab.For(card.Owner).InHand.Count())
    ];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(4);
        DynamicVars.ExtraDamage.UpgradeValueBy(3);
    }
}

public sealed class AcademicGiant() : GraduateCard(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(18), new ExtraDamageVar(3),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (card, _) => Lab.For(card.Owner).Record.Total)
    ];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => HitAll(ctx, play);
    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(6);
        DynamicVars.ExtraDamage.UpgradeValueBy(1);
    }
}

public sealed class DimensionalStrike() : GraduateCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER")];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(15), new ExtraDamageVar(1),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (card, _) =>
            Lab.For(card.Owner).InHand.Any(m => m.Tier == 1) ? card.DynamicVars.CalculationBase.BaseValue : 0)
    ];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(5);
}

public sealed class FinalDefense() : GraduateCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(4)];
    private int HitCount => IsMutable && Owner?.PlayerCombatState != null ? 1 + LabState.Record.Total : 1;
    protected override void AddExtraArgsToDescription(LocString description) => AddHitPreview(description, HitCount);
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, HitCount);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}
