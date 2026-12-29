using MegaCrit.Sts2.Core.Models.Powers;

namespace Graduate.GraduateCode.Cards;

public sealed class BruteForce() : GraduateCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(18)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6);
}

public sealed class ScrapEverything() : GraduateCard(2, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(11)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => HitAll(ctx, play);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

public sealed class AdvisorChallenge() : GraduateCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(8), new DynamicVar("VulnerableCount", 1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<VulnerablePower>()];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play);
        if (play.Target is { IsAlive: true } target)
            await PowerCmd.Apply<VulnerablePower>(ctx, target, DynamicVars["VulnerableCount"].IntValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["VulnerableCount"].UpgradeValueBy(1);
    }
}

public sealed class BeatTheDeadline() : ResearchCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(10), new DynamicVar("Research", 3)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target is not { IsAlive: true } target) return;
        var attack = await Hit(ctx, play);
        if (target.IsDead && attack.Results.Any(hit => hit.Any(r => r.Receiver == target && r.WasTargetKilled)))
            await LabState.Research(ctx, DynamicVars["Research"].IntValue);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars["Research"].UpgradeValueBy(1);
    }
}

public sealed class FraudCheck() : GraduateCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<WeakPower>(), HoverTipFactory.FromPower<VulnerablePower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        Damage(9), new CalculationBaseVar(1), new CalculationExtraVar(1),
        new CalculatedVar("PlannedHits").WithMultiplier(static (_, target) =>
            target != null && (target.HasPower<WeakPower>() || target.HasPower<VulnerablePower>()) ? 1 : 0)
    ];

    private CalculatedVar PlannedHits => (CalculatedVar)DynamicVars["PlannedHits"];
    protected override void AddExtraArgsToDescription(LocString description) => AddHitPreview(description, PlannedHits.PreviewValue);
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) =>
        Hit(ctx, play, (int)PlannedHits.Calculate(play.Target));
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}
