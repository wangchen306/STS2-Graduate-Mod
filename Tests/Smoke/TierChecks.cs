using Graduate.GraduateCode.Cards;
using Graduate.GraduateCode.Potions;
using Graduate.GraduateCode.Powers;
using Graduate.GraduateCode.Research;
using Graduate.GraduateCode.Relics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using Weak = MegaCrit.Sts2.Core.Models.Powers.WeakPower;

internal sealed partial class ExpansionChecks
{
    private async Task Drink<T>() where T : GraduatePotion
    {
        var result=await PotionCmd.TryToProcure<T>(player);
        Check(result.success && result.potion.PassesCustomUsabilityCheck &&
            result.potion.Usage==PotionUsage.CombatOnly, "usable "+typeof(T).Name);
        await result.potion.OnUseWrapper(_ctx,Self);
        Check(!player.Potions.Contains(result.potion),"consumed "+typeof(T).Name);
    }

    private async Task TierAndPotionChecks()
    {
        Draft DraftInHand() => Hand.OfType<Draft>().Single();
        Revision RevisionInHand() => Hand.OfType<Revision>().Single();
        foreach (bool plus in new[]{false,true})
        {
            await Reset();
            await Play(await Paper(1));
            await Paper(4);
            var water=await Make<ConferenceWater>(plus);
            water.UpdateDynamicVarPreview(CardPreviewMode.Normal,null,water.DynamicVars);
            var preview=System.Text.RegularExpressions.Regex.Replace(water.GetDescriptionForPile(PileType.Hand),@"\[[^\]]+\]","");
            Check(preview.Contains($"\n获得 {(plus?21:18)} 点格挡。"),"water preview highest revision "+plus);
            await Play(water);
            Check(Self.Block==(plus?25:22) && water.Pile?.Type==PileType.Exhaust,"water highest revision "+plus);
            await Reset();
            await Play(await Make<ConferenceWater>(plus));
            Check(Self.Block==(plus?9:6),"water no papers "+plus);

            await Reset();
            var draft=await Paper();
            await Play(await Make<RedrawFigure>(plus));
            Check(draft.Tier==3 && Self.Block==(plus?8:5) && LabState.Deck.Single().Tier==3 && Hand.Count==1,"redraw "+plus);
            await LabState.Research(_ctx,1);
            await Play(await Make<ExtraControl>(plus));
            Check(draft.Tier==(plus?2:3) && enemy.CurrentHp==(plus?990:993),"control threshold "+plus);
            await Reset();
            draft=await Paper(3);
            await Play(await Make<SeniorGuidance>(plus));
            var mentor=Self.GetPower<GuidancePower>()!;
            await mentor.BeforeSideTurnEnd(_ctx,CombatSide.Player,[Self]);
            await mentor.BeforeSideTurnEnd(_ctx,CombatSide.Player,[Self]);
            Check(draft.Tier==2 && Energy==(plus?9:8) && mentor.HasSmartDescription,"guidance stops at Q2 "+plus);

            await Reset();
            var polish=await Make<OvernightPolish>(plus);
            Check(!polish.CanPlay(),"no target for mandatory raise");
            await Play(await Paper(2));
            var old=RevisionInHand();
            old.EnergyCost.SetThisTurn(0);
            int index=Hand.ToList().IndexOf(old);
            var hp=Self.CurrentHp;
            await Play(polish);
            draft=DraftInHand();
            Check(Hand.ToList().IndexOf(draft)==index-1 && draft.Tier==1 && Cost(draft)==1 &&
                draft.PaperNumber==old.PaperNumber && draft.DeckVersion==LabState.Deck.Single() &&
                Self.CurrentHp==hp && Self.GetPowerAmount<MegaCrit.Sts2.Core.Models.Powers.TaintedPower>()==(plus?2:3) &&
                Self.Block==4 && !Fight.FirstSubmission && Fight.Publications==0,
                "polish resets a discounted revision without a new submission "+plus);
            Check(!LabState.Record.Publish(draft.PaperNumber) && LabState.Record.Save()=="1/0/0/A","cannot skip re-submission");
            var restored=Lab.For(Player.FromSerializable(player.ToSerializable()));
            Check(restored.Record.Save()=="1/0/0/A" && restored.Deck.Single() is Draft { PaperNumber:1, Tier:1 },
                "tier and new stage persist together "+plus);
            await Play(draft);
            await Play(RevisionInHand());
            Check(Self.Block==8 && LabState.Record.Score==4 && Fight.Publications==1,"publish new tier once");

            await Reset(10);
            ChooseFirst.LastOption=true;
            await Play(await Make<MajorRevision>(plus));
            ChooseFirst.LastOption=false;
            Check(DraftInHand().Tier==2 && Progress==(plus?2:0),"major revision targets fresh draft "+plus);
            await Play(await Make<AdvisorSignature>(plus));
            Check(DraftInHand().Tier==1 && Energy==(plus?6:5),"direct to Q1 "+plus);
            await Play(await Make<ShortReport>(plus));
            Check(DraftInHand().Tier==2 && Hand.Count==(plus?4:3),"short report "+plus);
            await Play(await Make<LetItGo>(plus));
            Check(DraftInHand().Tier==3 && enemy.CurrentHp==(plus?980:986) && Energy==(plus?6:5),"downgrade hits twice and refunds "+plus);

            await Reset();
            await Play(await Paper(3));
            await Play(await Make<SafeJournal>(plus));
            Check(DraftInHand().Tier==4 && Cost(DraftInHand())==0 && Hand.Count==2,"safe submission "+plus);
            await Play(DraftInHand());
            Check(Cost(RevisionInHand())==(plus?0:1),"safe revision discount "+plus);
            await Reset();
            await Paper(2);
            await Play(await Make<LowerExpectations>(plus));
            Check(DraftInHand().Tier==3 && Self.Block==(plus?10:7) && enemy.GetPowerAmount<Weak>()==(plus?2:1),
                "reduce expectations "+plus);
            var split=await Make<SplitProject>(plus);
            Check(!split.CanPlay(),"split requires two full tiers");
            var source=await Paper(2);
            await Play(split);
            Check(source.Tier==4 && Fight.Actions==2 && Progress==0 && Energy==(plus?8:7) &&
                LabState.Deck.Select(c=>c.PaperNumber).Distinct().Count()==3,"split research twice "+plus);
            await Reset();
            await Paper(1);
            await Play(await Make<GraduateFirst>(plus));
            Check(DraftInHand().Tier==4 && Energy==13 && Hand.Count==(plus?4:1),"graduate first "+plus);

            await Reset();
            draft=await Paper(3);
            await CardPileCmd.Add(draft,PileType.Draw,CardPilePosition.Top);
            await Play(await Make<JournalFinder>(plus));
            Check(DraftInHand().Tier==2 && Hand.Count==(plus?2:1),"draw before selecting "+plus);
            var borrow=await Make<BorrowExperiment>(plus);
            Check(!borrow.CanPlay(),"cannot borrow from same paper");
            var other=await Paper(3);
            await Play(borrow);
            Check(draft.Tier==3 && other.Tier==2 && Hand.Count==(plus?5:3),"borrow between papers "+plus);
            await Reset();
            draft=await Paper(2);
            var vote=await Make<GroupVote>(plus);
            await PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>(_ctx,Self,2,Self,null);
            vote.UpdateDynamicVarPreview(CardPreviewMode.Normal,enemy,vote.DynamicVars);
            Check(vote.DynamicVars["GroupDamage"].PreviewValue==(plus?17:13),"group damage preview includes strength "+plus);
            await PowerCmd.Remove<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>(Self);
            await Play(vote);
            Check(draft.Tier==1 && enemy.CurrentHp==(plus?989:992),"group vote raise "+plus);
            await Play(await Make<GroupVote>(plus));
            Check(draft.Tier==2 && enemy.CurrentHp==(plus?974:981),"group vote lower "+plus);
            await Play(await Paper(4));
            var duplicate=state.CloneCard(draft);
            await CardPileCmd.AddGeneratedCardToCombat(duplicate,PileType.Hand,player);
            ChooseFirst.LastOption=true;
            await Play(await Make<RankingUpdate>(plus));
            ChooseFirst.LastOption=false;
            Check(Hand.OfType<Draft>().All(d=>d.Tier==3) && Self.Block==10 && RevisionInHand().Tier==4 &&
                Energy==(plus?6:5),"rank update counts identities and preserves boundary revisions "+plus);
            await Play(await Make<RankingUpdate>(plus));
            Check(Hand.OfType<Draft>().Count()==3 && LabState.Deck.Count()==2 && !LabState.Deck.OfType<Revision>().Any(),
                "rank update reverse "+plus);
        }
        await Reset();
        await Paper(2);
        ChooseFirst.DeclineOptional=true;
        await Play(await Make<LetItGo>());
        ChooseFirst.DeclineOptional=false;
        Check(DraftInHand().Tier==2 && enemy.CurrentHp==993 && Energy==9,"declined downgrade attacks once without refund");
        await Play(await Make<SafeJournal>());
        await Hook.AfterEnergyReset(state,player);
        Check(Cost(DraftInHand())==1,"guarantee expires");
        await Play(DraftInHand());
        await Hook.BeforeCombatStart(player.RunState,state);
        await Play(await Make<BatchSubmission>());
        await Play(await Make<OvernightPolish>());
        Check(Cost(DraftInHand())==0 && !Fight.PaperActionThisTurn,"batch covers returned draft without submission event");
        await LabState.Report(RoomType.Monster);
        Check(LabState.Deck.Single().Tier==2,"entered as revision so no natural upgrade");

        await Reset();
        await Play(await Paper(3));
        var copy=RevisionInHand().CreateClone();
        await CardPileCmd.AddGeneratedCardToCombat(copy,PileType.Discard,player);
        await Play(await Make<RedrawFigure>());
        Check(RevisionInHand().Tier==3,"Q4-only card leaves Q3 locked");
        await Play(await Make<AdvisorSignature>());
        Check(Board.DiscardPile.Cards.OfType<Draft>().Single().Tier==1 &&
            DraftInHand().Tier==1 && LabState.Deck.Single().Tier==1, "revision copy updated across piles");
        await Play(DraftInHand());
        await Play(RevisionInHand());
        Check(LabState.Record.Score==4 && !Board.AllCards.OfType<Manuscript>().Any(),"copies across piles cannot publish twice");
        await Reset();
        await Play(await Paper(3));
        await Paper(4);
        await Play(await Make<SafeJournal>(true));
        Check(Cost(Hand.OfType<Draft>().Single(c=>c.PaperNumber==2))==1,"guarantee only affects the chosen number");
        await Play(Hand.OfType<Draft>().Single(c=>c.PaperNumber==1));
        ChooseFirst.LastOption=true;
        await Play(await Make<OvernightPolish>());
        ChooseFirst.LastOption=false;
        Check(Cost(Hand.OfType<Draft>().Single(c=>c.PaperNumber==1))==1,"retraction loses the used free revision");

        await Reset(9);
        await Drink<InstantCoffee>();
        await Drink<DeadlineDrink>();
        Check(Fight.Actions==4 && Progress==0 && LabState.Deck.Count()==2,"coffee then deadline");
        await Reset(9);
        await Drink<DeadlineDrink>();
        await Drink<InstantCoffee>();
        Check(Fight.Actions==4 && Progress==3 && LabState.Deck.Count()==1,"deadline then coffee");
        await Reset(11);
        await Play(await Make<ParameterTweak>());
        Fight.ExtraPlays=1;
        Fight.TomatoReady=true;
        await Drink<DeadlineDrink>();
        Check(Fight.Actions==1 && Progress==2 && Fight.ExtraPlays==1 && Fight.TomatoReady,
            "drink adds parameter once and preserves next-card bonuses");
        await Reset();
        await Play(await Make<Automation>());
        await Drink<InstantCoffee>();
        Check(Hand.Count==2 && Fight.Actions==3,"coffee triggers automation");
        await Reset();
        var notes=await Make<LabNotes>(pile:PileType.Draw);
        await Drink<MilkTea>();
        Check(Hand.Single()==notes && Energy==11 && Fight.Actions==0,"milk tea fetches without research");
        await Play(notes);
        await Make<LabNotes>(pile:PileType.Draw);
        await Drink<MilkTea>();
        Check(Hand.Count==0 && Energy==12,"tea after research only gives energy");
        await Reset();
        var tea=ModelDb.Potion<MilkTea>().ToMutable();
        tea.Owner=player;
        state.CurrentSide=CombatSide.Enemy;
        Check(!tea.PassesCustomUsabilityCheck,"cannot drink on enemy turn");
        state.CurrentSide=CombatSide.Player;
        await Drink<MilkTea>();
        Check(Energy==11 && Hand.Count==0,"milk tea with no eligible cards");
        await Reset();
        var atDesk=await Paper(2);
        await Paper();
        await Paper();
        ChooseFirst.SelectionLimit=2;
        ChooseFirst.LastOption=true;
        await Drink<SeatThermos>();
        ChooseFirst.LastOption=false;
        ChooseFirst.SelectionLimit=int.MaxValue;
        Check(DraftInHand()==atDesk && Hand.Count==4,"reserve only selected papers");
        await Play(await Make<CrowdedDesk>());
        await Self.GetPower<DeskPower>()!.BeforeSideTurnEnd(_ctx,CombatSide.Player,[Self]);
        Check(Self.Block==2,"reserved papers excluded from end-turn bonuses");
        await Hook.BeforeHandDraw(state,player,_ctx);
        Check(Hand.OfType<Draft>().Count()==3,"reserved subset returns to hand");
        await Reset();
        var cup=ModelDb.Potion<SeatThermos>().ToMutable();
        cup.Owner=player;
        Check(!cup.PassesCustomUsabilityCheck,"cannot reserve an empty hand");
        var kept=await Paper(3);
        await Play(await Paper(2));
        await Drink<SeatThermos>();
        Fight.ExtensionRequested=true;
        await LabState.CombatHooks.BeforeSideTurnEnd(_ctx,CombatSide.Player,[Self]);
        Check(!Fight.KeepBlock,"a reserved draft cannot retain block");
        Check(Hand.Count==3 && !LabState.InHand.Any() && !Board.AllCards.OfType<Manuscript>().Any(),"reserve two draw three");
        await Hook.BeforeHandDraw(state,player,_ctx);
        Check(DraftInHand().PaperNumber==kept.PaperNumber && DraftInHand().Tier==3 && RevisionInHand().Tier==2,
            "return both stages with original numbers");
        await Drink<SeatThermos>();
        while(Hand.Count<CardPile.MaxCardsInHand) await Make<LabDefend>();
        await Hook.BeforeHandDraw(state,player,_ctx);
        Check(Board.DiscardPile.Cards.OfType<Manuscript>().Count()==2,"full hand returns to discard");
        await Hook.BeforeHandDraw(state,player,_ctx);
        Check(Board.DiscardPile.Cards.OfType<Manuscript>().Count()==2,"reserved cards return only once");
        await Reset();
        await Paper();
        await Hook.BeforeCombatStart(player.RunState,state);
        await Paper();
        await Drink<SeatThermos>();
        await LabState.Report(RoomType.Monster);
        Check(LabState.Deck.Select(d=>d.Tier).SequenceEqual([3,4]),"only reserved carried draft polishes on victory");
    }
}
