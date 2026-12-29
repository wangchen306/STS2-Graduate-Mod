using System.Reflection;
using Graduate.GraduateCode.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Hooks;
using Whirlwind = MegaCrit.Sts2.Core.Models.Cards.Whirlwind;

internal sealed partial class ExpansionChecks
{
    private async Task MockDefenseChecks()
    {
        foreach (bool plus in new[] { false, true })
        {
            await Reset();
            var rehearsal = await Make<MockDefense>(plus);
            await Make<LabDefend>();
            var whirlwind = await Make<Whirlwind>();
            Check(whirlwind.EnergyCost.CostsX && !rehearsal.CanPlay(), "mock defense rejects skills and X attacks");
            var compute = await Make<FullCompute>(plus);
            Check(!rehearsal.CanPlay(), "mock defense also excludes full compute " + plus);
            var strike = await Make<LabStrike>();
            Check(rehearsal.CanPlay() && Cost(rehearsal) == (plus ? 0 : 1), "mock defense cost and target " + plus);
            await Play(rehearsal);
            Check(strike.ShouldRetainThisTurn && !whirlwind.ShouldRetainThisTurn && !compute.ShouldRetainThisTurn &&
                rehearsal.Pile?.Type == PileType.Exhaust,
                "mock defense retains only the chosen attack and exhausts " + plus);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var cm = CombatManager.Instance;
            var turn = typeof(CombatManager).GetField("_turnState", flags)!.GetValue(cm);
            var flush = typeof(CombatManager).GetMethod("FlushPlayerHand", flags)!;
            var context = new HookPlayerChoiceContext(player, player.NetId, GameActionType.CombatPlayPhaseOnly);
            await (Task)flush.Invoke(cm, [turn, player, context])!;
            Check(Hand.Count == 1 && Hand.Single() == strike && whirlwind.Pile?.Type == PileType.Discard,
                "real end-turn flush keeps only the rehearsed attack " + plus);
            await Hook.AfterEnergyReset(state, player);
            Check(!strike.ShouldRetainThisTurn, "mock defense only retains for one turn " + plus);
            var copy = strike.CreateClone();
            await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, player);
            await Play(copy);
            Check(enemy.CurrentHp == 994, "copy cannot claim the original rehearsal " + plus);
            int energy = Energy;
            await Play(strike);
            Check(Energy == energy - 1 && enemy.CurrentHp == 982, "original replays once for one cost " + plus);
            await CardPileCmd.Add(strike, PileType.Hand);
            await Play(strike);
            Check(enemy.CurrentHp == 976, "rehearsal spent on first play " + plus);
        }

        foreach (var destination in new[] { PileType.Play, PileType.Discard, PileType.Draw })
        {
            await Reset();
            var strike = await Make<LabStrike>();
            await Play(await Make<MockDefense>());
            bool retainRemoved = false;
            strike.KeywordsChanged += () => retainRemoved |= !strike.ShouldRetainThisTurn;
            if (destination == PileType.Play) await Play(strike);
            else await CardPileCmd.Add(strike, destination);
            await CardPileCmd.Add(strike, PileType.Hand);
            Check(!strike.ShouldRetainThisTurn, "early departure also cancels rehearsal retain " + destination);
            Check(retainRemoved, "early departure notifies the UI of removed retain " + destination);
            strike.EndOfTurnCleanup();
            await Hook.AfterEnergyReset(state, player);
            await Play(strike);
            Check(enemy.CurrentHp == (destination == PileType.Play ? 988 : 994),
                "leaving hand cancels rehearsal even after retrieval " + destination);
        }

        await Reset();
        var unused = await Make<LabStrike>();
        await Play(await Make<MockDefense>());
        unused.EndOfTurnCleanup();
        await Hook.AfterEnergyReset(state, player);
        await Hook.AfterEnergyReset(state, player);
        await Play(unused);
        Check(enemy.CurrentHp == 994, "unused rehearsal expires even if the card remains in hand");

        await Reset();
        var retained = await Make<LabStrike>();
        CardCmd.ApplySingleTurnRetain(retained);
        await Play(await Make<MockDefense>());
        await CardPileCmd.Add(retained, PileType.Discard);
        await CardPileCmd.Add(retained, PileType.Hand);
        Check(retained.ShouldRetainThisTurn, "canceling rehearsal preserves retain from another source");

        await Reset();
        var paper = await Paper(3);
        var attack = await Make<LetItGo>();
        await Play(await Make<MockDefense>());
        attack.EndOfTurnCleanup();
        await Hook.AfterEnergyReset(state, player);
        await Play(attack);
        Check(paper.Tier == 4 && enemy.CurrentHp == 979, "replayed attack rechecks downgrade eligibility");
    }
}
