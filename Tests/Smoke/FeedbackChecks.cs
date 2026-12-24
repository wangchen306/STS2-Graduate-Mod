using Godot;
using Graduate.GraduateCode.Cards;
using Graduate.GraduateCode.Powers;
using Graduate.GraduateCode.Relics;
using Graduate.GraduateCode.Research;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rooms;

internal sealed partial class ExpansionChecks
{
    // TestMode skips rendering inside the game's preview command. Observe the actual deck results it receives.
    private static readonly List<int> PreviewedDrafts=[];
    private static void PreviewIssued(CardPileAddResult result)
    {
        if (result.success && !CombatManager.Instance.IsEnding && result.cardAdded is Draft { Pile.Type: PileType.Deck } draft)
            PreviewedDrafts.Add(draft.PaperNumber);
    }

    private async Task CheckFeedback(Node root)
    {
        var ui=new Control { Size=new Vector2(1920,1080) };
        root.AddChild(ui);
        ResearchMeter.Attach(ui,player);
        var meter=ui.GetNode<Label>("GraduateResearch");
        var errors=new List<string>();
        void Expect(bool ok,string label)
        {
            if (ok) Check(true,label);
            else errors.Add(label);
        }
        PowerModel? Buff(string key) => Self.Powers.FirstOrDefault(p=>p.Id.Entry=="GRADUATE-"+key+"_POWER");
        bool Visible(string key) => Buff(key) is GraduatePower { IsVisible:true, Type:PowerType.Buff, HasSmartDescription:true } p
            && ResourceLoader.Exists(p.CustomPackedIconPath) && ResourceLoader.Exists(p.CustomBigIconPath)
            && !p.Title.GetFormattedText().Contains("MISSING") && p.HoverTips.Any();
        var test=new Harmony("Graduate.Tests.Feedback");
        var preview=typeof(CardCmd).GetMethod(nameof(CardCmd.PreviewCardPileAdd),
            [typeof(CardPileAddResult),typeof(float),typeof(CardPreviewStyle)])!;
        var recorder=AccessTools.Method(typeof(ExpansionChecks),nameof(PreviewIssued));
        test.Patch(preview,prefix:new HarmonyMethod(recorder));
        try
        {
            await RelicCmd.Obtain<SeniorDrive>(player);
            await Reset(10,published:"LL");
            Expect(Visible("SENIOR_DRIVE") && Visible("RESEARCH_PROGRESS") && Buff("RESEARCH_PROGRESS")?.DisplayAmount==10,
                "USB ready and carried progress visible at combat start");
            Expect(Visible("RESEARCH_BONUS") && Buff("RESEARCH_BONUS")?.Amount==2,"two Q4 show bonus of two");
            int flashes=0;
            foreach (var power in Self.Powers.OfType<GraduatePower>()) power.Flashed+=_=>flashes++;
            await Play(await Make<ParameterTweak>());
            Expect(Visible("PARAMETER") && Buff("PARAMETER")?.Amount==2,"one-shot research bonus visible");
            var before=root.GetTree().GetProcessedTweens().ToHashSet();
            await Play(await Make<LabNotes>());
            var toast=meter.GetNodeOrNull<Label>("ProgressGain");
            Expect(toast is {Visible:true,MouseFilter:Control.MouseFilterEnum.Ignore} &&
                toast.Text.Contains("+5") && toast.Text.Contains("+4"),"gain animation includes bonuses across draft rollover");
            var animations=root.GetTree().GetProcessedTweens().Where(t=>!before.Contains(t) && t.IsValid()).ToArray();
            var fill=meter.FindChild("ResearchFill",true,false) as ColorRect;
            foreach (var tween in animations) tween.CustomStep(0.23);
            Expect(fill is {Scale.X:>0.95f},"meter fills before wrapping");
            foreach (var tween in animations) if (tween.IsValid()) tween.CustomStep(2.0);
            Expect(toast is {Visible:false} && fill!=null && Mathf.IsEqualApprox(fill.Scale.X,0.25f),
                "gain fades and meter settles at 3 of 12");
            Expect(Progress==3 && Buff("RESEARCH_PROGRESS")?.DisplayAmount==3 && flashes>=3,
                "progress, Q4 and USB flash with true remainder");
            Expect(Buff("PARAMETER")==null && Buff("SENIOR_DRIVE")==null && Hand.Count==3,
                "USB and parameter disappear after one real draw and one bonus");
            var draft=Hand.OfType<Draft>().Single();
            Expect(PreviewedDrafts.SequenceEqual([3]) && draft.DeckVersion==LabState.Deck.Single(),
                "combat draft previews one permanent deck entry and enters hand once");
            bool Playable(Manuscript card) => card.Type==CardType.Status && card.Rarity==CardRarity.Status &&
                card.Keywords.Contains(CardKeyword.Retain) && card.Keywords.Contains(CardKeyword.Innate) &&
                card.CanPlay() && Cost(card)==1;
            Expect(Playable(draft),"draft is a playable innate retained status");
            await Play(draft);
            var revision=Hand.OfType<Revision>().Single();
            Expect(Playable(revision) && PreviewedDrafts.Count==1,"revision is a playable status without new draft preview");
            await Play(revision);
            Expect(Buff("RESEARCH_BONUS")?.Amount==3 && LabState.Record.Score==3,"published Q4 updates remaining bonus");
            await Hook.AfterEnergyReset(state,player);
            Expect(Buff("SENIOR_DRIVE")==null && Visible("RESEARCH_BONUS"),"new turn keeps Q4 and spent USB");
            await Play(await Make<LabNotes>());
            await Play(await Make<LabNotes>());
            Expect(Progress==11 && Buff("RESEARCH_BONUS")==null,"Q4 disappears after third research");
            await Play(await Make<ParameterTweak>(true));
            await LabState.CombatHooks.AfterSideTurnEnd(_ctx,CombatSide.Player,[Self]);
            Expect(Buff("PARAMETER")==null && Fight.NextResearchBonus==0,"parameter clears as the player turn ends");
            await Hook.AfterEnergyReset(state,player);
            Expect(Buff("PARAMETER")==null,"unused parameter expires");

            await Reset();
            await Play(await Make<NegativeResult>());
            await Play(await Make<CrowdedDesk>());
            await Play(await Make<Reimbursement>());
            int reactive=0;
            foreach (var p in Self.Powers.Where(p=>p is DeskPower or NegativePower or ReimbursementPower))
                p.Flashed+=_=>reactive++;
            await Play(await Make<LabNotes>());
            var saved=await Paper();
            await Self.GetPower<DeskPower>()!.BeforeSideTurnEnd(_ctx,CombatSide.Player,[Self]);
            await Play(saved);
            await Play(Hand.OfType<Revision>().Single());
            Expect(reactive==3,"research, manuscript block and publication buffs each flash on trigger");

            await RelicCmd.Replace(player.GetRelic<SeniorDrive>()!,ModelDb.Relic<LegacyDisk>().ToMutable());
            await Reset(11);
            Expect(Visible("LEGACY_DISK") && Buff("SENIOR_DRIVE")==null,"upgraded disk replaces USB buff");
            await Play(await Make<LabNotes>());
            Expect(Buff("LEGACY_DISK")==null && Hand.Count==3,"disk draws two after draft then disappears");
            await Hook.AfterEnergyReset(state,player);
            Expect(Visible("LEGACY_DISK"),"disk ready again next turn");
            player.RemoveRelicInternal(player.GetRelic<LegacyDisk>()!);
            await Reset(8);
            PreviewedDrafts.Clear();
            await LabState.Overnight();
            Expect(PreviewedDrafts.SequenceEqual([1]) && !Hand.OfType<Draft>().Any(),"rest draft has deck preview only");
            await Reset(11);
            PreviewedDrafts.Clear();
            await LabState.Report(RoomType.Monster);
            Expect(PreviewedDrafts.SequenceEqual([1]) && !Hand.OfType<Draft>().Any(),"victory draft has deck preview only");
            await Reset(11);
            PreviewedDrafts.Clear();
            enemy.SetCurrentHpInternal(0);
            try
            {
                Check(CombatManager.Instance.IsEnding,"lethal action blocks game previews");
                await LabState.Research(_ctx,1);
            }
            finally { enemy.SetCurrentHpInternal(1000); }
            await LabState.Report(RoomType.Monster);
            Expect(PreviewedDrafts.SequenceEqual([1]),"draft earned on lethal hit is previewed after combat");
            await Reset();
            meter.Free();
            ResearchMeter.Attach(ui,player);
            meter=ui.GetNode<Label>("GraduateResearch");
            PreviewedDrafts.Clear();
            await LabState.Research(_ctx,24);
            Expect(PreviewedDrafts.SequenceEqual([1,2]) && Hand.OfType<Draft>().Count()==2,
                "multi-draft action previews each new card exactly once");
            Expect(Buff("RESEARCH_PROGRESS")?.DisplayAmount==0,"exact rollover leaves zero in the progress buff");
            await LabState.Research(_ctx,1);
            var burst=meter.GetNode<Label>("ProgressGain");
            Expect(burst.Visible && burst.Text.Contains("+25") && burst.Text.Contains("初稿 ×2") &&
                Buff("RESEARCH_PROGRESS")?.DisplayAmount==1,"rapid gains share one notice without losing drafts or remainder");
        }
        finally
        {
            test.Unpatch(preview,recorder);
            ui.Free();
        }
        if (errors.Count>0) throw new Exception("research feedback failures "+string.Join(", ",errors));
    }
}
