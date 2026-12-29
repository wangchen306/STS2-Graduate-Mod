using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Graduate.GraduateCode.Character;
using MegaCrit.Sts2.Core.Commands.Builders;

namespace Graduate.GraduateCode.Cards;

[Pool(typeof(GraduateCardPool))]
public abstract class GraduateCard(int cost, CardType type, CardRarity rarity, TargetType target = TargetType.Self)
    : CustomCardModel(cost, type, rarity, target)
{
    private string Image => Id.Entry.RemovePrefix().ToLowerInvariant() + ".png";
    protected override string PortraitPngPath => "res://Graduate/images/card_portraits/big/" + Image;
    public override string PortraitPath => "res://Graduate/images/card_portraits/" + Image;
    public override string BetaPortraitPath => PortraitPath;
    private protected Lab LabState => Lab.For(Owner);
    protected static DamageVar Damage(int value) => new(value, ValueProp.Move);
    protected static BlockVar Block(int value) => new(value, ValueProp.Move);
    protected static IHoverTip Tip(string key) => new HoverTip(
        new LocString("static_hover_tips", "GRADUATE_" + key + ".title"),
        new LocString("static_hover_tips", "GRADUATE_" + key + ".description"));

    private AttackCommand Attack(decimal? damage) =>
        damage == null && DynamicVars.ContainsKey(CalculatedDamageVar.defaultName)
            ? DamageCmd.Attack(DynamicVars.CalculatedDamage)
            : DamageCmd.Attack(damage ?? DynamicVars.Damage.BaseValue);

    protected Task<AttackCommand> Hit(PlayerChoiceContext ctx, CardPlay play, int hits = 1, decimal? damage = null) =>
        Attack(damage).FromCard(this, play)
            .Targeting(play.Target!).WithHitCount(hits).WithHitFx("vfx/vfx_attack_slash").Execute(ctx);

    protected Task HitAll(PlayerChoiceContext ctx, CardPlay play, int hits = 1, decimal? damage = null) =>
        Attack(damage).FromCard(this, play)
            .TargetingAllOpponents(CombatState!).WithHitCount(hits).WithHitFx("vfx/vfx_attack_blunt").Execute(ctx);

    protected void AddHitPreview(LocString description, decimal hits)
    {
        // Damage modifiers round down separately on each hit.
        description.Add("HitCount", hits);
        description.Add("TotalDamage", decimal.Truncate(DynamicVars.Damage.PreviewValue) * hits);
    }

    protected Task Draw(PlayerChoiceContext ctx, int count) => CardPileCmd.Draw(ctx, count, Owner);

    protected static CardSelectorPrefs Selection(string key, bool optional = false) =>
        new(new LocString("card_selection", "GRADUATE_" + key), optional ? 0 : 1, 1) { Cancelable = optional };

    protected async Task<CardModel?> ChooseHand(PlayerChoiceContext ctx, string key,
        Func<CardModel, bool> eligible, bool optional = false)
    {
        if (!PileType.Hand.GetPile(Owner).Cards.Any(eligible)) return null;
        return (await CardSelectCmd.FromHand(ctx, Owner, Selection(key, optional), eligible, this)).FirstOrDefault();
    }

    protected Task Guard(CardPlay play, int extra = 0) =>
        CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue + extra, ValueProp.Move, play);

    protected Task Buff<T>(PlayerChoiceContext ctx) where T : PowerModel =>
        PowerCmd.Apply<T>(ctx, Owner.Creature, DynamicVars["Stacks"].BaseValue, Owner.Creature, this);

    protected async Task Retrieve(PlayerChoiceContext ctx, bool researchOnly)
    {
        var pile = PileType.Discard.GetPile(Owner);
        bool Eligible(CardModel card) => !researchOnly || card is ResearchCard;
        if (!pile.Cards.Any(Eligible)) return;
        var selection = new CardSelectorPrefs(new LocString("card_selection", "GRADUATE_TOP"), 0, 1)
            { Cancelable = true };
        var card = (await CardSelectCmd.FromCombatPile(ctx, pile, Owner, selection, Eligible)).FirstOrDefault();
        if (card == null) return;
        await CardPileCmd.Add(card, PileType.Draw, CardPilePosition.Top);
    }
}

public abstract class ResearchCard(int cost, CardType type, CardRarity rarity, TargetType target = TargetType.Self)
    : GraduateCard(cost, type, rarity, target)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("RESEARCH")];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await BeforeResearch(ctx, play);
        int written = await LabState.Research(ctx, DynamicVars["Research"].IntValue);
        await AfterResearch(ctx, play, written);
    }
    protected virtual Task BeforeResearch(PlayerChoiceContext ctx, CardPlay play) => Task.CompletedTask;
    protected virtual Task AfterResearch(PlayerChoiceContext ctx, CardPlay play, int written) => Task.CompletedTask;
}
