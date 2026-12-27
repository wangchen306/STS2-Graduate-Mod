using MegaCrit.Sts2.Core.Combat;

namespace Graduate.GraduateCode.Powers;

public sealed class GuidancePower : Benefit
{
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || Owner.Player is not { } player || !participants.Contains(Owner)) return;
        for (int i = 0; i < Amount; i++)
        {
            if (!await Lab.For(player).Shift(ctx, this, -1, optional: true, minTier: 3)) break;
            Flash();
        }
    }
}
