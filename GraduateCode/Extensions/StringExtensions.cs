namespace Graduate.GraduateCode.Extensions;

public static class StringExtensions
{
    public static string ImagePath(this string path) => $"{MainFile.ResPath}/images/{path}";
    public static string PowerImagePath(this string path) => $"powers/{path}".ImagePath();
    public static string BigPowerImagePath(this string path) => $"powers/big/{path}".ImagePath();
    public static string RelicImagePath(this string path) => $"relics/{path}".ImagePath();
    public static string BigRelicImagePath(this string path) => $"relics/big/{path}".ImagePath();
    public static string PotionImagePath(this string path) => $"potions/{path}".ImagePath();
    public static string PotionOutlineImagePath(this string path) => $"potions/outline/{path}".ImagePath();
}
