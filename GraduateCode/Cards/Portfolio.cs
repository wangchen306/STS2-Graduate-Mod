namespace Graduate.GraduateCode.Cards;

public sealed class PaperShield() : GraduateCard(1, CardType.Skill, CardRarity.Common)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(5)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Guard(play, 3 * LabState.InHand.Count());
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class Appendix() : GraduateCard(0, CardType.Skill, CardRarity.Common)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("DrawCount", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (PileType.Hand.GetPile(Owner).IsEmpty) return;
        var prefs = new CardSelectorPrefs(new LocString("card_selection", "GRADUATE_BOTTOM"), 1);
        var card = (await CardSelectCmd.FromHand(ctx, Owner, prefs, c => c != this, this)).FirstOrDefault();
        if (card == null) return;
        await CardPileCmd.Add(card, PileType.Draw, CardPilePosition.Bottom);
        await CardPileCmd.Draw(ctx, DynamicVars["DrawCount"].IntValue + (card is Manuscript ? 1 : 0), Owner);
    }
    protected override void OnUpgrade() => DynamicVars["DrawCount"].UpgradeValueBy(1);
}

public sealed class MagnumOpus() : GraduateCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(5), new ExtraDamageVar(3),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (card, _) =>
            Lab.For(card.Owner).InHand.Select(c => 5 - c.Tier).DefaultIfEmpty().Max())
    ];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) =>
        DamageCmd.Attack(DynamicVars.CalculatedDamage).FromCard(this, play)
            .Targeting(play.Target!).WithHitFx("vfx/vfx_attack_slash").Execute(ctx);
    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(3);
}

public sealed class CrowdedDesk() : GraduateCard(1, CardType.Power, CardRarity.Uncommon)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Stacks", 2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<DeskPower>(ctx);
    protected override void OnUpgrade() => DynamicVars["Stacks"].UpgradeValueBy(1);
}

public sealed class HardBinding() : GraduateCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, damage: Owner.Creature.Block);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
