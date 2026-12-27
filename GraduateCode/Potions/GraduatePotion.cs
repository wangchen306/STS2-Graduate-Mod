using BaseLib.Abstracts;
using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Potions;
using BaseLib.Utils;
using Graduate.GraduateCode.Character;
using Graduate.GraduateCode.Extensions;

namespace Graduate.GraduateCode.Potions;

[Pool(typeof(GraduatePotionPool))]
public abstract class GraduatePotion : CustomPotionModel
{
    private protected Lab LabState => Lab.For(Owner);
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;
    public override bool PassesCustomUsabilityCheck => IsMutable && Owner?.Character is Scholar &&
        Owner.Creature.IsAlive && CombatManager.Instance.IsPartOfPlayerTurn(Owner) &&
        !CombatManager.Instance.IsOverOrEnding;

    private string ImageName => Id.Entry.RemovePrefix().ToLowerInvariant() + ".png";
    public override string? CustomPackedImagePath => ImageName.PotionImagePath();
    public override string? CustomPackedOutlinePath => ImageName.PotionOutlineImagePath();
    public override string? CustomLargeImagePath => ("large/" + ImageName).PotionImagePath();
}
