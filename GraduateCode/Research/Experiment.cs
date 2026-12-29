namespace Graduate.GraduateCode.Research;

public sealed class Experiment
{
    // A free submission is attached to the paper number. The value also grants free revision if upgraded.
    private readonly Dictionary<int, bool> guarantees = [];
    public void Guarantee(int id, bool upgraded) => guarantees[id] = upgraded || guarantees.GetValueOrDefault(id);
    public bool HasGuarantee(int id) => guarantees.ContainsKey(id);
    public bool Redeem(int id) => guarantees.Remove(id, out bool revision) && revision;
    public void ExpireGuarantees() => guarantees.Clear();
    private HashSet<int> carried = [];
    public bool Settled { get; private set; }
    public int Actions { get; private set; }
    public int ThisTurn { get; private set; }
    public bool FirstSubmission { get; set; } = true;
    public bool TomatoReady { get; set; }
    public bool FreePapers { get; set; }
    public int BrushUses { get; set; }
    public int DraftDiscount { get; set; }
    public int ExtraPlays { get; set; }
    public int NextResearchBonus { get; set; }
    public int AdvanceDebt { get; set; }
    public bool ExtensionRequested { get; set; }
    public bool KeepBlock { get; private set; }
    public bool PaperActionThisTurn { get; private set; }
    public int Publications { get; private set; }

    public void Start(Journal journal, IEnumerable<int> drafts, bool boss)
    {
        carried = drafts.ToHashSet();
        if (boss) journal.EnterBoss();
    }

    public void NewTurn(Journal journal)
    {
        ExpireGuarantees();
        ThisTurn = BrushUses = DraftDiscount = ExtraPlays = NextResearchBonus = 0;
        FreePapers = ExtensionRequested = KeepBlock = PaperActionThisTurn = false;
        TomatoReady = journal.Progress >= 9;
    }

    public void EndTurn(bool holdingDraft)
    {
        // Snapshot before flushing. Losing block to damage still reduces the remainder.
        KeepBlock = ExtensionRequested && holdingDraft;
        ExtensionRequested = false;
    }

    public int CollectAdvance()
    {
        int amount = AdvanceDebt;
        AdvanceDebt = 0;
        return amount;
    }

    public bool AdvancePaper(Journal journal, int id, bool submit)
    {
        if (!(submit ? journal.Submit(id) : journal.Publish(id))) return false;
        PaperActionThisTurn = true;
        if (!submit) Publications++;
        return true;
    }

    public List<Paper> Research(Journal journal, int amount)
    {
        int bonus = NextResearchBonus;
        NextResearchBonus = 0;
        Actions++;
        ThisTurn++;
        return journal.AddProgress(amount + bonus);
    }

    public int DriveDraw(bool upgraded, bool manuscriptInHand) =>
        upgraded ? (ThisTurn == 1 ? (manuscriptInHand ? 2 : 1) : 0) : (Actions == 1 ? 1 : 0);

    public List<Paper> Victory(Journal journal, IEnumerable<int> remaining, int report)
    {
        if (Settled) return [];
        Settled = true;
        journal.Polish(remaining.Where(carried.Contains));
        return journal.AddProgress(report);
    }

    public int PaperCost(int cost, bool draft = false) =>
        FreePapers ? 0 : Math.Max(0, cost - BrushUses - (draft ? DraftDiscount : 0));
    public static int BindingCost(int cost, int manuscripts) => Math.Max(0, cost - manuscripts);
}
