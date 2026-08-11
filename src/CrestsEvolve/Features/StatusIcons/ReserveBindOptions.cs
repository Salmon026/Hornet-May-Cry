using BepInEx.Configuration;
using BepInEx.Logging;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>储备缚丝 2/3 级 + 白槽配置。</summary>
public sealed record ReserveBindOptions(bool Enabled);

public static class ReserveBindBinder
{
    public static ReserveBindOptions Bind(ConfigFile config, ManualLogSource log)
    {
        var options = new ReserveBindOptions(
            Enabled: config.Bind("ReserveBind", "Enabled", true, "Enable Reserve Bind extra free-bind restores (L2=1, L3=2) and white-slot kill charge.").Value);
        log.LogDebug($"[ReserveBind] config bound: enabled={options.Enabled}");
        return options;
    }
}
