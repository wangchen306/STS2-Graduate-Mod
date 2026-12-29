using Graduate.GraduateCode.Cards;
using Graduate.GraduateCode.Relics;
using Graduate.GraduateCode.Research;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using ChemicalX = MegaCrit.Sts2.Core.Models.Relics.ChemicalX;

internal sealed partial class ExpansionChecks
{
    private async Task Version053Checks()
    {
        foreach (bool plus in new[] { false, true })
        {
            await Reset(energy: 3);
            var other = state.CreateCreature(ModelDb.Monster<BigDummy>().ToMutable(), CombatSide.Enemy, null);
            state.AddCreature(other);
            int hp = other.CurrentHp;
            await Play(await Make<GroupMeeting>(plus));
            Check(enemy.CurrentHp == (plus ? 989 : 992) && other.CurrentHp == hp, "meeting without research " + plus);
            await Reset(energy: 3);
            await Play(await Make<ExtraTrial>(plus));
            await Play(await Make<GroupMeeting>(plus));
            Check(Energy == 0 && Progress == 2 && Fight.Actions == 1 &&
                enemy.CurrentHp == (plus ? 960 : 970) && hp - other.CurrentHp == (plus ? 8 : 6),
                "trial and meeting include primary target in splash " + plus);
            state.RemoveCreature(other);

            await Reset(published: "JKL");
            var works = await Make<CollectedWorks>(plus);
            Check(Preview(works, enemy).EndsWith(plus ? "造成 27 点伤害。" : "造成 20 点伤害。"),
                "collected works includes previous fights " + plus);
            await Play(await Paper(1));
            var revision = Hand.OfType<Revision>().Single();
            await CardPileCmd.AddGeneratedCardToCombat(revision.CreateClone(), PileType.Hand, player);
            await Play(revision);
            Check(Preview(works, enemy).EndsWith(plus ? "造成 37 点伤害。" : "造成 28 点伤害。"),
                "collected works updates on publication " + plus);
            await Play(works);
            await Play(await Make<ReminderMail>(plus));
            Check(LabState.Record.Total == 4 && Fight.Publications == 1 && Hand.Count == 1 &&
                enemy.CurrentHp == (plus ? 949 : 962), "works counts a clone once, mail draws after publication " + plus);

            await Reset();
            await Paper(3);
            await Paper(2);
            await Play(await Make<SimilarityReport>(plus));
            Check(Hand.Count == (plus ? 4 : 2) && Self.Block == (plus ? 8 : 6),
                "only upgraded similarity draws once for multiple drafts " + plus);
            await Play(await Make<RedrawFigure>(plus));
            Check(Hand.Count == (plus ? 5 : 3), "redraw draws if no Q4 was in hand " + plus);
            await Reset();
            await Play(await Paper(4));
            ChooseFirst.DeclineOptional = true;
            await Play(await Make<RedrawFigure>(plus));
            ChooseFirst.DeclineOptional = false;
            Check(Hand.Single() is Revision { Tier: 4 }, "declining a Q4 promotion never draws " + plus);
            await Play(await Make<LetItGo>(plus));
            Check(Energy == 7 && enemy.CurrentHp == (plus ? 990 : 993), "no legal downgrade, no refund " + plus);

            await Reset(11, energy: 0);
            await Play(await Make<DeadlinePressure>(plus));
            await LabState.Report(RoomType.Monster);
            Check(Energy == 0 && Hand.Count == 0 && LabState.Deck.Single() is Draft,
                "zero-cost deadline ignores post-combat draft " + plus);
            await SeriesChecks(plus);
            await OpeningAttacks(plus);
            await DeadlineKills(plus);
            await ComputeChecks(plus);
            await FinishingAttacks(plus);
        }
    }

    private async Task SeriesChecks(bool plus)
    {
        await Reset(energy: plus ? 4 : 5);
        await Play(await Paper());
        await Play(await Paper());
        int block = Self.Block;
        await Play(await Make<ResearchSeries>(plus));
        await Play(Hand.OfType<Revision>().First());
        var draft = Hand.OfType<Draft>().Single();
        Check(draft is { Tier: 3, PaperNumber: 2 } && Energy == 1 && Cost(draft) == 0 && Fight.Publications == 1,
            "series returns the second paper for free manual submission " + plus);
        await Play(draft);
        await Play(Hand.OfType<Revision>().Single());
        Check(Energy == 0 && Self.Block - block == 4 && LabState.Record.Score == 3 && Fight.Publications == 2,
            "two Q4 revisions publish for three or two energy including series " + plus);

        await Reset();
        await Play(await Make<ResearchSeries>(plus));
        await Play(await Paper());
        var original = await Paper();
        await Play(Hand.OfType<Revision>().Single());
        Check(original.Tier == 3 && Cost(original) == 1, "series gives no discount to an existing draft " + plus);

        await Reset();
        await Play(await Make<ResearchSeries>(plus));
        await Play(await Paper());
        await Play(await Paper());
        var unrelated = await Paper();
        var second = Hand.OfType<Revision>().Last();
        await CardPileCmd.AddGeneratedCardToCombat(second.CreateClone(), PileType.Discard, player);
        await Play(Hand.OfType<Revision>().First());
        var free = Hand.OfType<Draft>().Single(c => c.PaperNumber == 2);
        var copy = Board.DiscardPile.Cards.OfType<Draft>().Single();
        Check(Cost(free) == 0 && Cost(copy) == 0 && Cost(unrelated) == 1, "series discount follows only the returned number " + plus);
        await Hook.AfterSideTurnEnd(state, CombatSide.Player, [Self]);
        Check(Cost(free) == 1 && Cost(copy) == 1, "series discount expires when the turn ends " + plus);
    }

    private async Task OpeningAttacks(bool plus)
    {
        await Reset(energy: 4);
        var other = state.CreateCreature(ModelDb.Monster<BigDummy>().ToMutable(), CombatSide.Enemy, null);
        state.AddCreature(other);
        int hp = other.CurrentHp;
        await Play(await Make<BruteForce>(plus));
        Check(enemy.CurrentHp == (plus ? 976 : 982) && other.CurrentHp == hp, "brute force single target " + plus);
        await Play(await Make<ScrapEverything>(plus));
        Check(Energy == 0 && enemy.CurrentHp == (plus ? 961 : 971) && hp - other.CurrentHp == (plus ? 15 : 11),
            "scrap everything hits all targets " + plus);
        state.RemoveCreature(other);

        await Reset();
        await Play(await Make<AdvisorChallenge>(plus));
        Check(enemy.CurrentHp == (plus ? 989 : 992) && enemy.GetPowerAmount<VulnerablePower>() == (plus ? 2 : 1),
            "advisor applies vulnerable after damage " + plus);
        await Play(await Make<FraudCheck>(plus));
        Check(enemy.CurrentHp == (plus ? 953 : 966), "fraud check vulnerable only, round each hit " + plus);
        await PowerCmd.Apply<WeakPower>(_ctx, enemy, 1, Self, null);
        var check = await Make<FraudCheck>(plus);
        Check(Preview(check, enemy).EndsWith(plus ? "当前 18 × 2，共 36 点伤害。" : "当前 13 × 2，共 26 点伤害。"),
            "fraud check preview caps at two hits " + plus);
        await Play(check);
        Check(enemy.CurrentHp == (plus ? 917 : 940), "weak plus vulnerable still hits twice " + plus);
        await Reset();
        await Play(await Make<FraudCheck>(plus));
        Check(enemy.CurrentHp == (plus ? 988 : 991), "fraud check without debuff " + plus);
        await PowerCmd.Apply<WeakPower>(_ctx, enemy, 1, Self, null);
        await Play(await Make<FraudCheck>(plus));
        Check(enemy.CurrentHp == (plus ? 964 : 973), "fraud check weak only " + plus);
    }

    private async Task DeadlineKills(bool plus)
    {
        await Reset(9);
        await Play(await Make<BeatTheDeadline>(plus));
        Check(enemy.CurrentHp == (plus ? 986 : 990) && Progress == 9 && Fight.Actions == 0,
            "deadline does not research a surviving target " + plus);
        var other = state.CreateCreature(ModelDb.Monster<BigDummy>().ToMutable(), CombatSide.Enemy, null);
        state.AddCreature(other);
        other.SetCurrentHpInternal(plus ? 14 : 10);
        await Play(await Make<BeatTheDeadline>(plus), other);
        Check(other.IsDead && Fight.Actions == 1 && Progress == (plus ? 1 : 0) &&
            Hand.Single() is Draft { Tier: 4, PaperNumber: 1 }, "deadline kill during combat writes one draft " + plus);

        await Reset(7);
        await RelicCmd.Obtain<SecondMonitor>(player);
        await Play(await Make<ParameterTweak>());
        await Play(await Make<DeadlinePressure>(plus));
        var victim = state.CreateCreature(ModelDb.Monster<BigDummy>().ToMutable(), CombatSide.Enemy, null);
        state.AddCreature(victim);
        victim.SetCurrentHpInternal(15);
        await Play(await Make<BeatTheDeadline>(plus), victim);
        player.RemoveRelicInternal(player.GetRelic<SecondMonitor>()!);
        Check(victim.IsDead && Fight.Actions == 1 && Progress == (plus ? 1 : 0) && Energy == 10 &&
            Hand.Count == (plus ? 3 : 2) && Hand.OfType<Draft>().Count() == 1 && Fight.NextResearchBonus == 0,
            "only lethal replay researches and consumes the parameter bonus, then pays deadline once " + plus);

        await Reset(10);
        await RelicCmd.Obtain<SeniorDrive>(player);
        var last = state.CreateCreature(ModelDb.Monster<BigDummy>().ToMutable(), CombatSide.Enemy, null);
        state.AddCreature(last);
        last.SetCurrentHpInternal(1);
        state.RemoveCreature(enemy, unattach: false);
        try
        {
            await Play(await Make<BeatTheDeadline>(plus), last);
            Check(last.IsDead && CombatManager.Instance.IsEnding && Fight.Actions == 1 &&
                Progress == (plus ? 2 : 1) && LabState.Deck.Single() is Draft { Tier: 4, PaperNumber: 1 },
                "deadline killing final enemy keeps research and draft " + plus);
            var room = (CombatRoom)player.RunState.CurrentRoom!;
            await Hook.AfterCombatVictory(player.RunState, state, room);
            await Hook.AfterCombatVictory(player.RunState, state, room);
            var restored = Lab.For(Player.FromSerializable(player.ToSerializable()));
            Check(Fight.Settled && restored.Record.Save() == (plus ? "1/3/0/D" : "1/2/0/D") &&
                restored.Deck.Single() is Draft { Tier: 4, PaperNumber: 1 },
                "lethal research plus one victory report survive save and reload without premature polishing " + plus);
        }
        finally
        {
            state.AddCreature(enemy);
            player.RemoveRelicInternal(player.GetRelic<SeniorDrive>()!);
        }
    }

    private async Task ComputeChecks(bool plus)
    {
        await Reset(energy: 0);
        await LabState.Research(_ctx, 3);
        await Play(await Make<FullCompute>(plus));
        Check(enemy.CurrentHp == 1000 && Fight.Actions == 1, "research 3 is one action, no attack at X zero " + plus);
        await LabState.Research(_ctx, 1);
        await LabState.Research(_ctx, 1);
        await Play(await Make<FullCompute>(plus));
        Check(enemy.CurrentHp == (plus ? 989 : 992) && Fight.Actions == 3, "bonus hit at zero energy " + plus);
        await Reset(energy: 2);
        for (int i = 0; i < 4; i++) await LabState.Research(_ctx, 1);
        await Hook.AfterEnergyReset(state, player);
        for (int i = 0; i < 3; i++) await LabState.Research(_ctx, 1);
        var other = state.CreateCreature(ModelDb.Monster<BigDummy>().ToMutable(), CombatSide.Enemy, null);
        state.AddCreature(other);
        int hp = other.CurrentHp;
        var compute = await Make<FullCompute>(plus);
        Check(Preview(compute, null).Contains("当前攻击 4 次"), "compute previews X plus two cross-turn hits " + plus);
        await Play(compute);
        Check(Energy == 0 && Fight.Actions == 7 && Progress == 7 &&
            1000 + hp - enemy.CurrentHp - other.CurrentHp == (plus ? 44 : 32),
            "compute X two and seven actions spread exactly four hits " + plus);
        state.RemoveCreature(other);
        await Reset(energy: 2);
        compute = await Make<FullCompute>(plus);
        compute.ExtraReplayThisTurn = 1;
        await Play(compute);
        Check(Energy == 0 && enemy.CurrentHp == (plus ? 956 : 968) && Fight.Actions == 0,
            "compute replays captured X without doing research " + plus);

        await Reset(energy: 1);
        await RelicCmd.Obtain<ChemicalX>(player);
        compute = await Make<FullCompute>(plus);
        Check(Preview(compute, null).Contains("当前攻击 3 次"), "chemical X updates compute preview " + plus);
        await Play(compute);
        player.RemoveRelicInternal(player.GetRelic<ChemicalX>()!);
        Check(Energy == 0 && enemy.CurrentHp == (plus ? 967 : 976), "compute resolves chemical X once " + plus);

        await Reset(energy: 3);
        compute = await Make<FullCompute>(plus);
        await compute.SpendResources();
        await CardPileCmd.Add(compute, PileType.Play);
        Check(Energy == 0 && Preview(compute, null).Contains("当前攻击 3 次"),
            "compute keeps showing the paid value while resolving " + plus);
    }

    private async Task FinishingAttacks(bool plus)
    {
        await Reset();
        var accumulation = await Make<AccumulatedWork>(plus);
        var strike = await Make<DimensionalStrike>(plus);
        Check(Preview(accumulation, enemy).EndsWith(plus ? "造成 16 点伤害。" : "造成 12 点伤害。"),
            "accumulation preview without papers " + plus);
        await Play(await Paper(1));
        var draft = await Paper(1);
        await Paper(4);
        await PowerCmd.Apply<StrengthPower>(_ctx, Self, 2, Self, null);
        Check(Preview(accumulation, enemy).EndsWith(plus ? "造成 54 点伤害。" : "造成 41 点伤害。"),
            "accumulation counts both manuscript stages and strength once " + plus);
        await Play(accumulation);
        Check(enemy.CurrentHp == (plus ? 946 : 959), "accumulation deals one combined hit " + plus);
        Check(Preview(strike, enemy).EndsWith(plus ? "造成 42 点伤害。" : "造成 32 点伤害。"),
            "dimensional strike doubles base only once for multiple Q1 papers " + plus);
        await CardPileCmd.Add(draft, PileType.Discard);
        await Play(strike);
        Check(enemy.CurrentHp == (plus ? 904 : 927), "Q1 revision alone doubles strike " + plus);
        await CardPileCmd.Add(Hand.OfType<Revision>().Single(), PileType.Discard);
        await Play(await Make<DimensionalStrike>(plus));
        Check(enemy.CurrentHp == (plus ? 882 : 910), "Q1 outside hand does not double strike " + plus);
        await Reset();
        await Paper(1);
        await Play(await Make<DimensionalStrike>(plus));
        Check(enemy.CurrentHp == (plus ? 960 : 970), "Q1 draft alone doubles strike " + plus);

        await Reset(energy: 5);
        await Play(await Make<AcademicGiant>(plus));
        await Play(await Make<FinalDefense>(plus));
        Check(Energy == 0 && enemy.CurrentHp == (plus ? 970 : 978), "both finishers with no publications " + plus);
        await Reset(published: "IKLLL");
        await Play(await Paper(3));
        await Play(Hand.OfType<Revision>().Single());
        await PowerCmd.Apply<StrengthPower>(_ctx, Self, 1, Self, null);
        var other = state.CreateCreature(ModelDb.Monster<BigDummy>().ToMutable(), CombatSide.Enemy, null);
        state.AddCreature(other);
        int hp = other.CurrentHp;
        var giant = await Make<AcademicGiant>(plus);
        Check(Preview(giant, null).Split('\n').Contains(plus ? "对所有敌人造成 50 点伤害。" : "对所有敌人造成 38 点伤害。"),
            "giant previews six publications " + plus);
        await Play(giant);
        Check(enemy.CurrentHp == (plus ? 950 : 962) && hp - other.CurrentHp == (plus ? 50 : 38) &&
            giant.Pile?.Type == PileType.Exhaust, "giant hits all and exhausts " + plus);
        state.RemoveCreature(other);
        var defense = await Make<FinalDefense>(plus);
        Check(Preview(defense, enemy).Split('\n').Contains(plus ? "当前 8 × 7，共 56 点伤害。" : "当前 6 × 7，共 42 点伤害。"),
            "final defense previews six papers and two strength " + plus);
        await Play(defense);
        Check(enemy.CurrentHp == (plus ? 894 : 920) && defense.Pile?.Type == PileType.Exhaust,
            "final defense applies strength to each hit and exhausts " + plus);
    }
}
