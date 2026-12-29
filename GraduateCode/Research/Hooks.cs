using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Graduate.GraduateCode.Research;

public sealed class GraduateRun : RunModel
{
    internal Player Student { get; set; } = null!;

    public override async Task BeforeCombatStart()
    {
        Lab lab = Lab.For(Student);
        lab.Begin();
        var ctx = new BlockingPlayerChoiceContext();
        await lab.Buffs.Begin(ctx);
        int training = lab.Record.StartingTraining;
        if (training > 0)
        {
            var creature = Student.Creature;
            await PowerCmd.Apply<StrengthPower>(ctx, creature, training, creature, null);
            await PowerCmd.Apply<DexterityPower>(ctx, creature, training, creature, null);
        }
    }

    public override Task AfterCombatVictory(CombatRoom room) =>
        Student.Creature.IsDead ? Task.CompletedTask : Lab.For(Student).Report(room.RoomType);

    public override bool TryModifyRestSiteOptions(Player player, ICollection<RestSiteOption> options)
    {
        if (player != Student) return false;
        options.Add(new OvernightOption(player));
        return true;
    }
}

public sealed partial class GraduateCombat : RunModel
{
    internal Player Student { get; set; } = null!;
    private Lab LabState => Lab.For(Student);

    public override async Task AfterEnergyReset(Player player)
    {
        if (player != Student) return;
        AdvanceRehearsals();
        LabState.Fight.NewTurn(LabState.Record);
        await LabState.Buffs.NewTurn(new BlockingPlayerChoiceContext());
        int debt = LabState.Fight.CollectAdvance();
        if (debt > 0) await PlayerCmd.LoseEnergy(debt, player);
        LabState.Update();
        if (LabState.Record.TurnBlock > 0)
            await CreatureCmd.GainBlock(player.Creature, LabState.Record.TurnBlock, ValueProp.Unpowered, null);
    }

    public override Task BeforeSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Student.Creature))
            LabState.Fight.EndTurn(LabState.InHand.Any(c => c is Draft));
        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Student.Creature)) return;
        LabState.Fight.ExpireGuarantees();
        if (LabState.Fight.NextResearchBonus != 0)
        {
            LabState.Fight.NextResearchBonus = 0;
            await PowerCmd.Remove<ParameterPower>(Student.Creature);
        }
        LabState.Update();
    }

    public override bool ShouldClearBlock(Creature creature) =>
        creature != Student.Creature || !LabState.Fight.KeepBlock;

    public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (oldPileType == PileType.Hand && pendingRehearsals.Remove(card)) card.InvokeKeywordsChanged();
        if (card is Manuscript && card.Owner == Student && (oldPileType == PileType.Hand || card.Pile?.Type == PileType.Hand))
            LabState.Update();
        return Task.CompletedTask;
    }

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card.Owner == Student
            ? playCount + (card is ResearchCard ? LabState.Fight.ExtraPlays : 0) + activeRehearsals.GetValueOrDefault(card)
            : playCount;

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        activeRehearsals.Remove(card);
        if (card.Owner == Student && card is ResearchCard)
        {
            LabState.Fight.ExtraPlays = 0;
            LabState.Update();
        }
        return Task.CompletedTask;
    }

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext ctx, ICombatState state) =>
        player == Student ? LabState.ReturnReserved(state) : Task.CompletedTask;

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card.Owner != Student) return false;
        if (card is Draft draft && LabState.Fight.HasGuarantee(draft.PaperNumber)) modifiedCost = 0;
        else if (card is Manuscript) modifiedCost = LabState.Fight.PaperCost((int)originalCost, card is Draft);
        else if (card is EditorLetter && LabState.InHand.Any(c => c is Revision)) modifiedCost = 0;
        else if (card is HardBinding) modifiedCost = Experiment.BindingCost((int)originalCost, LabState.InHand.Count());
        else if (card is ResearchCard && LabState.Fight.TomatoReady && Student.Equipped<TomatoClock>() != null)
            modifiedCost = Math.Max(0, originalCost - 1);
        return modifiedCost != originalCost;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Player != Student || !cardPlay.IsFirstInSeries) return Task.CompletedTask;
        var fight = LabState.Fight;
        if (cardPlay.Card is ResearchCard && fight.TomatoReady)
        {
            fight.TomatoReady = false;
            Student.Equipped<TomatoClock>()?.Flash();
        }
        if (cardPlay.Card is Manuscript) fight.BrushUses = 0;
        if (cardPlay.Card is Draft) fight.DraftDiscount = 0;
        return Task.CompletedTask;
    }
}

public sealed class OvernightOption(Player owner) : CustomRestSiteOption(owner)
{
    public override string OptionId => "GRADUATE_OVERNIGHT";
    public override string CustomIconPath => "res://Graduate/images/charui/overnight.png";
    public override LocString Description => Owner.Equipped<LabPass>() == null ? base.Description :
        new LocString("rest_site_ui", "OPTION_GRADUATE_OVERNIGHT.pass");

    public override async Task<bool> OnSelect()
    {
        await Lab.For(Owner).Overnight();
        if (Owner.Equipped<LabPass>() is { } pass && Owner.Deck.Cards.Any(Eligible))
        {
            var cards = await CardSelectCmd.FromDeckGeneric(Owner,
                new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, 1), Eligible);
            foreach (var card in cards)
            {
                pass.Flash();
                CardCmd.Upgrade(card);
            }
        }
        return true;
    }

    private static bool Eligible(CardModel card) => card is ResearchCard && card.IsUpgradable;
}
