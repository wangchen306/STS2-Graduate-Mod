using Graduate.GraduateCode.Cards;
using Graduate.GraduateCode.Potions;
using Graduate.GraduateCode.Relics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using Strength = MegaCrit.Sts2.Core.Models.Powers.StrengthPower;
using Vulnerable = MegaCrit.Sts2.Core.Models.Powers.VulnerablePower;

internal sealed partial class ExpansionChecks
{
    private async Task AttackChecks()
    {
        static string Preview(CardModel card, Creature? target)
        {
            card.UpdateDynamicVarPreview(CardPreviewMode.Normal,target,card.DynamicVars);
            return System.Text.RegularExpressions.Regex.Replace(card.GetDescriptionForPile(PileType.Hand,target),
                @"\[[^\]]+\]","");
        }

        static void Plan(Creature creature, params AbstractIntent[] intents)
        {
            var monster=creature.Monster!;
            if (monster.MoveStateMachine==null) monster.SetUpForCombat();
            monster.SetMoveImmediate(new MoveState("TEST_ATTACK",_=>Task.CompletedTask,intents),forceTransition:true);
        }

        foreach (bool plus in new[]{false,true})
        {
            await Reset();
            state.RoundNumber++;
            await RelicCmd.Obtain<SecondMonitor>(player);
            await Drink<InstantCoffee>();
            int research=plus?2:1, strike=plus?6:4;
            await Play(await Make<MachineTime>(plus));
            Check(Fight.Actions==4 && Progress==3+research && Energy==10 && enemy.CurrentHp==1000-2*strike,
                "coffee preserves first play, monitor repeats damage only "+plus);
            player.RemoveRelicInternal(player.GetRelic<SecondMonitor>()!);
            await Play(await Make<MachineTime>(plus));
            Check(Fight.Actions==4 && enemy.CurrentHp==1000-3*strike,"later machine time only attacks "+plus);
            state.RoundNumber++;
            await Hook.AfterEnergyReset(state,player);
            await Play(await Make<MachineTime>(plus));
            Check(Fight.ThisTurn==1 && Progress==3+2*research,"machine time again next turn "+plus);

            await Reset(10);
            state.RoundNumber++;
            int basis=plus?8:5;
            var midterm=await Make<MidtermCheck>(plus);
            Check(Preview(midterm,enemy).EndsWith($"\n造成 {basis+10} 点伤害。"),"midterm initial preview "+plus);
            await Play(await Make<MachineTime>(true));
            Check(Progress==0 && Hand.OfType<Draft>().Count()==1 &&
                Preview(midterm,enemy).EndsWith($"\n造成 {basis} 点伤害。"),"midterm updates after draft "+plus);
            await Play(midterm);
            Check(enemy.CurrentHp==1000-6-basis && Energy==9,"machine time then midterm "+plus);

            await Reset(10);
            state.RoundNumber++;
            await Play(await Make<MidtermCheck>(plus));
            await Play(await Make<MachineTime>(true));
            Check(enemy.CurrentHp==1000-basis-10-6 && Progress==10 && Fight.Actions==0 && Energy==9,
                "a non-research first card prevents machine time research "+plus);

            await Reset();
            var other=state.CreateCreature(ModelDb.Monster<BigDummy>().ToMutable(),CombatSide.Enemy,null);
            state.AddCreature(other);
            int hp=other.CurrentHp, area=plus?9:6;
            await Paper();
            await Paper();
            await Play(await Make<DoubleBlindReview>(plus));
            Check(enemy.CurrentHp==1000-area && other.CurrentHp==hp-area,"two drafts give one all-enemy hit "+plus);
            await Play(await Paper());
            await Play(await Paper());
            await Play(await Make<DoubleBlindReview>(plus));
            Check(enemy.CurrentHp==1000-3*area && other.CurrentHp==hp-3*area,
                "multiple papers of both stages grant exactly one extra all-enemy hit "+plus);
            await Play(await Make<RankingUpdate>());
            await Play(await Make<DoubleBlindReview>(plus));
            Check(enemy.CurrentHp==1000-4*area && other.CurrentHp==hp-4*area,
                "after returning all revisions the second hit disappears "+plus);

            int hit=plus?7:5;
            Plan(other,new MultiAttackIntent(10,8));
            Plan(enemy,new BuffIntent());
            var defense=await Make<ReverseDefense>(plus);
            Check(!Preview(defense,null).Contains("当前") && Preview(defense,enemy).EndsWith($"当前 {hit} × 1，共 {hit} 点伤害。")
                && Preview(defense,other).EndsWith($"当前 {hit} × 9，共 {hit*9} 点伤害。"),
                "reverse defense preview switches targets "+plus);
            hp=enemy.CurrentHp;
            await Play(defense);
            Check(enemy.CurrentHp==hp-hit,"ignore attacks planned by other enemies "+plus);
            Plan(enemy,new SingleAttackIntent(5),new BuffIntent());
            await Play(await Make<ReverseDefense>(plus));
            Check(enemy.CurrentHp==hp-3*hit,"single attack plus buff grants one extra hit "+plus);
            Plan(enemy,new MultiAttackIntent(5,3));
            await PowerCmd.Apply<Strength>(_ctx,Self,2,Self,null);
            await PowerCmd.Apply<Vulnerable>(_ctx,enemy,1,Self,null);
            int perHit=(hit+2)*3/2;
            defense=await Make<ReverseDefense>(plus);
            Check(Preview(defense,enemy).EndsWith($"当前 {perHit} × 4，共 {perHit*4} 点伤害。"),
                "reverse defense rounds per hit with strength and vulnerable "+plus);
            await Play(defense);
            Check(enemy.CurrentHp==hp-3*hit-4*perHit,"reverse defense hits four times against 5x3 "+plus);
            Plan(enemy,new HiddenIntent());
            state.RemoveCreature(other);
        }
    }
}
