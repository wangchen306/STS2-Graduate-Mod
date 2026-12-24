using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using MegaCrit.Sts2.Core.Runs;

namespace Graduate.GraduateCode.Research;

internal static class ReportStyle
{
    public static StyleBoxFlat Panel(int margin) => new()
    {
        BgColor = new Color("122834f5"), BorderColor = new Color("d4a86a"),
        BorderWidthBottom = 2, BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2,
        CornerRadiusTopLeft = 10, CornerRadiusTopRight = 10, CornerRadiusBottomLeft = 10, CornerRadiusBottomRight = 10,
        ContentMarginLeft = margin, ContentMarginRight = margin, ContentMarginTop = margin / 2f, ContentMarginBottom = margin / 2f
    };

    public static void Type(Control control, int size, string color)
    {
        control.AddThemeFontOverride("font", new SystemFont
            { FontNames = ["Microsoft YaHei", "Noto Sans CJK SC", "PingFang SC", "SimHei"] });
        control.AddThemeFontSizeOverride("font_size", size);
        control.AddThemeColorOverride("font_color", new Color(color));
    }

    public static string Totals(Journal journal) => string.Join("    ", Enumerable.Range(1, 4)
        .Select(q => $"{" 一二三四"[q]}区 × {journal.Published(q)}"));
}

[HarmonyPatch(typeof(NTopBar), nameof(NTopBar.Initialize))]
internal static class ResearchMeter
{
    [HarmonyPostfix]
    private static void Add(NTopBar __instance, IRunState runState)
    {
        if (LocalContext.GetMe(runState) is not { Character: Scholar } player) return;
        Attach(__instance, player);
    }

    private static string CombatDetails(Experiment fight, Journal journal)
    {
        if (fight.Settled) return "";
        var effects = new List<string>
        {
            $"本回合科研 {fight.ThisTurn} 次，本场科研 {fight.Actions} 次、发表 {fight.Publications} 篇。"
        };
        if (journal.ResearchBonus > 0)
            effects.Add($"本场四区加成剩余 {fight.RemainingBonusActions} 次，每次科研进度 +{journal.ResearchBonus}。");
        if (fight.ExtraPlays > 0) effects.Add($"下一张科研牌额外打出 {fight.ExtraPlays} 次");
        if (fight.NextResearchBonus > 0) effects.Add($"下次科研进度 +{fight.NextResearchBonus}");
        if (fight.DraftDiscount > 0) effects.Add($"下一张初稿减 {fight.DraftDiscount} 费");
        if (fight.ExtensionRequested) effects.Add("回合结束时持有初稿可保留格挡");
        if (fight.AdvanceDebt > 0) effects.Add($"下回合能量 −{fight.AdvanceDebt}");
        return string.Join("\n", effects);
    }

    private static Label Cell(Control parent, string text, string color, int size = 17)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        ReportStyle.Type(label, size, color);
        parent.AddChild(label);
        return label;
    }

    private static string Bonus(Journal j, int tier) => tier switch
    {
        1 => $"每回合多抽 {j.TurnDraw} 张，胜利多得 {j.Gold} 金币",
        2 => $"每回合获得 {j.TurnBlock} 点格挡",
        3 => $"开战力量 +{j.StartingTraining}、敏捷 +{j.StartingTraining}",
        4 => $"前 {Experiment.BonusResearchCount} 次科研每次进度 +{j.ResearchBonus}",
        _ => throw new ArgumentOutOfRangeException(nameof(tier))
    };

    internal static void Attach(Control parent, Player player)
    {
        if (parent.HasNode("GraduateResearch")) return;
        var lab = Lab.For(player);
        var meter = new Label
        {
            Name = "GraduateResearch", MouseFilter = Control.MouseFilterEnum.Stop,
            GrowHorizontal = Control.GrowDirection.Both,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };
        ReportStyle.Type(meter, 19, "ffdda0");
        meter.AddThemeStyleboxOverride("normal", ReportStyle.Panel(9));
        parent.AddChild(meter);
        meter.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        meter.OffsetLeft = -148;
        meter.OffsetRight = 148;
        meter.OffsetTop = 63;
        meter.OffsetBottom = 102;
        ResearchFeedback.Attach(meter, lab);

        // A passive panel keeps the meter as the sole hover target.
        const Control.MouseFilterEnum ignore = Control.MouseFilterEnum.Ignore;
        var panel = new PanelContainer { Name = "PaperEffects", Visible = false, MouseFilter = ignore, ZIndex = 50 };
        panel.AddThemeStyleboxOverride("panel", ReportStyle.Panel(18));
        meter.AddChild(panel);
        var column = new VBoxContainer { MouseFilter = ignore };
        column.AddThemeConstantOverride("separation", 10);
        panel.AddChild(column);
        var grid = new GridContainer { Columns = 4, MouseFilter = ignore };
        grid.AddThemeConstantOverride("h_separation", 22);
        grid.AddThemeConstantOverride("v_separation", 8);
        column.AddChild(grid);
        foreach (string heading in new[] { "论文分区", "每篇效果", "已发表", "本局累计效果" })
            Cell(grid, heading, "ffda91", 18);
        var rows = new List<(int Tier, Label Count, Label Total)>();
        for (int tier = 1; tier <= 4; tier++)
        {
            string Text(string key) => new LocString("static_hover_tips", $"GRADUATE_Q{tier}.{key}").GetFormattedText();
            Cell(grid, Text("title"), "ffedc4");
            Cell(grid, Text("description"), "f7eedf");
            rows.Add((tier, Cell(grid, "", "ffedc4"), Cell(grid, "", "81e1c7")));
        }
        column.AddChild(new HSeparator { MouseFilter = ignore });
        var combat = Cell(column, "", "81e1c7");
        Cell(column, "战胜普通、精英、首领敌人分别获得 1、2、3 点科研进度。\n" +
            "带初稿进入战斗并坚持到胜利可升区。毕业门槛为 6、12、18 分。", "b9cfd5", 16);

        void Center()
        {
            float available = Math.Max(1, meter.GetViewportRect().Size.X - 24);
            float scale = Math.Min(1, available / Math.Max(1, panel.Size.X));
            panel.Scale = Vector2.One * scale;
            panel.Position = new Vector2((meter.Size.X - panel.Size.X * scale) / 2, meter.Size.Y + 6);
        }
        panel.Resized += Center;
        meter.ItemRectChanged += Center;
        void Refresh()
        {
            var j = lab.Record;
            meter.Text = $"科研 {j.Progress}/{Journal.Threshold}   ·   发表 {j.Total} 篇   ·   {j.Score} 分";
            if (!panel.Visible) return;
            foreach (var (tier, count, total) in rows)
            {
                int n = j.Published(tier);
                count.Text = $"{n} 篇";
                total.Text = n == 0 ? "尚未获得" : Bonus(j, tier);
                total.AddThemeColorOverride("font_color", new Color(n == 0 ? "93aab2" : "81e1c7"));
            }
            combat.Text = player.Creature.CombatState == null ? "" : CombatDetails(lab.Fight, j);
            combat.Visible = combat.Text.Length != 0;
            panel.ResetSize();
            Center();
        }
        meter.MouseEntered += () => { panel.Show(); Refresh(); };
        meter.MouseExited += panel.Hide;
        meter.VisibilityChanged += () => { if (!meter.IsVisibleInTree()) panel.Hide(); };
        lab.Changed += Refresh;
        meter.TreeExiting += () => lab.Changed -= Refresh;
        Refresh();
    }
}

[HarmonyPatch(typeof(NGameOverScreen), nameof(NGameOverScreen.AfterOverlayOpened))]
internal static class Graduation
{
    [HarmonyPostfix]
    private static void Show(NGameOverScreen __instance, RunState ____runState, Player ____localPlayer)
    {
        if (____runState.CurrentRoom?.IsVictoryRoom != true || ____localPlayer.Character is not Scholar) return;
        Attach(__instance, ____localPlayer);
    }

    internal static void Attach(Control parent, Player player)
    {
        if (parent.HasNode("Graduation")) return;
        var lab = Lab.For(player);
        var journal = lab.Record;
        var titles = journal.Titles(lab.Deck.Select(c => c.PaperNumber)).ToArray();
        var panel = new PanelContainer { Name = "Graduation" };
        panel.AddThemeStyleboxOverride("panel", ReportStyle.Panel(36));
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 18);
        panel.AddChild(column);
        void Line(string text, int size, string color)
        {
            var label = new Label
            {
                Text = text, HorizontalAlignment = HorizontalAlignment.Center,
                AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(670, 0)
            };
            ReportStyle.Type(label, size, color);
            column.AddChild(label);
        }
        Line($"答辩结果    ·    {journal.Ending}", 38, "ffda91");
        Line($"共发表 {journal.Total} 篇    /    毕业分 {journal.Score}\n{ReportStyle.Totals(journal)}", 23, "81e1c7");
        Line(journal.Message, 25, "f7eedf");
        if (titles.Length != 0) Line(string.Join("   ·   ", titles), 22, "ffda91");
        var close = new Button { Text = "收下通知" };
        ReportStyle.Type(close, 24, "fff2cb");
        close.Pressed += panel.QueueFree;
        column.AddChild(close);
        parent.AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center, Control.LayoutPresetMode.Minsize);
        close.GrabFocus();
    }
}
