using BepInEx.Configuration;
using BepInEx.Logging;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>碎面甲 6/6 HUD 配置。</summary>
public sealed record FracturedMaskOptions(bool Enabled, int MaxCharges);

public static class FracturedMaskBinder
{
    public static FracturedMaskOptions Bind(ConfigFile config, ManualLogSource log)
    {
        var options = new FracturedMaskOptions(
            Enabled: config.Bind("FracturedMask", "Enabled", true, "Enable the Fractured Mask 6/6 HUD charges and auto-repair.").Value,
            MaxCharges: config.Bind("FracturedMask", "MaxCharges", 6, "Maximum Fractured Mask charges.").Value);
        log.LogDebug($"[FracturedMask] config bound: enabled={options.Enabled}, max={options.MaxCharges}");
        return options;
    }
}
