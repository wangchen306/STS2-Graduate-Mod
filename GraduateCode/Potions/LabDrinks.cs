using MegaCrit.Sts2.Core.Entities.Potions;

namespace Graduate.GraduateCode.Potions;

public sealed class InstantCoffee : GraduatePotion
{
    public override PotionRarity Rarity => PotionRarity.Common;

    protected override async Task OnUse(PlayerChoiceContext ctx, Creature? target)
    {
        for (int i = 0; i < 3 && Owner.Creature.IsAlive; i++)
            await LabState.Research(ctx, 1);
    }
}

public sealed class SeatThermos : GraduatePotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    public override bool PassesCustomUsabilityCheck => base.PassesCustomUsabilityCheck && LabState.InHand.Any();

    protected override async Task OnUse(PlayerChoiceContext ctx, Creature? target)
    {
        int count = LabState.InHand.Count();
        if (count == 0) return;
        var selected = await CardSelectCmd.FromHand(ctx, Owner, new CardSelectorPrefs(SelectionScreenPrompt, 1, count),
            c => c is Manuscript, this);
        var cards = selected.OfType<Manuscript>().ToArray();
        if (cards.Length == 0) return;
        await LabState.Reserve(cards);
        await CardPileCmd.Draw(ctx, cards.Length + 1, Owner);
    }
}

public sealed class MilkTea : GraduatePotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;

    protected override async Task OnUse(PlayerChoiceContext ctx, Creature? target)
    {
        await PlayerCmd.GainEnergy(1, Owner);
        if (LabState.Fight.ThisTurn != 0) return;
        var pool = PileType.Draw.GetPile(Owner).Cards.OfType<ResearchCard>().ToArray();
        if (pool.Length != 0)
            await CardPileCmd.Add(Owner.RunState.Rng.CombatCardSelection.NextItem(pool)!, PileType.Hand);
    }
}

public sealed class DeadlineDrink : GraduatePotion
{
    public override PotionRarity Rarity => PotionRarity.Rare;

    protected override Task OnUse(PlayerChoiceContext ctx, Creature? target) =>
        LabState.Research(ctx, Journal.Threshold - LabState.Record.Progress);
}
