using MegaCrit.Sts2.Core.Models.Powers;

namespace Graduate.GraduateCode.Cards;

public sealed class SaddleStitch() : GraduateCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(4)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER")];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, 1 + LabState.InHand.Count());
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class ReviseTomorrow() : GraduateCard(1, CardType.Skill, CardRarity.Common)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(7)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER"), HoverTipFactory.FromKeyword(CardKeyword.Retain)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play);
        if (!IsUpgraded && !LabState.InHand.Any(c => c is Draft)) return;
        var card = await ChooseHand(ctx, "RETAIN", c => c is not Manuscript, optional: true);
        if (card != null) CardCmd.ApplySingleTurnRetain(card);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2);
}

public sealed class PosterSession() : GraduateCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(6)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER"), HoverTipFactory.FromPower<WeakPower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await HitAll(ctx, play);
        if (LabState.InHand.Any() && CombatState is { } state)
            await PowerCmd.Apply<WeakPower>(ctx, state.HittableEnemies, 1, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class FigureCaptions() : ResearchCard(1, CardType.Skill, CardRarity.Common)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Research", 1), Block(8), new BlockVar("Fallback", 4, ValueProp.Move)];
    protected override Task AfterResearch(PlayerChoiceContext ctx, CardPlay play, int written) =>
        LabState.InHand.Any(c => c is Draft) ? Guard(play) :
            CreatureCmd.GainBlock(Owner.Creature, DynamicVars["Fallback"].BaseValue, ValueProp.Move, play);
    protected override void OnUpgrade()
    {
        DynamicVars["Research"].UpgradeValueBy(1);
        DynamicVars.Block.UpgradeValueBy(1);
    }
}

public sealed class RestoreBackup() : GraduateCard(0, CardType.Skill, CardRarity.Uncommon)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("DrawCount", 1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER")];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var options = PileType.Draw.GetPile(Owner).Cards.Concat(PileType.Discard.GetPile(Owner).Cards)
            .OfType<Manuscript>().OrderBy(c => c.PaperNumber).ToArray();
        if (options.Length != 0)
        {
            var found = await CardSelectCmd.FromSimpleGrid(ctx, options, Owner, Selection("RESTORE", true));
            if (found.FirstOrDefault() is Manuscript chosen)
                await CardPileCmd.Add(chosen, PileType.Hand);
        }
        await Draw(ctx, DynamicVars["DrawCount"].IntValue);
    }
    protected override void OnUpgrade() => DynamicVars["DrawCount"].UpgradeValueBy(1);
}

public sealed class BottomDrawer() : GraduateCard(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(5), new DamageVar("FollowUp", 7, ValueProp.Move)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER")];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play);
        if (play.Target is not { IsAlive: true }) return;
        var card = await ChooseHand(ctx, "STASH", c => c is Manuscript, optional: true);
        if (card == null) return;
        var moved = await CardPileCmd.Add(card, PileType.Draw, CardPilePosition.Bottom);
        if (moved.success && card.Pile?.Type == PileType.Draw)
            await Hit(ctx, play, damage: DynamicVars["FollowUp"].BaseValue);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["FollowUp"].UpgradeValueBy(3);
    }
}

public sealed class DeepDive() : ResearchCard(1, CardType.Skill, CardRarity.Uncommon)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("DrawCount", 1), new DynamicVar("Research", 2)];
    protected override async Task BeforeResearch(PlayerChoiceContext ctx, CardPlay play)
    {
        if (!LabState.InHand.Any(c => c.Tier <= 2)) return;
        await PlayerCmd.GainEnergy(1, Owner);
        await Draw(ctx, DynamicVars["DrawCount"].IntValue);
    }
    protected override void OnUpgrade()
    {
        RemoveKeyword(CardKeyword.Exhaust);
        AddKeyword(CardKeyword.Retain);
        DynamicVars["DrawCount"].UpgradeValueBy(1);
    }
}

public sealed class ExtensionRequest() : GraduateCard(1, CardType.Skill, CardRarity.Rare)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(7)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER")];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Guard(play);
        LabState.Fight.ExtensionRequested = true;
        LabState.Update();
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class PaperExhibition() : GraduateCard(2, CardType.Power, CardRarity.Rare)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Stacks", 2)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER")];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Buff<ExhibitionPower>(ctx);
    protected override void OnUpgrade() => DynamicVars["Stacks"].UpgradeValueBy(1);
}
