using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace Graduate.GraduateCode.Research;

internal sealed partial class Lab
{
    // Keep the numbers outside all combat piles, including exhaust. The deck is authoritative.
    private readonly List<int> reserved = [];

    public async Task Reserve(Manuscript[] cards)
    {
        reserved.AddRange(cards.Select(c => c.PaperNumber));
        await CardPileCmd.RemoveFromCombat(cards);
        Update();
    }

    public async Task ReturnReserved(ICombatState state)
    {
        if (reserved.Count == 0) return;
        int[] ids = reserved.ToArray();
        reserved.Clear();
        foreach (int id in ids)
        {
            if (Deck.FirstOrDefault(c => c.PaperNumber == id) is not { } original) continue;
            var copy = state.CloneCard(original);
            copy.DeckVersion = original;
            // The normal add command sends overflow to discard without triggering a draw.
            await CardPileCmd.Add(copy, PileType.Hand);
        }
        Update();
    }

    public async Task<Manuscript?> SelectPaper(PlayerChoiceContext ctx, AbstractModel source, string prompt,
        Func<Manuscript, bool> filter, bool optional = false)
    {
        if (!InHand.Any(filter)) return null;
        var prefs = new CardSelectorPrefs(new LocString("card_selection", "GRADUATE_" + prompt), optional ? 0 : 1, 1)
            { Cancelable = optional };
        var result = await CardSelectCmd.FromHand(ctx, player, prefs, c => c is Manuscript m && filter(m), source);
        return result.OfType<Manuscript>().FirstOrDefault();
    }

    public async Task<bool> Shift(PlayerChoiceContext ctx, AbstractModel source, int delta, bool optional = false,
        int minTier = 1)
    {
        var paper = await SelectPaper(ctx, source, delta < 0 ? "RAISE" : "LOWER",
            m => m.Tier >= minTier && m.Tier + delta is >= 1 and <= 4, optional);
        return paper != null && await ChangeTier(ctx, paper.PaperNumber, paper.Tier + delta);
    }

    public async Task<int> PickTier(PlayerChoiceContext ctx, Manuscript paper, int first, int second)
    {
        if (first is < 1 or > 4) return second;
        if (second is < 1 or > 4) return first;
        Draft Preview(int tier)
        {
            var draft = (Draft)ModelDb.Card<Draft>().ToMutable();
            draft.Owner = player;
            draft.Tier = tier;
            draft.PaperNumber = paper.PaperNumber;
            return draft;
        }
        var options = new[] { Preview(first), Preview(second) };
        var result = await CardSelectCmd.FromSimpleGrid(ctx, options, player,
            new CardSelectorPrefs(new LocString("card_selection", "GRADUATE_DESTINATION"), 1));
        return result.OfType<Draft>().FirstOrDefault()?.Tier ?? paper.Tier;
    }

    public async Task<bool> ChangeTier(PlayerChoiceContext ctx, int id, int tier)
    {
        var originals = Deck.Where(c => c.PaperNumber == id).ToArray();
        if (originals.Length == 0 || !Record.ChangeTier(id, tier)) return false;
        bool promoted = tier < originals[0].Tier;

        // Preserve the deck slot and identity. Changing tier is neither acquisition nor submission.
        foreach (var original in originals)
        {
            if (original is Draft) original.Tier = tier;
            else
            {
                var fresh = player.RunState.CreateCard<Draft>(player);
                fresh.PaperNumber = id;
                fresh.Tier = tier;
                fresh.FloorAddedToDeck = original.FloorAddedToDeck;
                int slot = player.Deck.Cards.ToList().IndexOf(original);
                original.RemoveFromState();
                player.Deck.AddInternal(fresh, slot);
                player.Deck.InvokeCardAddFinished();
            }
        }

        var deckCard = Deck.First(c => c.PaperNumber == id);
        var copies = player.PlayerCombatState!.AllPiles.Where(p => p.Type != PileType.Play)
            .SelectMany(p => p.Cards).OfType<Manuscript>().Where(c => c.PaperNumber == id).ToArray();
        foreach (var copy in copies)
        {
            if (copy is Draft)
            {
                copy.Tier = tier;
                if (copy.Pile?.Type == PileType.Hand)
                    NCard.FindOnTable(copy)?.UpdateVisuals(PileType.Hand, CardPreviewMode.Normal);
            }
            else
            {
                // Transform in place. Never copy a discounted revision's temporary cost back to a draft.
                var fresh = player.Creature.CombatState!.CloneCard(deckCard);
                fresh.DeckVersion = deckCard;
                await CardCmd.Transform(copy, fresh, CardPreviewStyle.None);
            }
        }
        Update();
        if (player.Creature.GetPower<TrackedChangesPower>() is { } changes)
            await changes.Trigger(ctx, promoted);
        return true;
    }
}
