using System.Reflection;
using BaseLib.Patches.Saves;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;

namespace Graduate.GraduateCode;

[ModInitializer(nameof(Initialize))]
public static class MainFile
{
    public const string ModId = "Graduate";
    public const string ResPath = "res://Graduate";
    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } = new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    public static void Initialize()
    {
        ExtendedSaveTypes.RegisterSavedValue<Player, string>("Graduate_JournalV1",
            player => player.Character is Scholar ? Lab.For(player).Record.Save() : null,
            (player, value) => { if (player.Character is Scholar) Lab.For(player).Record = Journal.Load(value); },
            (writerValue, writer) => writer.WriteString(writerValue), reader => reader.ReadString());

        // Some hooks visit both subscriber lists. Keep their responsibilities disjoint.
        ModHelper.SubscribeForRunStateHooks(ModId, state => state.Players.Where(Lab.Active)
            .Select(player => Lab.For(player).RunHooks));
        ModHelper.SubscribeForCombatStateHooks(ModId, state => state.Players.Where(Lab.Active)
            .Select(player => Lab.For(player).CombatHooks));
        new Harmony(ModId).PatchAll(Assembly.GetExecutingAssembly());
        Logger.Info("Graduate initialized");
    }
}
