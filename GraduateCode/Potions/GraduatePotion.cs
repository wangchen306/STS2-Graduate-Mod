using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Graduate.GraduateCode.Character;
using Graduate.GraduateCode.Extensions;

namespace Graduate.GraduateCode.Potions;

[Pool(typeof(GraduatePotionPool))]
public abstract class GraduatePotion : CustomPotionModel
{
	public override string? CustomPackedImagePath =>
		$"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PotionImagePath();
	public override string? CustomPackedOutlinePath =>
		$"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PotionOutlineImagePath();
}