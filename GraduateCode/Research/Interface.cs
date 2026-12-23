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

    private static string CombatDetails(Experiment fight)
    {
        if (fight.Settled) return "";
        var effects = new List<string>();
        if (fight.ExtraPlays > 0) effects.Add($"下一张科研牌额外打出 {fight.ExtraPlays} 次");
        if (fight.NextResearchBonus > 0) effects.Add($"下次科研进度 +{fight.NextResearchBonus}");
        if (fight.DraftDiscount > 0) effects.Add($"下一张初稿减 {fight.DraftDiscount} 费");
        if (fight.ExtensionRequested) effects.Add("回合结束时持有初稿可保留格挡");
        if (fight.AdvanceDebt > 0) effects.Add($"下回合能量 −{fight.AdvanceDebt}");
        return $"本回合科研 {fight.ThisTurn} 次，本场科研 {fight.Actions} 次、发表 {fight.Publications} 篇。\n" +
            (effects.Count == 0 ? "" : string.Join("\n", effects) + "\n");
    }

    internal static void Attach(Control parent, Player player)
    {
        if (parent.HasNode("GraduateResearch")) return;
        var lab = Lab.For(player);
        var meter = new Label
        {
            Name = "GraduateResearch", MouseFilter = Control.MouseFilterEnum.Stop,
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
        void Refresh()
        {
            var j = lab.Record;
            meter.Text = $"科研 {j.Progress}/12   ·   发表 {j.Total} 篇   ·   {j.Score} 分";
            meter.TooltipText = $"{ReportStyle.Totals(j)}\n" +
                CombatDetails(lab.Fight) +
                $"每回合多抽 {j.Published(1)} 张，获得 {j.TurnBlock} 格挡。每场胜利多得 {j.Gold} 金币。\n" +
                $"开战获得 {j.Published(3)} 力量和敏捷。首次科研额外获得 {j.Published(4)} 点进度。\n" +
                "战胜普通、精英、首领敌人分别获得 1、2、3 点周报进度。\n" +
                "带初稿进入战斗并坚持到胜利可升区。毕业门槛为 6、12、18 分。";
        }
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
