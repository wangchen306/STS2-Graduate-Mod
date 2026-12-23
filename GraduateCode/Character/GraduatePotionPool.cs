using BaseLib.Abstracts;
using Graduate.GraduateCode.Extensions;
using Godot;

namespace Graduate.GraduateCode.Character;

public class GraduatePotionPool : CustomPotionPoolModel
{
    public override Color LabOutlineColor => Graduate.Color;
    

    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();
}