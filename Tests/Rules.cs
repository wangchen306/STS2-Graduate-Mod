using Graduate.GraduateCode.Research;

int checks = 0;
void Assert(bool ok, string scenario)
{
    if (!ok) throw new Exception(scenario);
    checks++;
}

int Write(Journal j, int tier)
{
    int id = j.AddProgress(12).Single().Number;
    for (int i = 4; i > tier; i--)
    {
        var fight = new Experiment();
        fight.Start(j, [id], false);
        fight.Victory(j, [id], 0);
    }
    Assert(j.Find(id)!.Value.Tier == tier && j.Submit(id), $"Q{tier} submission");
    return id;
}

void Publish(Journal j, int tier)
{
    int id = Write(j, tier);
    Assert(j.Publish(id) && !j.Publish(id) && !j.Submit(id), "one publication per ID");
}

{
    var j = new Journal();
    var f = new Experiment();
    f.Start(j, [], false);
    var written = Enumerable.Range(1, 13).SelectMany(_ => f.Research(j, 2)).ToList();
    Assert(written.Count == 2 && written[0].Number != written[1].Number && j.Progress == 2, "13 x 2");
    Assert(f.ThisTurn == 13 && f.DriveDraw(false, true) == 0, "USB once");
    f.Victory(j, [1, 2], 1);
    Assert(j.Find(1)?.Tier == 4 && j.Progress == 3, "new drafts excluded");
    f.Victory(j, [1, 2], 1);
    Assert(j.Progress == 3, "one report");
    f = new Experiment();
    f.Start(j, [1, 1, 2], false);
    for (int i = 0; i < 8; i++) f.NewTurn(j);
    Assert(j.Submit(2) && !j.Submit(2), "repeated submission");
    f.Victory(j, [1, 2], 2);
    j = Journal.Load(j.Save());
    Assert(j.Find(1)?.Tier == 3 && j.Find(2) == new Paper(2, 4, Stage.Revision), "tier lock after save");
    Assert(j.Publish(2) && !Journal.Load(j.Save()).Publish(2), "replay after load");
}

foreach (var (start, publishFirst, draw, progress) in new[] {
    (0, false, 2, 2), (0, true, 1, 2), (9, false, 2, 11), (9, true, 1, 11) })
{
    var j = new Journal();
    int id = Write(j, 4);
    j.AddProgress(start);
    var f = new Experiment();
    f.Start(j, [], false);
    f.NewTurn(j);
    if (publishFirst) j.Publish(id);
    var generated = f.Research(j, 2);
    Assert(f.DriveDraw(true, !publishFirst || generated.Count > 0) == draw && j.Progress == progress,
        "order of publication and hard disk");
    if (!publishFirst) j.Publish(id);
    f.NewTurn(j);
    int before = j.Progress;
    f.Research(j, 1);
    Assert(j.Progress == (before + 1) % 12 && f.DriveDraw(true, true) == 2 &&
           f.DriveDraw(false, true) == 0, "research independent of Q4 across turns");
}

{
    var f = new Experiment();
    var j = new Journal();
    j.AddProgress(9);
    f.NewTurn(j);
    Assert(f.TomatoReady && f.Research(j, 2).Count == 0 && f.DriveDraw(true, false) == 1, "first screen");
    Assert(f.Research(j, 2).Count == 1 && j.Progress == 1 && f.DriveDraw(true, true) == 0, "second screen");
    f.FreePapers = true;
    Assert(f.PaperCost(2) == 0, "batch");
    f.NewTurn(j);
    Assert(!f.TomatoReady && f.PaperCost(1) == 1, "clear discounts");
    f.BrushUses++;
    Assert(f.PaperCost(1) == 0 && f.PaperCost(0) == 0, "format");
    Assert(Experiment.BindingCost(2, 2) == 0 && Experiment.BindingCost(2, 1) == 1, "binding");
}

{
    var j = new Journal();
    for (int i = 0; i < 2; i++) Publish(j, 4);
    j.AddProgress(10);
    var f = new Experiment();
    f.Start(j, [], false);
    Assert(f.Research(j, 2).Count == 1 && j.Progress == 0 && f.DriveDraw(false, false) == 1, "Q4 overflow");
    f.Research(j, 2);
    f.Victory(j, [], 1);
    Assert(j.Progress == 3, "victory progress ignores Q4");
    f = new Experiment();
    f.Start(j, [], false);
    f.Victory(j, [], 2);
    Assert(j.Progress == 5 && f.Actions == 0, "elite without active research");
    Assert(j.AddProgress(8).Count == 1 && j.Progress == 1, "overnight");
    f = new Experiment();
    foreach (var (amount, expected) in new[] { (1, 2), (3, 5), (2, 7), (1, 8) })
    {
        f.Research(j, amount);
        Assert(j.Progress == expected, "successive triggers");
    }
}

{
    var j = new Journal();
    Publish(j, 2);
    Publish(j, 3);
    int id = Write(j, 4);
    j.EnterBoss();
    Assert(j.Score == 5 && j.Ending == "延期毕业" && j.Titles([id]).Contains("在投也是投"), "pending");
    j.AddProgress(9);
    var before = Journal.Load(j.Save());
    new Experiment().Victory(before, [], 3);
    Assert(before.Score == 5 && before.Ending == "延期毕业", "no score from report");
    j.Publish(id);
    Assert(j.Score == 6 && j.Ending == "顺利毕业" && j.Titles([]).Contains("极限毕业"), "last minute");
    Publish(j, 1);
    Assert(j.Score == 10 && j.Gold == 10 && j.TurnBlock == 4 && j.Titles([]).Contains("全面发展"), "all tiers");
    Publish(j, 3);
    Assert(j.Score == 12 && j.Ending == "优秀毕业生", "excellent");
    Publish(j, 2);
    Publish(j, 2);
    Assert(j.Score == 18 && j.Ending == "直博邀请", "doctorate");
}

{
    var j = new Journal();
    Assert(j.Titles([]).Single() == "零篇一作", "zero");
    for (int i = 0; i < 6; i++) Publish(j, 1);
    j.EnterBoss();
    Assert(j.Score == 24 && j.Titles([]).SequenceEqual(["非一区不投", "科研圣体"]), "parallel titles");
    j = new Journal();
    for (int i = 0; i < 6; i++) Publish(j, 4);
    Assert(j.Titles([]).Contains("积水成塔"), "Q4 only");
    var f = new Experiment();
    f.Research(j, 2);
    Assert(j.Progress == 2 && j.Score == 6 && j.VictoryHeal == 6, "six Q4 grant healing only");
    Assert(new Experiment().Research(j, 36).Count == 3 && j.Progress == 2, "multi-draft overflow");
    Assert(Journal.Load(j.Save()).Save() == j.Save(), "journal roundtrip");
}
{
    var j = Journal.Load("1/0/0/IJJKKKLLLLDH");
    Assert(j.Score == 20 && j.VictoryHeal == 4 && j.StartingTraining == 1 && j.Gold == 20 && j.TurnBlock == 12 &&
        j.Save() == "1/0/0/IJJKKKLLLLDH", "existing saves retain tiers and scores with new bonuses");
    Assert(!j.ChangeTier(1, 2) && !j.ChangeTier(11, 4) && !j.ChangeTier(12, 0) && !j.ChangeTier(13, 1), "invalid changes");
    Assert(j.ChangeTier(11, 2) && j.ChangeTier(12, 1) && !j.Publish(12) &&
        j.Save() == "1/0/0/IJJKKKLLLLBA", "changing tier resets a revision but preserves paper IDs");
    Assert(j.Submit(12) && j.Publish(12) && j.StartingTraining == 2, "re-submit before publishing");
}
{
    var f = new Experiment();
    var j = new Journal();
    Publish(j, 4);
    f.NewTurn(j);
    f.NextResearchBonus = 2;
    f.Research(j, 1);
    Assert(j.Progress == 3 && f.ThisTurn == 1 && f.NextResearchBonus == 0, "one-shot parameter unaffected by Q4");
    f.Research(j, 1);
    f.Research(j, 1);
    Assert(j.Progress == 5 && f.ThisTurn == 3, "parameter applies once across three ticks");
    f.DraftDiscount++;
    Assert(f.PaperCost(1, true) == 0 && f.PaperCost(1) == 1, "draft-only discount");
    f.ExtensionRequested = true;
    f.EndTurn(false);
    Assert(!f.KeepBlock, "submission forfeits extension");
    f.ExtensionRequested = true;
    f.EndTurn(true);
    Assert(f.KeepBlock, "draft present at end");
    f.AdvanceDebt = 2;
    f.ExtraPlays = 1;
    f.NextResearchBonus = 3;
    f.NewTurn(j);
    Assert(f.ExtraPlays == 0 && f.NextResearchBonus == 0 && f.DraftDiscount == 0 && !f.KeepBlock, "effects expire");
    Assert(f.CollectAdvance() == 2 && f.CollectAdvance() == 0, "advance only due once");
    int id = j.AddProgress(12).Single().Number;
    Assert(!f.AdvancePaper(j, id, false) && !f.PaperActionThisTurn, "invalid publication does not enable reminder");
    Assert(f.AdvancePaper(j, id, true) && f.PaperActionThisTurn && f.Publications == 0, "submission enables reminder");
    f.NewTurn(j);
    Assert(!f.PaperActionThisTurn && !f.AdvancePaper(j, id, true) && !f.PaperActionThisTurn, "stale submission");
    Assert(f.AdvancePaper(j, id, false) && f.PaperActionThisTurn && f.Publications == 1, "publication counts once");
    f.NewTurn(j);
    Assert(!f.AdvancePaper(j, id, false) && !f.PaperActionThisTurn && f.Publications == 1, "replay on later turn");
    Assert(new Experiment().Publications == 0 && j.Total == 2, "per-fight count independent of career");
}
{
    var j = Journal.Load("1/0/0/BH");
    var f = new Experiment();
    f.Start(j, [1], false);
    Assert(j.ChangeTier(1, 4) && j.ChangeTier(2, 3), "lower a carried draft and raise a carried revision");
    Assert(j.AddProgress(12).Single().Number == 3 && j.ChangeTier(3, 2), "raise a freshly written paper");
    f.Victory(j, [1, 1, 2, 3], 1);
    Assert(j.Save() == "1/1/0/CCB", "polish only once based on both entry and ending stage");
    f = new Experiment();
    f.Start(j, [1, 2, 3], false);
    Assert(j.ChangeTier(1, 4) && j.Submit(1), "lock deliberate downgrade");
    f.Victory(j, [1, 2, 3], 1);
    Assert(j.Save() == "1/2/0/HBA", "submission prevents natural upgrade");
}
{
    var f = new Experiment();
    f.Guarantee(1, true);
    f.Guarantee(1, false);
    f.Guarantee(2, false);
    Assert(f.HasGuarantee(1) && f.HasGuarantee(2) && !f.HasGuarantee(3), "free submission by ID");
    Assert(f.Redeem(1) && !f.Redeem(1) && !f.HasGuarantee(1), "free revision once");
    Assert(!f.Redeem(2) && !f.HasGuarantee(2), "base guarantee does not grant free revision");
    f.Guarantee(3, true);
    f.NewTurn(new Journal());
    Assert(!f.HasGuarantee(3) && !f.Redeem(3), "all guarantees expire");
}
Console.WriteLine($"PASS {checks} rule checks");
