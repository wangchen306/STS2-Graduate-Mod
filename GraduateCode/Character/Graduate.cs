using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace Graduate.GraduateCode.Character;

public sealed class Graduate : PlaceholderCharacterModel
{
    public const string CharacterId = "Graduate";
    public static readonly Color Color = new("78e6cd");
    public override Color NameColor => Color;
    public override CharacterGender Gender => CharacterGender.Neutral;
    public override int StartingHp => 70;
    public override IEnumerable<CardModel> StartingDeck =>
    [
        .. Enumerable.Repeat(ModelDb.Card<LabStrike>(), 4),
        .. Enumerable.Repeat(ModelDb.Card<LabDefend>(), 4),
        ModelDb.Card<LiteratureReview>(), ModelDb.Card<GroupMeeting>()
    ];
    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<SeniorDrive>()];
    public override CardPoolModel CardPool => ModelDb.CardPool<GraduateCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<GraduateRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<GraduatePotionPool>();

    public override Control CustomIcon
    {
        get
        {
            var icon = NodeFactory<Control>.CreateFromResource(CustomIconTexturePath);
            icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return icon;
        }
    }

    private const string Art = "res://Graduate/images/charui/";
    public override string CustomVisualPath => "res://Graduate/battle.tscn";
    public override NCreatureVisuals CreateCustomVisuals() =>
        NodeFactory<NCreatureVisuals>.CreateFromResource(Art + "battle.png");
    public override string CustomRestSiteAnimPath => "res://Graduate/camp.tscn";
    public override string CustomMerchantAnimPath => "res://Graduate/merchant.tscn";
    public override string CustomIconTexturePath => Art + "portrait.png";
    public override string CustomIconOutlineTexturePath => Art + "portrait_outline.png";
    public override string CustomCharacterSelectBg => "res://Graduate/select.tscn";
    public override string CustomCharacterSelectIconPath => Art + "select.png";
    public override string CustomCharacterSelectLockedIconPath => Art + "select_locked.png";
    public override string CustomMapMarkerPath => Art + "marker.png";
}

