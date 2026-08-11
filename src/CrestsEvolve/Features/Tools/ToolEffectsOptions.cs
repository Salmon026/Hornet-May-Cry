using BepInEx.Configuration;
using BepInEx.Logging;

namespace CrestsEvolve.Features.Tools;

public sealed record ToolEffectsOptions(
    string DiceExclusiveCrest,
    float DiceBlockChancePercent,
    float DiceCritChancePercent);

public static class ToolEffectsBinder
{
    public static ToolEffectsOptions Bind(ConfigFile config, ManualLogSource log)
    {
        var options = new ToolEffectsOptions(
            DiceExclusiveCrest: config.Bind("Tools.Dice", "ExclusiveCrest", "wanderer", "Crest that turns Magnetite Dice white (crit mode).").Value,
            DiceBlockChancePercent: config.Bind("Tools.Dice", "BlockChancePercent", 40f, "Yellow dice block chance in percent (8/8 = 40%).").Value,
            DiceCritChancePercent: config.Bind("Tools.Dice", "CritChancePercent", 12f, "White dice crit chance in percent (12/12 = 12%).").Value);
        log.LogDebug($"[Tools] dice config bound: crest={options.DiceExclusiveCrest}");
        return options;
    }
}
