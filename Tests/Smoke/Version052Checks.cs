using Graduate.GraduateCode.Cards;
using Graduate.GraduateCode.Powers;
using Graduate.GraduateCode.Potions;
using Graduate.GraduateCode.Relics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

internal sealed partial class ExpansionChecks
{
    private async Task Version052Checks()
    {
        foreach (bool plus in new[]{false,true})
        {
            var old=CardModel.FromSerializable(new SerializableCard {
                Id=new ModelId("CARD","GRADUATE-GRID_SEARCH"),CurrentUpgradeLevel=plus?1:0,FloorAddedToDeck=4
            });
            Check(old is LongAppendix && old.IsUpgraded==plus && old.FloorAddedToDeck==4,
                "old grid search in saves becomes long appendix "+plus);

            await Reset();
            var manuscript=await Paper(4);
            var hp=Self.CurrentHp;
            await Play(await Make<OvernightPolish>(plus));
            await Play(await Make<OvernightPolish>(plus));
            int tainted=plus?4:6;
            Check(Self.CurrentHp==hp && Energy==10 && manuscript.Tier==2 &&
                Self.GetPowerAmount<TaintedPower>()==tainted,"polish stacks native tainted instead of HP loss "+plus);
            await CreatureCmd.GainBlock(Self,tainted,ValueProp.Unpowered,null);
            for (int i=0;i<2;i++)
                await CreatureCmd.Damage(_ctx,Self,1,ValueProp.Move,enemy);
            Check(Self.CurrentHp==hp-2-tainted && Self.Block==0,"tainted on every attack hit, blockable "+plus);
            await Hook.BeforeSideTurnStart(state,CombatSide.Enemy,[enemy]);
            Check(Self.GetPowerAmount<TaintedPower>()==tainted,"tainted lasts for enemy turn");
            await Hook.BeforeSideTurnStart(state,CombatSide.Player,[Self]);
            Check(Self.GetPowerAmount<TaintedPower>()==0,"tainted clears on next player turn");
            Self.SetCurrentHpInternal(hp);

            await XCardChecks(plus);
            await PaperPowerChecks(plus);
        }

        await Reset();
        await Play(await Make<DeadlinePressure>());
        await Play(await Make<DeadlinePressure>(true));
        await LabState.Research(_ctx,24);
        Check(LabState.Deck.Count()==2 && Hand.Count==4 && Energy==14 && Fight.ThisTurn==1,
            "each new number triggers base and upgraded deadline once");
        await Play(await Paper(3));
        ChooseFirst.LastOption=true;
        await Play(await Make<AdvisorSignature>());
        ChooseFirst.LastOption=false;
        Check(Hand.OfType<Draft>().Any(c=>c.PaperNumber==3 && c.Tier==1) && Energy==10 && Hand.Count==5,"retracting a revision does not create a new draft reward");
        await Reset();
        await Play(await Make<TrackedChanges>());
        var carried=await Paper(4);
        Fight.Start(LabState.Record,[carried.PaperNumber],false);
        await LabState.Report(RoomType.Monster);
        Check(Self.Block==0 && LabState.Deck.Single().Tier==3,"natural polishing gives no tracked changes block");
    }

    private async Task XCardChecks(bool plus)
    {
        int basis=plus?6:4;
        await Reset(energy:0);
        await Make<LabNotes>(pile:PileType.Discard);
        var study=await Make<RetrospectiveStudy>(plus);
        var appendix=await Make<LongAppendix>(plus);
        Check(study.EnergyCost.CostsX && appendix.EnergyCost.CostsX && study.ShouldRetainThisTurn==plus,
            "retrospective retains itself only when upgraded "+plus);
        await Play(study);
        await Play(appendix);
        Check(Hand.Count==0 && Self.Block==0 && Fight.Actions==0 && study.Pile?.Type==PileType.Exhaust &&
            appendix.Pile?.Type==PileType.Discard,"both X cards at zero "+plus);

        await Reset(energy:4);
        await Play(await Paper());
        await Paper();
        var binding=await Make<HardBinding>();
        await Play(await Make<LongAppendix>(plus));
        Check(Energy==0 && Self.Block==4+3*(basis+2) && Cost(binding)==0 && Fight.Actions==0 && enemy.CurrentHp==1000,
            "appendix counts both manuscript stages and leaves binding free "+plus);
        await Reset(energy:3);
        await PowerCmd.Apply<DexterityPower>(_ctx,Self,2,Self,null);
        await Play(await Make<LongAppendix>(plus));
        Check(Self.Block==3*(basis+2) && Energy==0,"dexterity for each appendix block without papers "+plus);

        await Reset(energy:2);
        var review=await Make<LiteratureReview>(pile:PileType.Discard);
        var overnight=await Make<OvernightRun>(pile:PileType.Discard);
        await Make<LabStrike>(pile:PileType.Discard);
        await Make<LongAppendix>(pile:PileType.Discard);
        await Make<SpecialIssue>(pile:PileType.Discard);
        await RelicCmd.Obtain<CitationManager>(player);
        await Play(await Make<RetrospectiveStudy>(plus));
        player.RemoveRelicInternal(player.GetRelic<CitationManager>()!);
        Check(Energy==0 && Hand.SequenceEqual([review,overnight]) && Cost(review)==0 && Cost(overnight)==0 &&
            !review.ShouldRetainThisTurn && !overnight.ShouldRetainThisTurn && Fight.Actions==0,
            "retrospective returns original research cards directly, limited by X "+plus);
        await Play(review);
        await Play(overnight);
        Check(Progress==5 && Self.Block==12 && Fight.Actions==4 && Energy==0,
            "recovered cards do their own research only on play "+plus);

        await Reset(energy:3);
        var one=await Make<LiteratureReview>(pile:PileType.Discard);
        var two=await Make<ExtraTrial>(pile:PileType.Discard);
        while(Hand.Count<CardPile.MaxCardsInHand-1) await Make<LabStrike>();
        await Play(await Make<RetrospectiveStudy>(plus));
        Check(Hand.Contains(one) && !Hand.Contains(two) && two.Pile?.Type==PileType.Discard && Cost(two)==2,
            "retrospective limits choices by hand space "+plus);
        one.EndOfTurnCleanup();
        Check(Cost(one)==1,"retrospective discount expires "+plus);

        await Reset(energy:1);
        await Make<LiteratureReview>(pile:PileType.Discard);
        ChooseFirst.DeclineOptional=true;
        await Play(await Make<RetrospectiveStudy>(plus));
        ChooseFirst.DeclineOptional=false;
        Check(Hand.Count==0 && Energy==0 && Fight.Actions==0,"decline retrospective selection "+plus);
    }

    private async Task PaperPowerChecks(bool plus)
    {
        int effect=plus?6:4;
        await Reset();
        await Play(await Make<TrackedChanges>(plus));
        var first=await Paper(3);
        var second=await Paper(3);
        var other=state.CreateCreature(ModelDb.Monster<BigDummy>().ToMutable(),CombatSide.Enemy,null);
        state.AddCreature(other);
        var hp=other.CurrentHp;
        await Play(await Make<BorrowExperiment>());
        Check(first.Tier==4 && second.Tier==2 && Self.Block==effect &&
            enemy.CurrentHp==1000-effect && other.CurrentHp==hp-effect,"borrow triggers both tracked directions "+plus);
        state.RemoveCreature(other);
        await Play(await Make<AdvisorSignature>());
        Check(Self.Block==2*effect && first.Tier==1,"multi-tier promotion only triggers once "+plus);
        await CardPileCmd.AddGeneratedCardToCombat(first.CreateClone(),PileType.Hand,player);
        ChooseFirst.LastOption=true;
        await Play(await Make<RankingUpdate>());
        ChooseFirst.LastOption=false;
        Check(Self.Block==2*effect+12 && enemy.CurrentHp==1000-3*effect,
            "tracked changes deduplicates copies and allows repeated shifts "+plus);

        await Reset(11);
        await Play(await Make<DeadlinePressure>(plus));
        await Drink<DeadlineDrink>();
        Check(Energy==11 && Hand.Count==(plus?2:1) && LabState.Deck.Count()==1,"deadline counts potion draft "+plus);
        var draft=Hand.OfType<Draft>().Single();
        await CardPileCmd.AddGeneratedCardToCombat(draft.CreateClone(),PileType.Hand,player);
        await CardPileCmd.Add(draft,PileType.Discard);
        await CardPileCmd.Add(draft,PileType.Hand);
        Check(Energy==11 && Hand.Count==(plus?3:2),"no deadline on copies or returning papers "+plus);
        await Reset(11);
        await Play(await Make<DeadlinePressure>(plus));
        while(Hand.Count<CardPile.MaxCardsInHand) await Make<LabStrike>();
        await LabState.Research(_ctx,1);
        Check(Energy==11 && Board.DiscardPile.Cards.OfType<Draft>().Count()==1,
            "deadline counts draft even if hand is full "+plus);

        await Reset();
        await Play(await Make<ResearchSeries>(plus));
        Check(Energy==(plus?10:9),"research series upgrade "+plus);
        await Play(await Paper(4));
        await Play(await Paper(3));
        var original=Hand.OfType<Revision>().First();
        await CardPileCmd.AddGeneratedCardToCombat(original.CreateClone(),PileType.Hand,player);
        await Play(original);
        var returned=Hand.OfType<Draft>().Single();
        Check(returned.Tier==2 && returned.PaperNumber==2 && Cost(returned)==0 && Fight.Publications==1 && Self.Block==8 &&
            LabState.Record.Score==1 && !Hand.OfType<Revision>().Any(),"series raises another revision once "+plus);
        await Play(returned);
        Check(Cost(Hand.OfType<Revision>().Single())==1,"series does not discount revision "+plus);
        await Play(Hand.OfType<Revision>().Single());
        Check(LabState.Record.Score==4 && Self.Block==12 && Fight.Publications==2,"series requires resubmission "+plus);

        await Reset();
        await Play(await Make<ResearchSeries>(plus));
        await Play(await Paper(4));
        await Play(await Paper(3));
        ChooseFirst.DeclineOptional=true;
        await Play(Hand.OfType<Revision>().First());
        ChooseFirst.DeclineOptional=false;
        await Play(Hand.OfType<Revision>().Single());
        Check(LabState.Record.Score==3 && Fight.Publications==2,"declining series preserves publication chain "+plus);
    }
}
