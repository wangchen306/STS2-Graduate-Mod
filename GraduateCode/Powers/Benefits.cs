using MegaCrit.Sts2.Core.Combat;

namespace Graduate.GraduateCode.Powers;

public abstract class Benefit : GraduatePower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    internal void ShowTrigger() => Flash();
}

public sealed class NegativePower : Benefit;
public sealed class ReimbursementPower : Benefit;

public sealed class DeskPower : Benefit
{
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (Owner.Player is not { } player || !participants.Contains(Owner)) return;
        int count = Lab.For(player).InHand.Count();
        if (count == 0) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount * count, ValueProp.Unpowered, null);
    }
}

public sealed class LabScriptPower : Benefit
{
    internal async Task Trigger(PlayerChoiceContext ctx, Player player)
    {
        Flash();
        await PlayerCmd.GainEnergy(Amount, player);
        await CardPileCmd.Draw(ctx, 2 * Amount, player);
    }
}

public sealed class ExhibitionPower : Benefit
{
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || Owner.Player is not { } player || !participants.Contains(Owner)) return;
        int highest = Lab.For(player).InHand.Select(c => 5 - c.Tier).DefaultIfEmpty().Max();
        if (highest == 0 || CombatState.HittableEnemies.Count == 0) return;
        Flash();
        await CreatureCmd.Damage(ctx, CombatState.HittableEnemies, highest * Amount, ValueProp.Unpowered | ValueProp.IsAoe, Owner);
    }
}

public sealed class AcceptancePower : Benefit
{
    // A base and an upgraded letter each yield six block, but draw different numbers of cards.
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
    internal async Task Trigger(PlayerChoiceContext ctx, Player player)
    {
        Flash();
        await CreatureCmd.GainBlock(Owner, 6, ValueProp.Unpowered, null);
        await CardPileCmd.Draw(ctx, Amount, player);
    }
}

public sealed class WorkingCodePower : Benefit
{
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
    private CardModel? _template;
    private bool _upgraded;

    internal void Remember(CardModel selected)
    {
        _template = selected.CanonicalInstance;
        _upgraded = selected.IsUpgraded;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx, Player player)
    {
        if (player.Creature != Owner || _template == null) return;
        Flash();
        // Rebuild from the base model so temporary costs, afflictions and the deck link are not copied.
        var card = CombatState.CreateCard(_template, player);
        if (_upgraded) CardCmd.Upgrade(card);
        CardCmd.ApplyKeyword(card, CardKeyword.Exhaust, CardKeyword.Ethereal);
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
    }
}
