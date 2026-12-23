namespace Graduate.GraduateCode.Cards;

public sealed class LabStrike() : GraduateCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(6)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class LabDefend() : GraduateCard(1, CardType.Skill, CardRarity.Basic)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(5)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Guard(play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class LiteratureReview() : ResearchCard(1, CardType.Skill, CardRarity.Basic)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(4), new DynamicVar("Research", 2)];
    protected override Task BeforeResearch(PlayerChoiceContext ctx, CardPlay play) => Guard(play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class GroupMeeting() : GraduateCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(6), new DamageVar("Splash", 4, ValueProp.Move)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("RESEARCH")];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play);
        if (LabState.Fight.Actions > 0 && CombatState is { } combat)
            await DamageCmd.Attack(DynamicVars["Splash"].BaseValue).FromCard(this, play)
                .TargetingAllOpponents(combat).WithHitFx("vfx/vfx_attack_blunt").Execute(ctx);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Splash"].UpgradeValueBy(1);
    }
}
