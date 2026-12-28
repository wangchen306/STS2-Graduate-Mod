using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Combat;

namespace Graduate.GraduateCode.Research;

internal static class Inventory
{
    public static T? Equipped<T>(this Player player) where T : GraduateRelic =>
        player.Relics.OfType<T>().FirstOrDefault(r => !r.IsMelted);
}

internal sealed partial class Lab
{
    private static readonly ConditionalWeakTable<Player, Lab> Labs = new();
    public static Lab For(Player p) => Labs.GetValue(p, key => new Lab(key));
    public static bool Active(Player p) => p.Character is Scholar && p.IsActiveForHooks;

    private readonly Player player;
    private readonly List<CardPileAddResult> deferredPreviews = [];
    private const float DraftPreviewSeconds = 0.65f;
    public Journal Record { get; set; } = new();
    public Experiment Fight { get; private set; } = new();
    public GraduateRun RunHooks { get; }
    public GraduateCombat CombatHooks { get; }
    public ResearchBuffs Buffs { get; }
    public event Action? Changed;
    public event Action<int, int, int>? ProgressGained;
    public IEnumerable<Manuscript> Deck => player.Deck.Cards.OfType<Manuscript>();
    public IEnumerable<Manuscript> InHand => player.PlayerCombatState?.Hand.Cards.OfType<Manuscript>() ?? [];

    private Lab(Player owner)
    {
        player = owner;
        Buffs = new ResearchBuffs(player, this);
        RunHooks = (GraduateRun)ModelDb.RunModel<GraduateRun>().MutableClone();
        CombatHooks = (GraduateCombat)ModelDb.RunModel<GraduateCombat>().MutableClone();
        RunHooks.Student = CombatHooks.Student = owner;
    }

    public void Update()
    {
        Changed?.Invoke();
        if (player.PlayerCombatState is { } combat)
            foreach (var card in combat.Hand.Cards.OfType<GraduateCard>().ToArray())
                card.InvokeEnergyCostChanged();
    }

    public void Begin()
    {
        CombatHooks.ClearRehearsals();
        deferredPreviews.Clear();
        reserved.Clear();
        Fight = new Experiment();
        Fight.Start(Record, Deck.OfType<Draft>().Select(c => c.PaperNumber),
            player.RunState.CurrentRoom?.RoomType == RoomType.Boss);
        Update();
    }

    public async Task Report(RoomType room)
    {
        if (Fight.Settled) return;
        foreach (var result in deferredPreviews)
            if (result.cardAdded.Pile?.Type == PileType.Deck)
                CardCmd.PreviewCardPileAdd(result, DraftPreviewSeconds);
        deferredPreviews.Clear();
        int points = room switch { RoomType.Elite => 2, RoomType.Boss => 3, _ => 1 };
        var written = Fight.Victory(Record, Deck.OfType<Draft>().Select(c => c.PaperNumber), points);
        foreach (var card in Deck.OfType<Draft>())
            if (Record.Find(card.PaperNumber) is { } entry) card.Tier = entry.Tier;
        await Write(written, null, points);
        reserved.Clear();
        if (Record.VictoryHeal > 0) await CreatureCmd.Heal(player.Creature, Record.VictoryHeal);
        if (Record.Gold > 0) await PlayerCmd.GainGold(Record.Gold, player);
    }

    public Task Overnight() => Write(Record.AddProgress(4), null, 4);

    public async Task<int> Research(PlayerChoiceContext context, int amount)
    {
        int previous = Record.Progress;
        var written = Fight.Research(Record, amount);
        int gain = Record.Progress - previous + written.Count * Journal.Threshold;
        int turnAction = Fight.ThisTurn;
        var combat = player.Creature.CombatState;
        await Write(written, combat, gain, gain - amount);
        if (combat == null || player.Creature.IsDead) return written.Count;
        await Buffs.OnResearch();
        // The journal allocates a number once per new draft, even when it overflows the hand.
        if (written.Count > 0 && player.Creature.GetPower<DeadlinePressurePower>() is { } deadline)
            foreach (var _ in written)
                await deadline.Trigger(context, player);

        if (player.Creature.GetPower<NegativePower>() is { } negative)
        {
            negative.ShowTrigger();
            await CreatureCmd.GainBlock(player.Creature, negative.Amount, ValueProp.Unpowered, null);
        }

        var disk = player.Equipped<LegacyDisk>();
        RelicModel? drive = disk ?? (RelicModel?)player.Equipped<SeniorDrive>();
        int draw = Fight.DriveDraw(disk != null, InHand.Any());
        if (drive != null && draw > 0)
        {
            drive.Flash();
            await ResearchBuffs.Consume(disk == null ? player.Creature.GetPower<SeniorDrivePower>() :
                player.Creature.GetPower<LegacyDiskPower>());
            await CardPileCmd.Draw(context, draw, player);
        }
        if (player.Equipped<MultiPipette>() is { } pipette)
        {
            pipette.Refresh();
            if (Fight.Actions % 3 == 0)
            {
                pipette.Flash();
                await CardPileCmd.Draw(context, player);
            }
        }
        if (turnAction == 3 && player.Creature.GetPower<LabScriptPower>() is { } script)
            await script.Trigger(context, player);
        return written.Count;
    }

    private async Task Write(List<Paper> papers, ICombatState? combat, int gain, int bonus = 0)
    {
        if (gain > 0) ProgressGained?.Invoke(gain, bonus, papers.Count);
        foreach (var paper in papers) await Place<Draft>(paper, combat);
        Update();
    }

    private async Task Place<T>(Paper paper, ICombatState? combat, bool free = false) where T : Manuscript
    {
        var card = player.RunState.CreateCard<T>(player);
        card.PaperNumber = paper.Number;
        card.Tier = paper.Tier;
        var result = await CardPileCmd.Add(card, PileType.Deck, skipVisuals: combat != null);
        if (!result.success || result.cardAdded is not Manuscript added) return;
        if (added is Draft)
        {
            // Lethal attacks can still grant research while the game suppresses card previews.
            if (combat != null && CombatManager.Instance.IsEnding)
            {
                deferredPreviews.Add(result);
                return;
            }
            CardCmd.PreviewCardPileAdd(result, DraftPreviewSeconds);
        }
        if (combat == null) return;
        var copy = combat.CloneCard(added);
        copy.DeckVersion = added;
        if (free) copy.EnergyCost.SetThisTurn(0);
        await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, player);
    }

    // Claim the transition before awaiting game effects. Replays and clones share the same number.
    public async Task Resolve(PlayerChoiceContext context, Manuscript card, CardPlay play)
    {
        int id = card.PaperNumber;
        bool draft = card is Draft;
        var originals = Deck.Where(c => c.PaperNumber == id).Cast<CardModel>().ToArray();
        if (originals.Length == 0 || !Fight.AdvancePaper(Record, id, draft)) return;

        reserved.RemoveAll(number => number == id);
        var copies = player.PlayerCombatState!.AllPiles.Where(p => p.Type != PileType.Play)
            .SelectMany(p => p.Cards).OfType<Manuscript>().Where(c => c.PaperNumber == id).ToArray();
        if (copies.Length > 0) await CardPileCmd.RemoveFromCombat(copies);
        await CardPileCmd.RemoveFromDeck(originals, showPreview: false);

        if (draft)
        {
            await CreatureCmd.GainBlock(player.Creature, card.DynamicVars.Block, play);
            var pen = Fight.FirstSubmission ? player.Equipped<RedPen>() : null;
            Fight.FirstSubmission = false;
            pen?.Flash();
            bool free = Fight.Redeem(id) || pen != null;
            await Place<Revision>(Record.Find(id)!.Value, player.Creature.CombatState, free);
        }
        else
        {
            if (player.Creature.GetPower<ReimbursementPower>() is { } reimbursement)
            {
                reimbursement.ShowTrigger();
                await PlayerCmd.GainEnergy(reimbursement.Amount, player);
            }
            foreach (var news in PileType.Discard.GetPile(player).Cards.OfType<Bulletin>().ToArray())
            {
                news.EnergyCost.SetThisTurn(0);
                await CardPileCmd.Add(news, PileType.Hand);
            }
            foreach (var letter in player.Creature.GetPowerInstances<AcceptancePower>().ToArray())
                await letter.Trigger(context, player);
            if (player.Creature.GetPower<ResearchSeriesPower>() is { } series)
                await series.Trigger(context, this);
        }
        Update();
    }
}
