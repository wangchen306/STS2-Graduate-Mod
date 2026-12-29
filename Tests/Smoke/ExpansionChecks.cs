using Godot;
using System.Reflection;
using Graduate.GraduateCode.Cards;
using Graduate.GraduateCode.Powers;
using Graduate.GraduateCode.Relics;
using Graduate.GraduateCode.Research;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using Vulnerable = MegaCrit.Sts2.Core.Models.Powers.VulnerablePower;
using Weak = MegaCrit.Sts2.Core.Models.Powers.WeakPower;

// Runs at the end of the existing offline TestMode battle. Reset the board between examples
// while retaining the game's card models, commands, target selection, cost and turn hooks.
internal sealed partial class ExpansionChecks(Player player, CombatState state, Creature enemy)
{
    private readonly BlockingPlayerChoiceContext _ctx = new();
    private readonly HashSet<(Type, bool)> _played = [];
    private Lab LabState => Lab.For(player);
    private Experiment Fight => LabState.Fight;
    private PlayerCombatState Board => player.PlayerCombatState!;
    private Creature Self => player.Creature;
    private int Energy => Board.Energy;
    private IReadOnlyList<CardModel> Hand => Board.Hand.Cards;
    private int Progress => LabState.Record.Progress;
    private static int Cost(CardModel card) => card.EnergyCost.GetWithModifiers(CostModifiers.All);
    private static void Check(bool ok, string label)
    {
        if (!ok) throw new Exception(label);
        GD.Print("PASS ", label);
    }

    public async Task Run(Node root)
    {
        foreach (var r in player.Relics.ToArray()) player.RemoveRelicInternal(r);
        await CheckFeedback(root);
        foreach (bool plus in new[] { false, true })
        {
            await BalanceChecks(plus);
            await Experiments(plus);
            await Portfolio(plus);
            await Publishing(plus);
            await Support(plus);
        }
        await TierAndPotionChecks();
        await Version052Checks();
        await Version053Checks();
        await AttackChecks();
        await MockDefenseChecks();
        await EdgeCases();
        await Combinations();
        var additions = new Type[] {
            typeof(ParallelTest),typeof(PilotStudy),typeof(Troubleshooting),typeof(Reproduction),typeof(Significance),
            typeof(ParameterTweak),typeof(OvernightRun),typeof(Automation),
            typeof(SaddleStitch),typeof(ReviseTomorrow),typeof(PosterSession),typeof(FigureCaptions),
            typeof(RestoreBackup),typeof(BottomDrawer),typeof(DeepDive),typeof(ExtensionRequest),typeof(PaperExhibition),
            typeof(ExtraTrial),typeof(ReminderMail),typeof(SimilarityReport),typeof(PreflightCheck),typeof(EditorLetter),
            typeof(ReviewerTwo),typeof(AcceptanceLetter),typeof(CollectedWorks),typeof(SpecialIssue),
            typeof(ClearDesk),typeof(RollCall),typeof(StipendAdvance),typeof(WorkingCode),
            typeof(MachineTime),typeof(MidtermCheck),typeof(DoubleBlindReview),typeof(ReverseDefense),typeof(MockDefense),
            typeof(LongAppendix),typeof(RetrospectiveStudy),typeof(TrackedChanges),typeof(DeadlinePressure),typeof(ResearchSeries),
            typeof(BruteForce),typeof(ScrapEverything),typeof(AdvisorChallenge),typeof(BeatTheDeadline),typeof(FraudCheck),
            typeof(FullCompute),typeof(AccumulatedWork),typeof(AcademicGiant),typeof(DimensionalStrike),typeof(FinalDefense)
        };
        Check(additions.Distinct().Count() == 50 && additions.All(t => _played.Contains((t,false)) && _played.Contains((t,true))),
            "played all 50 listed expansion cards in both base and upgraded form");
    }

    private async Task Reset(int progress = 0, int energy = 10, string published = "")
    {
        foreach (var creature in new[] {Self,enemy})
        {
            foreach (var power in creature.Powers.ToArray()) await PowerCmd.Remove(power);
            creature.LoseBlockInternal(creature.Block);
        }
        enemy.SetMaxHpInternal(1000);
        enemy.SetCurrentHpInternal(1000);
        await CardPileCmd.RemoveFromCombat(Board.AllCards.ToArray(), true);
        var papers = player.Deck.Cards.OfType<Manuscript>().Cast<CardModel>().ToArray();
        if (papers.Length > 0) await CardPileCmd.RemoveFromDeck(papers, false);
        LabState.Record = Journal.Load("1/0/0/"+published);
        LabState.Record.AddProgress(progress);
        await Hook.BeforeCombatStart(player.RunState, state);
        await Hook.AfterEnergyReset(state, player);
        await PlayerCmd.SetEnergy(energy, player);
        for (int i=0; i<12; i++) await Make<LabStrike>(pile:PileType.Draw);
    }

    private async Task<T> Make<T>(bool plus = false, PileType pile = PileType.Hand) where T : CardModel
    {
        var card = state.CreateCard<T>(player);
        if (plus) CardCmd.Upgrade(card);
        await CardPileCmd.AddGeneratedCardToCombat(card, pile, player);
        return card;
    }

    private async Task<Draft> Paper(int tier = 4)
    {
        int id = LabState.Record.AddProgress(12).Single().Number;
        for (int i=tier;i<4;i++) LabState.Record.Polish([id]);
        var original = player.RunState.CreateCard<Draft>(player);
        original.PaperNumber = id;
        original.Tier = tier;
        await CardPileCmd.Add(original, PileType.Deck, skipVisuals:true);
        var draft = (Draft)state.CloneCard(original);
        draft.DeckVersion = original;
        await CardPileCmd.AddGeneratedCardToCombat(draft, PileType.Hand, player);
        return draft;
    }

    private async Task Play(CardModel card, Creature? selected = null)
    {
        if (card.Pile?.Type != PileType.Hand || !card.EnergyCost.CostsX && Energy < Cost(card))
            throw new Exception($"cannot play {card.Title}, pile {card.Pile?.Type}, energy {Energy}");
        var (spent, stars) = await card.SpendResources();
        var info = new ResourceInfo {EnergySpent=spent,EnergyValue=spent,StarsSpent=stars,StarValue=stars};
        var target = card.TargetType == TargetType.AnyEnemy ? selected ?? enemy : null;
        await card.OnPlayWrapper(_ctx, target, true, info, true);
        _played.Add((card.GetType(),card.IsUpgraded));
    }

    private async Task BalanceChecks(bool plus)
    {
        await Reset();
        var dive=await Make<DeepDive>(plus);
        Check(!dive.Keywords.Contains(CardKeyword.Retain) && dive.Keywords.Contains(CardKeyword.Exhaust)==!plus &&
            !dive.GetDescriptionForPile(PileType.Hand).Contains("保留"),"deep dive never retains and only base exhausts "+plus);
        await Play(dive);
        Check(Hand.Count==0 && Energy==9 && Progress==2 &&
            dive.Pile?.Type==(plus?PileType.Discard:PileType.Exhaust), $"deep dive with no paper {plus}");
        await Paper(1);
        await Play(await Make<DeepDive>(plus));
        Check(Hand.Count==(plus?3:2) && Energy==9 && Progress==4, $"deep dive Q1 refunds and draws {plus}");

        await Reset();
        int damage=plus?4:3;
        int block=plus?8:6;
        await Play(await Make<LargeSample>(plus));
        await Play(await Make<ControlVariables>(plus));
        Check(1000-enemy.CurrentHp==damage && Self.Block==block,$"base sample and control without research {plus}");
        await Play(await Make<LabNotes>());
        await Play(await Make<LabNotes>());
        await Play(await Make<ControlVariables>(plus));
        Check(Self.Block==2*block+2*(plus?5:3),$"control variables scales per action {plus}");
        await Hook.AfterEnergyReset(state,player);
        await Play(await Make<LabNotes>());
        var before=Self.Block;
        await Play(await Make<ControlVariables>(plus));
        await Play(await Make<LargeSample>(plus));
        Check(Self.Block-before==block+(plus?5:3) && 1000-enemy.CurrentHp==5*damage,
            $"control counts one this turn, sample counts three this combat {plus}");

        await Reset();
        var sample=await Make<LargeSample>(plus);
        string SamplePreview(bool aiming)
        {
            var target=aiming?enemy:null;
            sample.UpdateDynamicVarPreview(CardPreviewMode.Normal,target,sample.DynamicVars);
            string text=sample.GetDescriptionForPile(PileType.Hand,target);
            return System.Text.RegularExpressions.Regex.Replace(text,@"\[[^\]]+\]","").Split('\n').Last();
        }
        string Summary(int hit,int count) => $"当前 {hit} × {count}，共 {hit*count} 点伤害。";
        Check(SamplePreview(false)==Summary(damage,1),"sample preview before research "+plus);
        await LabState.Research(_ctx,6);
        await Hook.AfterEnergyReset(state,player);
        await LabState.Research(_ctx,1);
        Check(SamplePreview(false)==Summary(damage,3),"sample preview counts actions across turns, not progress "+plus);
        await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>(_ctx,Self,2,Self,null);
        await PowerCmd.Apply<Vulnerable>(_ctx,enemy,1,Self,null);
        int perHit=(damage+2)*3/2;
        Check(SamplePreview(true)==Summary(perHit,3) && SamplePreview(false)==Summary(damage+2,3),
            "sample rounds each hit and refreshes when target changes "+plus);
        await Play(sample);
        Check(1000-enemy.CurrentHp==perHit*3 && !ModelDb.Card<LargeSample>().GetDescriptionForPile(PileType.None).Contains('\n'),
            "sample actual damage matches preview and catalog omits total "+plus);

        await Reset();
        var opus=await Make<MagnumOpus>(plus);
        string Preview()
        {
            opus.UpdateDynamicVarPreview(CardPreviewMode.Normal,enemy,opus.DynamicVars);
            string text=opus.GetDescriptionForPile(PileType.Hand,enemy);
            return System.Text.RegularExpressions.Regex.Replace(text,@"\[[^\]]+\]","");
        }
        int basis=plus?8:5;
        Check(Preview().EndsWith($"\n造成 {basis} 点伤害。"),$"magnum opus combat preview with no paper {plus}");
        await Paper(4);
        Check(Preview().EndsWith($"\n造成 {basis+3} 点伤害。"),$"magnum opus Q4 preview {plus}");
        var best=await Paper(1);
        await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>(_ctx,Self,2,Self,null);
        Check(Preview().EndsWith($"\n造成 {basis+14} 点伤害。"),$"magnum opus highest tier and strength {plus}");
        await CardPileCmd.Add(best,PileType.Discard);
        Check(Preview().EndsWith($"\n造成 {basis+5} 点伤害。"),$"magnum opus updates when best paper leaves {plus}");
        await PowerCmd.Apply<Vulnerable>(_ctx,enemy,1,Self,null);
        int expected=(basis+5)*3/2;
        Check(Preview().EndsWith($"\n造成 {expected} 点伤害。"),$"magnum opus targets vulnerable enemy {plus}");
        await Play(opus);
        Check(1000-enemy.CurrentHp==expected && !ModelDb.Card<MagnumOpus>().GetDescriptionForPile(PileType.None).Contains('\n'),
            $"magnum opus actual damage matches preview and catalog omits preview {plus}");
    }

    private async Task Experiments(bool plus)
    {
        await Reset();
        await Play(await Make<PilotStudy>(plus));
        Check(Hand.Count == (plus?3:2) && Progress == 1, $"pilot first draw {plus}");
        await Play(await Make<PilotStudy>(plus));
        Check(Hand.Count == (plus?5:3) && Progress == 2, $"pilot subsequent draw {plus}");
        await Play(await Make<ParallelTest>(plus));
        Check(1000-enemy.CurrentHp == (plus?8:5) && Fight.ThisTurn == 3, $"parallel test {plus}");
        await Play(await Make<Troubleshooting>(plus));
        Check(enemy.GetPowerAmount<Weak>()==2 && 1000-enemy.CurrentHp == (plus?18:12), $"weak after research {plus}");
        await Reset();
        await Play(await Make<Troubleshooting>(plus));
        Check(enemy.GetPowerAmount<Weak>()==1, $"weak without research {plus}");
        await Play(await Make<LiteratureReview>());
        int hp=enemy.CurrentHp;
        await Play(await Make<Significance>(plus));
        Check(enemy.GetPowerAmount<Vulnerable>()==(plus?2:0) && hp-enemy.CurrentHp==(plus?15:8), $"vulnerable before hit {plus}");

        await Reset();
        var tweak=await Make<ParameterTweak>(plus);
        Check(tweak.Keywords.Contains(CardKeyword.Retain)==plus, $"tweak retain {plus}");
        await Play(tweak);
        await Play(await Make<Automation>(plus));
        int energy=Energy;
        await Play(await Make<OvernightRun>(plus));
        Check(Progress==(plus?7:5) && Fight.ThisTurn==(plus?4:3) && Self.Block==(plus?10:8)
            && Hand.Count==3 && Energy==energy-1, $"tweak, overnight and script {plus}");
        await Play(await Make<OvernightRun>(plus));
        Check(Hand.Count==3 && Energy==energy-3 && Fight.ThisTurn==(plus?8:6), $"script only on the third tick {plus}");
        await Hook.AfterEnergyReset(state,player);
        await Play(await Make<OvernightRun>(plus));
        Check(Energy==energy-4, $"script resets on next turn {plus}");

        await Reset(energy:4);
        await Play(await Make<Reproduction>(plus));
        await Play(await Make<LabDefend>());
        Check(Fight.ExtraPlays==1 && Energy==(plus?3:2), $"reproduction waits for research {plus}");
        await Play(await Make<ExtraTrial>(plus));
        Check(Progress==4 && Fight.ExtraPlays==0 && Fight.ThisTurn==2 && 1000-enemy.CurrentHp==(plus?42:32) && Energy==(plus?1:0),
            $"extra trial replay {plus}");
    }

    private async Task Portfolio(bool plus)
    {
        await Reset();
        var strike=await Make<LabStrike>();
        await Play(await Make<ReviseTomorrow>(plus));
        Check(strike.ShouldRetainThisTurn==plus && Self.Block==(plus?9:7), $"revise without manuscript {plus}");
        await Reset();
        var manuscript=await Paper(2);
        strike=await Make<LabStrike>();
        await Play(await Make<ReviseTomorrow>(plus));
        Check(strike.ShouldRetainThisTurn, $"temporary retain with a draft {plus}");
        await Play(await Make<SaddleStitch>(plus));
        Check(1000-enemy.CurrentHp==(plus?12:8), $"stitch two hits {plus}");
        int hp=enemy.CurrentHp;
        await Play(await Make<BottomDrawer>(plus));
        Check(Board.DrawPile.Cards.Last()==manuscript && hp-enemy.CurrentHp==(plus?17:12), $"bottom and hit {plus}");
        await Play(await Make<RestoreBackup>(plus));
        Check(Hand.Contains(manuscript) && Hand.Count==(plus?4:3) && manuscript.Tier==2,
            $"restore moves the same manuscript before draw {plus}");
        int energy=Energy;
        var dive=await Make<DeepDive>(plus);
        await Play(dive);
        Check(Energy==energy && Progress==2 && !dive.Keywords.Contains(CardKeyword.Retain)
            && dive.Pile?.Type==(plus?PileType.Discard:PileType.Exhaust)
            && Hand.Count==(plus?6:4), $"deep dive at Q2 {plus}");
        await CardPileCmd.Add(manuscript,PileType.Discard);
        await Play(await Make<RestoreBackup>(plus));
        Check(Hand.Contains(manuscript) && LabState.Deck.Count()==1, $"restore from discard {plus}");
        await Reset();
        await Play(await Make<FigureCaptions>(plus));
        Check(Self.Block==4 && Progress==(plus?2:1), $"captions without draft {plus}");
        await Reset(11);
        await Play(await Make<FigureCaptions>(plus));
        Check(Self.Block==(plus?9:8) && Hand.OfType<Draft>().Count()==1, $"captions checks after research {plus}");
        await Play(await Make<PosterSession>(plus));
        Check(1000-enemy.CurrentHp==(plus?9:6) && enemy.GetPowerAmount<Weak>()==1, $"poster with manuscript {plus}");

        await Reset(energy:3);
        var high=await Paper(2);
        await Play(await Make<ExtensionRequest>(plus));
        await Play(await Make<PaperShield>(plus));
        await Play(await Make<HardBinding>(plus));
        Check(Energy==(plus?2:0) && Self.Block==(plus?18:15) && 1000-enemy.CurrentHp==Self.Block,
            $"extension, shield and binding {plus}");
        await Hook.BeforeSideTurnEnd(state,CombatSide.Player,[Self]);
        Self.LoseBlockInternal(12);
        Board.IncrementTurnNumber();
        await Self.AfterTurnStart(CombatSide.Player);
        Check(Self.Block==(plus?6:3), $"extension carries only the remainder {plus}");
        Board.ResetEnergy();
        await Hook.AfterEnergyReset(state,player);
        await Play(await Make<ExtensionRequest>(plus));
        await Play(high);
        await Hook.BeforeSideTurnEnd(state,CombatSide.Player,[Self]);
        await Self.AfterTurnStart(CombatSide.Player);
        Check(Self.Block==0, $"revision does not qualify for extension {plus}");

        await Reset();
        await Play(await Make<PaperExhibition>(plus));
        Check(Energy==8, $"exhibition cost {plus}");
        var nextEnemy=state.CreateCreature(ModelDb.Monster<BigDummy>().ToMutable(),CombatSide.Enemy,null);
        state.AddCreature(nextEnemy);
        hp=nextEnemy.CurrentHp;
        await Hook.BeforeSideTurnEnd(state,CombatSide.Player,[Self]);
        Check(enemy.CurrentHp==1000 && nextEnemy.CurrentHp==hp, $"empty exhibition {plus}");
        await Paper(4);
        await Play(await Paper(1));
        await Hook.BeforeSideTurnEnd(state,CombatSide.Player,[Self]);
        int exhibition=plus?12:8;
        Check(enemy.CurrentHp==1000-exhibition && nextEnemy.CurrentHp==hp-exhibition, $"highest tier exhibition hits all {plus}");
        await Play(await Make<ParallelTest>(plus));
        await Play(await Make<PosterSession>(plus));
        Check(nextEnemy.CurrentHp==hp-exhibition-(plus?17:11) && nextEnemy.GetPowerAmount<Weak>()==1,
            $"parallel and poster hit second target {plus}");
        state.RemoveCreature(nextEnemy);
    }

    private async Task Publishing(bool plus)
    {
        await Reset(11,3);
        await Play(await Make<PreflightCheck>(plus));
        var draft=Hand.OfType<Draft>().Single();
        Check(Cost(draft)==0, $"preflight makes next draft free {plus}");
        await Play(draft);
        var revision=Hand.OfType<Revision>().Single();
        Check(Cost(revision)==1, $"preflight spent {plus}");
        await Play(await Make<PointByPoint>(plus));
        await Play(revision);
        Check(Energy==0 && Self.Block==(plus?12:9) && 1000-enemy.CurrentHp==(plus?20:14) && Fight.Publications==1,
            $"one manuscript from 11 progress {plus}");
        await Reset();
        await Play(await Make<ReminderMail>(plus));
        Check(Hand.Count==0 && 1000-enemy.CurrentHp==(plus?14:10), $"reminder before submission {plus}");
        var editor=await Make<EditorLetter>(plus);
        Check(Cost(editor)==1 && editor.Keywords.Contains(CardKeyword.Retain), $"editor before submission {plus}");
        await Play(await Paper());
        revision=Hand.OfType<Revision>().Single();
        Check(Cost(editor)==0, $"editor free while holding revision {plus}");
        await Play(await Make<ReminderMail>(plus));
        Check(Hand.Count==3, $"reminder after submission {plus}");
        await Play(editor);
        Check(Hand.Count==(plus?5:4) && editor.Pile?.Type==PileType.Exhaust, $"editor draws and exhausts {plus}");
        await Play(await Make<SimilarityReport>(plus));
        Check(Self.Block==(plus?12:10) && Hand.Count==(plus?7:6), $"similarity with revision {plus}");
        await Play(revision);
        await Hook.AfterEnergyReset(state,player);
        int before=Hand.Count;
        await Play(await Make<ReminderMail>(plus));
        Check(Hand.Count==before && Fight.Publications==1, $"reminder expires but publication remains {plus}");
        await Reset(energy:3);
        var a=await Paper();
        var b=await Paper();
        var news=await Make<Bulletin>(plus);
        await Play(news);
        await Play(await Make<BatchSubmission>(true));
        await Play(a);
        await Play(b);
        var revisions=Hand.OfType<Revision>().ToArray();
        await Play(await Make<ReviewerTwo>(plus));
        foreach (var item in revisions)
        {
            await Play(item);
            await Play(news);
        }
        Check(1000-enemy.CurrentHp==(plus?54:41) && Fight.Publications==2 && Energy==0 && Self.Block==8,
            $"two manuscripts, reviewer, three bulletins {plus}");
        await Hook.AfterEnergyReset(state,player);
        Board.ResetEnergy();
        int hp=enemy.CurrentHp;
        await Play(await Make<CollectedWorks>(plus));
        Check(hp-enemy.CurrentHp==(plus?38:30), $"collected works counts this combat {plus}");
        await Reset();
        await Play(await Make<AcceptanceLetter>(plus));
        await Play(await Paper());
        revision=Hand.OfType<Revision>().Single();
        var clone=revision.CreateClone();
        await CardPileCmd.AddGeneratedCardToCombat(clone,PileType.Hand,player);
        Check(Self.Block==4 && Hand.Count==2, $"no acceptance on submission {plus}");
        await Play(clone);
        Check(Self.Block==10 && Hand.Count==(plus?2:1) && Fight.Publications==1 && !Hand.OfType<Revision>().Any(),
            $"acceptance on successful publication only {plus}");
        await Reset(6);
        var issue=await Make<SpecialIssue>(plus);
        await Play(issue);
        Check(Hand.Count==(plus?3:0) && Progress==(plus?0:10) && issue.Pile?.Type==PileType.Exhaust
            && issue.Keywords.Contains(CardKeyword.Retain)==plus, $"special issue conditional draw {plus}");
    }

    private async Task Support(bool plus)
    {
        await Reset();
        await Play(await Make<ClearDesk>(plus));
        Check(Self.Block==(plus?9:6) && Hand.Count==1 && Board.DiscardPile.Cards.OfType<LabStrike>().Count()==1,
            $"clear desk draws two discards one {plus}");
        await Play(await Make<RollCall>(plus));
        Check(1000-enemy.CurrentHp==(plus?12:8) && Hand.Count==2, $"roll call on one enemy {plus}");
        await Reset(energy:0);
        var stipend=await Make<StipendAdvance>(plus);
        await Play(stipend);
        Check(Energy==1 && stipend.Pile?.Type==PileType.Exhaust, $"stipend now {plus}");
        Board.ResetEnergy();
        await Hook.AfterEnergyReset(state,player);
        Check(Energy==(plus?3:2), $"stipend following turn {plus}");
        Board.ResetEnergy();
        await Hook.AfterEnergyReset(state,player);
        Check(Energy==3, $"stipend penalty paid once {plus}");
        await Reset(energy:4);
        var code=await Make<WorkingCode>(plus);
        await Make<LongAppendix>();
        Check(!code.CanPlay(), $"X cannot be a template {plus}");
        var template=await Make<ExtraTrial>(plus);
        template.EnergyCost.SetThisTurn(0);
        Check(code.CanPlay(), $"non-X template selectable {plus}");
        await Play(code);
        Check(Energy==(plus?3:2) && Hand.Count==2, $"code cost, no immediate extra copy {plus}");
        if (!plus) CardCmd.Upgrade(template);
        await Hook.AfterPlayerTurnStart(state,_ctx,player);
        var copy=Hand.OfType<ExtraTrial>().Single(c=>c!=template);
        Check(copy.IsUpgraded==plus && Cost(copy)==2 && copy.DeckVersion==null &&
            copy.Keywords.Contains(CardKeyword.Ethereal) && copy.Keywords.Contains(CardKeyword.Exhaust),
            $"template snapshot, no transient cost {plus}");
        await Play(copy);
        Check(copy.Pile?.Type==PileType.Exhaust && Hand.Contains(template) && template.Keywords.Count==0
            && player.Deck.Cards.Count==10 && Progress==2, $"template copy exhausts, original unchanged {plus}");
    }

    private async Task EdgeCases()
    {
        await Reset();
        var original=await Paper(1);
        CardCmd.Upgrade(original);
        CardCmd.Upgrade(original.DeckVersion!);
        Check(!original.IsUpgraded && !original.DeckVersion!.IsUpgraded &&
            original.Keywords.Contains(CardKeyword.Innate) && original.Keywords.Contains(CardKeyword.Retain),
            "a polished draft rejects actual upgrade commands in hand and deck");
        await Play(original);
        var reply=Hand.OfType<Revision>().Single();
        CardCmd.Upgrade(reply);
        CardCmd.Upgrade(reply.DeckVersion!);
        Check(!reply.IsUpgraded && !reply.DeckVersion!.IsUpgraded && Self.Block==4 && reply.Tier==1,
            "revision rejects upgrade and submission still blocks four");
        await Play(reply);
        Check(Hand.Count==0 && LabState.Record.Score==4, "no hypothetical upgrade draw on publication");

        await Reset(11);
        await Play(await Paper());
        var old=Hand.OfType<Revision>().Single();
        await Play(await Make<PreflightCheck>());
        var fresh=Hand.OfType<Draft>().Single();
        Check(Cost(fresh)==0 && Cost(old)==1,"preflight does not discount previous revision");
        await Play(old);
        Check(Cost(fresh)==0,"playing a revision preserves the draft discount");
        await Hook.AfterEnergyReset(state,player);
        Check(Cost(fresh)==1, "unused draft discount expires");
        await Play(await Make<PreflightCheck>());
        Check(Cost(fresh)==1,"preflight without new manuscript has no discount");

        await Reset();
        Fight.NextResearchBonus=18;
        await Play(await Make<SpecialIssue>(true));
        Check(Hand.OfType<Draft>().Count()==2 && Hand.Count==4 && Progress==0 && Fight.ThisTurn==1,
            "two drafts from one research still draw two only once");
        await Reset();
        Fight.NextResearchBonus=23;
        for(int i=0;i<CardPile.MaxCardsInHand-1;i++) await Make<LabDefend>();
        await Play(await Make<PreflightCheck>());
        var overflow=Board.DiscardPile.Cards.OfType<Draft>().Single();
        Check(Hand.Count==CardPile.MaxCardsInHand && Fight.DraftDiscount==1 && LabState.Deck.Count()==2,
            "full hand keeps second manuscript in discard and grants one discount");
        await CardPileCmd.Add(Hand.OfType<LabDefend>().Take(4).ToArray(),PileType.Discard);
        await Play(await Make<RestoreBackup>());
        Check(Hand.Contains(overflow) && Hand.OfType<Manuscript>().Select(m=>m.PaperNumber).Distinct().Count()==2,
            "restore the overflow draft without changing its number");

        await Reset();
        var note=await Paper(3);
        try
        {
            ChooseFirst.DeclineOptional=true;
            await Play(await Make<BottomDrawer>(true));
            Check(Hand.Contains(note) && enemy.CurrentHp==993, "declined stash does not hit twice");
            await CardPileCmd.Add(note,PileType.Discard);
            await Play(await Make<RestoreBackup>(true));
            Check(note.Pile?.Type==PileType.Discard && Hand.Count==2, "declined backup still draws");
            var other=Hand.First();
            await Play(await Make<ReviseTomorrow>(true));
            Check(!other.ShouldRetainThisTurn, "decline retaining a card");
        }
        finally { ChooseFirst.DeclineOptional=false; }

        await Reset();
        await Play(await Make<PosterSession>());
        Check(enemy.GetPowerAmount<Weak>()==0, "no poster weak without a manuscript");
        await Play(await Make<SimilarityReport>());
        Check(Self.Block==6 && Hand.Count==0, "no extra draw without revision");
        await Paper(3);
        int energy=Energy;
        await Play(await Make<DeepDive>());
        Check(Energy==energy-1 && Progress==2 && Hand.Count==1, "low tier deep dive neither refunds nor draws");

        await Reset();
        await Play(await Make<SpecialIssue>());
        await Play(await Make<SpecialIssue>());
        await Play(await Make<Significance>());
        Check(enemy.CurrentHp==988 && enemy.GetPowerAmount<Vulnerable>()==2, "base significance threshold reached");
        await Reset(energy:4);
        await Play(await Make<Automation>(true));
        var appendix=await Make<LongAppendix>();
        appendix.ExtraReplayThisTurn=1;
        await Play(appendix);
        Check(Energy==0 && Fight.ThisTurn==0 && Hand.Count==0 && Self.Block==24,
            "replaying appendix retains X without triggering research or automation");

        await Reset();
        var second=state.CreateCreature(ModelDb.Monster<BigDummy>().ToMutable(), CombatSide.Enemy,null);
        state.AddCreature(second);
        second.SetMaxHpInternal(1000);
        second.SetCurrentHpInternal(1000);
        for (int i=0;i<6;i++)
        {
            int a=enemy.CurrentHp, b=second.CurrentHp, before=Hand.Count;
            await Play(await Make<RollCall>());
            bool split=a!=enemy.CurrentHp && b!=second.CurrentHp;
            Check(a+b-enemy.CurrentHp-second.CurrentHp==8 && Hand.Count==before+(split?0:1),
                "roll call two targets, split="+split);
        }
        await Play(await Paper());
        await Play(await Paper());
        await Play(await Make<ReviewerTwo>(true));
        Check(2000-enemy.CurrentHp-second.CurrentHp==6*8+2*24, "two reviews hit all targets with all three waves");
        state.RemoveCreature(second);
    }

    private async Task Combinations()
    {
        await Reset();
        var source=await Make<SpecialIssue>(true);
        await Play(await Make<WorkingCode>());
        await Play(source);
        await Hook.AfterPlayerTurnStart(state,_ctx,player);
        var ephemeral=Hand.OfType<SpecialIssue>().Single();
        Check(ephemeral.IsUpgraded && ephemeral.Keywords.Contains(CardKeyword.Ethereal) &&
            ephemeral.Keywords.Contains(CardKeyword.Retain) && ephemeral.Keywords.Contains(CardKeyword.Exhaust),
            "retained research template carries all three keywords");
        var cm=CombatManager.Instance;
        const BindingFlags privateMember=BindingFlags.Instance | BindingFlags.NonPublic;
        var turn=typeof(CombatManager).GetField("_turnState",privateMember)!.GetValue(cm);
        var endTurn=typeof(CombatManager).GetMethod("DoTurnEnd",privateMember)!;
        await (Task)endTurn.Invoke(cm,[turn,player,_ctx])!;
        Check(ephemeral.Pile?.Type==PileType.Exhaust, "unplayed ethereal copy is exhausted despite retain");
        await Hook.AfterPlayerTurnStart(state,_ctx,player);
        Check(Hand.OfType<SpecialIssue>().Single()!=ephemeral && player.Deck.Cards.Count==10,
            "fresh template each turn after the original has exhausted");

        await Reset();
        await Play(await Make<ParameterTweak>(true));
        await Play(await Make<Reproduction>());
        await Hook.AfterEnergyReset(state,player);
        await Play(await Make<ExtraTrial>());
        Check(Progress==2 && Fight.ThisTurn==1,"unused parameter and independent replay expire");

        await Reset();
        await Play(await Make<AcceptanceLetter>());
        await Play(await Make<AcceptanceLetter>(true));
        await Play(await Paper());
        await Play(Hand.OfType<Revision>().Single());
        Check(Self.Block==16 && Hand.Count==3, "mixed acceptance letters yield 6+6 block and 1+2 draws");
        await Reset(energy:3);
        await RelicCmd.Obtain<SecondMonitor>(player);
        await Play(await Make<Reproduction>(true));
        var recovered=await Make<ExtraTrial>(pile:PileType.Discard);
        await Play(await Make<RetrospectiveStudy>(true));
        Check(Energy==0 && Hand.Contains(recovered) && Fight.ThisTurn==0 && Fight.ExtraPlays==1,
            "X recovery leaves monitor and reproduction available");
        await Play(recovered);
        Check(1000-enemy.CurrentHp==48 && Fight.ThisTurn==3 && Progress==6 && Energy==0,
            "recovered research replays three times for free");
        await Reset();
        await RelicCmd.Obtain<LegacyDisk>(player);
        await RelicCmd.Obtain<MultiPipette>(player);
        await Play(await Make<ParameterTweak>());
        await Play(await Make<NegativeResult>());
        await Play(await Make<Automation>());
        await Play(await Make<OvernightRun>());
        Check(Fight.ThisTurn==6 && Progress==8 && Self.Block==28 && Hand.Count==6 && Energy==6,
            "six research ticks, one drive, two pipette draws, one script and six negative results");
    }
}
