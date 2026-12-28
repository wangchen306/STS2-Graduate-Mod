using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;

namespace Graduate.GraduateCode.Cards;

public sealed class MachineTime() : ResearchCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(4), new DynamicVar("Research", 1)];

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // Started entries already include this exact play. Replays have their own entries.
        var first = CombatManager.Instance.History.CardPlaysStarted
            .FirstOrDefault(e => e.CardPlay.Player == Owner && e.HappenedThisTurn(CombatState));
        if (first?.CardPlay == play) await LabState.Research(ctx, DynamicVars["Research"].IntValue);
        await Hit(ctx, play);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Research"].UpgradeValueBy(1);
    }
}

public sealed class MidtermCheck() : GraduateCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(5), new ExtraDamageVar(1),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (card, _) => Lab.For(card.Owner).Record.Progress)
    ];

    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) =>
        DamageCmd.Attack(DynamicVars.CalculatedDamage).FromCard(this, play)
            .Targeting(play.Target!).WithHitFx("vfx/vfx_attack_slash").Execute(ctx);

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(3);
}

public sealed class DoubleBlindReview() : GraduateCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(6)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER")];

    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        bool both = LabState.InHand.Any(m => m is Draft) && LabState.InHand.Any(m => m is Revision);
        return HitAll(ctx, play, both ? 2 : 1);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class ReverseDefense() : GraduateCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        Damage(5), new CalculationBaseVar(1), new CalculationExtraVar(1),
        new CalculatedVar("PlannedHits").WithMultiplier(IncomingHits)
    ];

    private CalculatedVar PlannedHits => (CalculatedVar)DynamicVars["PlannedHits"];

    private static decimal IncomingHits(CardModel card, Creature? target)
    {
        // MonsterModel.PerformMove targets the player creatures in its combat.
        if (target?.Monster is not { } monster || target.Side != CombatSide.Enemy ||
            target.CombatState?.PlayerCreatures.Contains(card.Owner.Creature) != true) return 0;
        return monster.NextMove.Intents.OfType<AttackIntent>().Sum(intent => intent.Repeats);
    }

    protected override void AddExtraArgsToDescription(LocString description)
    {
        decimal hits = PlannedHits.PreviewValue;
        description.Add("HitCount", hits);
        description.Add("TotalDamage", decimal.Truncate(DynamicVars.Damage.PreviewValue) * hits);
    }

    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) =>
        Hit(ctx, play, (int)PlannedHits.Calculate(play.Target));

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}
