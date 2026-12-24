namespace Graduate.GraduateCode.Powers;

// The journal and experiment own the counters. These combat powers only present them.
public sealed class ResearchProgressPower : Benefit
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Progress", 0)];
    public override int DisplayAmount => DynamicVars["Progress"].IntValue;

    internal void ShowProgress(int progress)
    {
        DynamicVars["Progress"].BaseValue = progress;
        InvokeDisplayAmountChanged();
    }
}

public sealed class ResearchBonusPower : Benefit
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Remaining", Experiment.BonusResearchCount)];
    internal void ShowRemaining(int remaining) => DynamicVars["Remaining"].BaseValue = remaining;
}

public sealed class ParameterPower : Benefit;

public sealed class SeniorDrivePower : Benefit
{
    public override PowerStackType StackType => PowerStackType.Single;
}

public sealed class LegacyDiskPower : Benefit
{
    public override PowerStackType StackType => PowerStackType.Single;
}
