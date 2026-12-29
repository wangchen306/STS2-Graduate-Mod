namespace Graduate.GraduateCode.Powers;

public sealed class TrackedChangesPower : Benefit
{
    internal async Task Trigger(PlayerChoiceContext ctx, bool promoted)
    {
        Flash();
        if (promoted)
            await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
        else if (CombatState.HittableEnemies.Count > 0)
            await CreatureCmd.Damage(ctx, CombatState.HittableEnemies, Amount, ValueProp.Unpowered | ValueProp.IsAoe, Owner);
    }
}

public sealed class DeadlinePressurePower : Benefit
{
    // Each copy grants energy, only upgraded copies add a draw.
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("DrawCount", 0)];
    internal void AddDraw() => DynamicVars["DrawCount"].BaseValue++;

    internal async Task Trigger(PlayerChoiceContext ctx, Player player)
    {
        Flash();
        await PlayerCmd.GainEnergy(Amount, player);
        int draw = DynamicVars["DrawCount"].IntValue;
        if (draw > 0) await CardPileCmd.Draw(ctx, draw, player);
    }
}

public sealed class ResearchSeriesPower : Benefit
{
    internal async Task Trigger(PlayerChoiceContext ctx, Lab lab)
    {
        for (int i = 0; i < Amount; i++)
        {
            var paper = await lab.SelectPaper(ctx, this, "RAISE", m => m.Tier > 1, optional: true);
            if (paper == null || !await lab.ChangeTier(ctx, paper.PaperNumber, paper.Tier - 1)) break;
            if (paper is Revision)
            {
                lab.Fight.Guarantee(paper.PaperNumber, upgraded: false);
                lab.Update();
            }
            Flash();
        }
    }
}
