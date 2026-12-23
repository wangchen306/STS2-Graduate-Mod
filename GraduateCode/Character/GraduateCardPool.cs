using BaseLib.Abstracts;
using Graduate.GraduateCode.Extensions;
using Godot;

namespace Graduate.GraduateCode.Character;

public sealed class GraduateCardPool : CustomCardPoolModel
{
    public override string Title => Graduate.CharacterId;
    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();
    public override Color ShaderColor => new("36ad9d");
    public override Color DeckEntryCardColor => Graduate.Color;
    public override bool IsColorless => false;
}
