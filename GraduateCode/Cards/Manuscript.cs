namespace Graduate.GraduateCode.Cards;

public abstract class Manuscript() : GraduateCard(1, CardType.Status, CardRarity.Status)
{
    [SavedProperty] public int PaperNumber { get; set; }
    [SavedProperty] public int Tier { get; set; } = 4;
    public override int MaxUpgradeLevel => 0;
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Innate, CardKeyword.Retain];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip("PAPER"), Tip($"Q{Tier}")];
    protected override CardLocation GetResultLocationForCardPlay() => new(Owner, PileType.None, CardPilePosition.Bottom);
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => LabState.Resolve(ctx, this, play);
}

public sealed class Draft : Manuscript
{
    public override string Title => Tier switch
    {
        1 => "论文最终稿", 2 => "论文精修稿", 3 => "论文修改稿", _ => "论文初稿"
    };
    protected override IEnumerable<DynamicVar> CanonicalVars => [Block(4)];
}

public sealed class Revision : Manuscript
{
    public override string Title => $"论文返修稿 · {(" 一二三四"[Tier])}区";
}
