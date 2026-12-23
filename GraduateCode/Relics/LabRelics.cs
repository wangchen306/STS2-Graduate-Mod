namespace Graduate.GraduateCode.Relics;

public sealed class SeniorDrive : GraduateRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<LegacyDisk>();
}

public sealed class LegacyDisk : GraduateRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
}

public sealed class MultiPipette : GraduateRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;
    public override bool ShowCounter => true;
    public override int DisplayAmount => IsMutable && Owner?.PlayerCombatState != null ? Lab.For(Owner).Fight.Actions % 3 : 0;
    internal void Refresh() => InvokeDisplayAmountChanged();
    public override Task BeforeCombatStart()
    {
        Refresh();
        return Task.CompletedTask;
    }
}

public sealed class TomatoClock : GraduateRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;
}

public sealed class RedPen : GraduateRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
}

public sealed class RemoteAccess : GraduateRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
    private bool used;
    private HashSet<CardModel>? eligible;

    public override Task BeforeCombatStart()
    {
        used = false;
        eligible = null;
        return Task.CompletedTask;
    }

    public override void ModifyShuffleOrder(Player player, List<CardModel> cards, bool isInitialShuffle)
    {
        if (player != Owner || used || isInitialShuffle) return;
        var discard = PileType.Discard.GetPile(player);
        if (discard.IsEmpty) return;
        used = true;
        eligible = discard.Cards.Where(c => c is ResearchCard).ToHashSet();
    }

    public override async Task AfterShuffle(PlayerChoiceContext ctx, Player shuffler)
    {
        if (shuffler != Owner || eligible == null) return;
        var choices = eligible;
        eligible = null;
        if (choices.Count == 0) return;
        var pile = PileType.Draw.GetPile(Owner);
        var prefs = new CardSelectorPrefs(new LocString("card_selection", "GRADUATE_TOP"), 0, 1) { Cancelable = true };
        var card = (await CardSelectCmd.FromCombatPile(ctx, pile, Owner, prefs, choices.Contains)).FirstOrDefault();
        if (card == null) return;
        Flash();
        pile.MoveToTopInternal(card);
    }
}

public sealed class CitationManager : GraduateRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    private bool shuffling;

    public override Task BeforeCombatStart()
    {
        shuffling = false;
        return Task.CompletedTask;
    }

    public override void ModifyShuffleOrder(Player player, List<CardModel> cards, bool isInitialShuffle)
    {
        if (player == Owner) shuffling = !isInitialShuffle;
    }

    public override Task AfterShuffle(PlayerChoiceContext ctx, Player shuffler)
    {
        if (shuffler == Owner) shuffling = false;
        return Task.CompletedTask;
    }

    // Detect the actual transfer so cards from other pools can trigger the relic too.
    public override async Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (shuffling || oldPileType != PileType.Discard || card.Owner != Owner ||
            Owner.PlayerCombatState is not { } combat || combat.PlayPile.IsEmpty ||
            combat.DrawPile.Cards.FirstOrDefault() != card) return;
        Flash();
        await CardPileCmd.Draw(new BlockingPlayerChoiceContext(), Owner);
    }
}

public sealed class SecondMonitor : GraduateRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    private bool used;
    public override Task BeforeCombatStart()
    {
        used = false;
        return Task.CompletedTask;
    }
    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card.Owner == Owner && card is ResearchCard && !used ? playCount + 1 : playCount;

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        used = true;
        Flash();
        return Task.CompletedTask;
    }
}

public sealed class LabPass : GraduateRelic
{
    public override RelicRarity Rarity => RelicRarity.Shop;
}
