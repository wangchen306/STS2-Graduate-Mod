using MegaCrit.Sts2.Core.Models.Powers;

namespace Graduate.GraduateCode.Cards;

public sealed class ParallelTest() : ResearchCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(5), new DynamicVar("Research", 1)];
    protected override Task BeforeResearch(PlayerChoiceContext ctx, CardPlay play) => HitAll(ctx, play);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class PilotStudy() : ResearchCard(1, CardType.Skill, CardRarity.Common)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("DrawCount", 1), new DynamicVar("Research", 1)];
    protected override Task BeforeResearch(PlayerChoiceContext ctx, CardPlay play) =>
        Draw(ctx, DynamicVars["DrawCount"].IntValue + (LabState.Fight.ThisTurn == 0 ? 1 : 0));
    protected override void OnUpgrade() => DynamicVars["DrawCount"].UpgradeValueBy(1);
}

public sealed class Troubleshooting() : GraduateCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(7)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("RESEARCH"), HoverTipFactory.FromPower<WeakPower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        int weak = LabState.Fight.ThisTurn > 0 ? 2 : 1;
        await Hit(ctx, play);
        if (play.Target is { IsAlive: true } target)
            await PowerCmd.Apply<WeakPower>(ctx, target, weak, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class Reproduction() : GraduateCard(1, CardType.Skill, CardRarity.Uncommon)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("RESEARCH")];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        LabState.Fight.ExtraPlays++;
        LabState.Update();
        return Task.CompletedTask;
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class Significance() : GraduateCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(8), new DynamicVar("Threshold", 2)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("RESEARCH"), HoverTipFactory.FromPower<VulnerablePower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (LabState.Fight.ThisTurn >= DynamicVars["Threshold"].IntValue && play.Target is { IsAlive: true } target)
            await PowerCmd.Apply<VulnerablePower>(ctx, target, 2, Owner.Creature, this);
        await Hit(ctx, play);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Threshold"].UpgradeValueBy(-1);
    }
}

public sealed class ParameterTweak() : GraduateCard(0, CardType.Skill, CardRarity.Uncommon)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("ExtraProgress", 2)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("RESEARCH")];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Draw(ctx, 1);
        LabState.Fight.NextResearchBonus += DynamicVars["ExtraProgress"].IntValue;
        await LabState.Buffs.ShowParameter(ctx, this);
        LabState.Update();
    }
    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Retain);
        DynamicVars["ExtraProgress"].UpgradeValueBy(1);
    }
}

public sealed class OvernightRun() : ResearchCard(2, CardType.Skill, CardRarity.Rare)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(8), new DynamicVar("Repeats", 3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play);
        // Every iteration is a separate action for the drive, powers, and third-action effects.
        for (int i = 0; i < DynamicVars["Repeats"].IntValue && Owner.Creature.IsAlive; i++)
            await LabState.Research(ctx, 1);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["Repeats"].UpgradeValueBy(1);
    }
}

public sealed class Automation() : GraduateCard(2, CardType.Power, CardRarity.Rare)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("RESEARCH")];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) =>
        PowerCmd.Apply<LabScriptPower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class GridSearch() : ResearchCard(0, CardType.Attack, CardRarity.Rare, TargetType.RandomEnemy)
{
    protected override bool HasEnergyCostX => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(6)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // Captured X survives extra plays. Energy returned by a script cannot extend this loop.
        int count = ResolveEnergyXValue() + (IsUpgraded ? 1 : 0);
        for (int i = 0; i < count && CombatState is { HittableEnemies.Count: > 0 } state; i++)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play)
                .TargetingRandomOpponents(state).WithHitFx("vfx/vfx_attack_slash").Execute(ctx);
            if (Owner.Creature.IsDead) return;
            await LabState.Research(ctx, 1);
        }
    }
}
