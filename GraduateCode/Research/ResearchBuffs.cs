namespace Graduate.GraduateCode.Research;

internal sealed class ResearchBuffs(Player player, Lab lab)
{
    private Creature Student => player.Creature;

    // Sync the display to an absolute value, even when two publications resolve back to back.
    private async Task<T?> Sync<T>(PlayerChoiceContext ctx, int amount, CardModel? source = null) where T : Benefit
    {
        var power = Student.GetPower<T>();
        if (amount <= 0)
        {
            if (power != null) await PowerCmd.Remove(power);
            return null;
        }
        if (power == null) return await PowerCmd.Apply<T>(ctx, Student, amount, Student, source);
        if (power.Amount != amount) power.SetAmount(amount);
        return power;
    }

    public async Task Begin(PlayerChoiceContext ctx)
    {
        var progress = await Sync<ResearchProgressPower>(ctx, 1);
        progress?.ShowProgress(lab.Record.Progress);
        await ShowBonus(ctx);
        await Sync<SeniorDrivePower>(ctx, player.Equipped<SeniorDrive>() != null && player.Equipped<LegacyDisk>() == null ? 1 : 0);
    }

    public async Task NewTurn(PlayerChoiceContext ctx)
    {
        await Sync<ParameterPower>(ctx, 0);
        await Sync<LegacyDiskPower>(ctx, player.Equipped<LegacyDisk>() != null ? 1 : 0);
    }

    public Task ShowParameter(PlayerChoiceContext ctx, CardModel source) =>
        Sync<ParameterPower>(ctx, lab.Fight.NextResearchBonus, source);

    public async Task ShowBonus(PlayerChoiceContext ctx)
    {
        int remaining = lab.Fight.RemainingBonusActions;
        var bonus = await Sync<ResearchBonusPower>(ctx, remaining > 0 ? lab.Record.ResearchBonus : 0);
        bonus?.ShowRemaining(remaining);
    }

    public async Task OnResearch(PlayerChoiceContext ctx)
    {
        var progress = Student.GetPower<ResearchProgressPower>();
        progress?.ShowProgress(lab.Record.Progress);
        progress?.ShowTrigger();
        Student.GetPower<ResearchBonusPower>()?.ShowTrigger();
        await ShowBonus(ctx);
        await Consume(Student.GetPower<ParameterPower>());
    }

    public static async Task Consume(Benefit? power)
    {
        if (power == null) return;
        power.ShowTrigger();
        await PowerCmd.Remove(power);
    }
}
