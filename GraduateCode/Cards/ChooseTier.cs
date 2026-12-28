namespace Graduate.GraduateCode.Cards;

public sealed class JournalFinder() : TierCard(1, CardType.Skill, CardRarity.Common)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Draw(ctx, DynamicVars.Cards.IntValue);
        var paper = await LabState.SelectPaper(ctx, this, "CHANGE", _ => true, optional: true);
        if (paper == null) return;
        int tier = await LabState.PickTier(ctx, paper, paper.Tier - 1, paper.Tier + 1);
        await LabState.ChangeTier(ctx, paper.PaperNumber, tier);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class BorrowExperiment() : TierCard(0, CardType.Skill, CardRarity.Uncommon)
{
    private bool CanDonate(Manuscript first) => first.Tier < 4 &&
        LabState.InHand.Any(second => second.Tier > 1 && second.PaperNumber != first.PaperNumber);
    protected override bool IsPlayable => HasPaper(CanDonate);
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var donor = await LabState.SelectPaper(ctx, this, "LOWER", CanDonate);
        if (donor == null) return;
        var recipient = await LabState.SelectPaper(ctx, this, "RAISE",
            m => m.Tier > 1 && m.PaperNumber != donor.PaperNumber);
        if (recipient == null) return;
        await LabState.ChangeTier(ctx, donor.PaperNumber, donor.Tier + 1);
        await LabState.ChangeTier(ctx, recipient.PaperNumber, recipient.Tier - 1);
        await Draw(ctx, DynamicVars.Cards.IntValue);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class GroupVote() : TierCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override bool IsPlayable => HasPaper(_ => true);
    protected override IEnumerable<DynamicVar> CanonicalVars => [Damage(8), new DamageVar("GroupDamage", 11, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var paper = await LabState.SelectPaper(ctx, this, "VOTE", _ => true);
        if (paper == null) return;
        int old = paper.Tier;
        int tier = await LabState.PickTier(ctx, paper, old - 1, old + 1);
        if (!await LabState.ChangeTier(ctx, paper.PaperNumber, tier)) return;
        if (tier < old) await Hit(ctx, play);
        else await HitAll(ctx, play, damage: DynamicVars["GroupDamage"].BaseValue);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["GroupDamage"].UpgradeValueBy(4);
    }
}

public sealed class RankingUpdate() : TierCard(2, CardType.Skill, CardRarity.Rare)
{
    private int direction;
    public override string Title => direction switch { -1 => "全部升区", 1 => "全部降区", _ => base.Title };
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override bool IsPlayable => HasPaper(_ => true);
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(6)];

    protected override void AddExtraArgsToDescription(LocString description)
    {
        description.Add("ShowRaise", direction <= 0);
        description.Add("ShowLower", direction >= 0);
    }

    private RankingUpdate Option(int delta)
    {
        var card = (RankingUpdate)ModelDb.Card<RankingUpdate>().ToMutable();
        card.Owner = Owner;
        card.direction = delta;
        return card;
    }

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var papers = LabState.InHand.DistinctBy(c => c.PaperNumber).ToArray();
        if (papers.Length == 0) return;
        int delta;
        if (papers.All(m => m.Tier == 1)) delta = 1;
        else if (papers.All(m => m.Tier == 4)) delta = -1;
        else
        {
            var selected = await CardSelectCmd.FromSimpleGrid(ctx, [Option(-1), Option(1)], Owner, Selection("DIRECTION"));
            if (selected.FirstOrDefault() is not RankingUpdate choice) return;
            delta = choice.direction;
        }
        int changed = 0;
        foreach (var paper in papers)
            if (await LabState.ChangeTier(ctx, paper.PaperNumber, paper.Tier + delta)) changed++;
        if (delta > 0 && changed > 0)
            await CreatureCmd.GainBlock(Owner.Creature, changed * DynamicVars.Block.BaseValue, ValueProp.Move, play);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
