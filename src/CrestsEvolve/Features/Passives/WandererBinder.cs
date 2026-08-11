using BepInEx.Configuration;
using BepInEx.Logging;

namespace CrestsEvolve.Features.Passives;

/// <summary>
/// 漫步者被动配置节（BepInEx F1）。
/// 旧 `WandererTest` 节自 0.21.0 起停用，不再读取。
/// </summary>
public static class WandererBinder
{
    public static WandererPassiveOptions Bind(ConfigFile config, ManualLogSource log)
    {
        var options = new WandererPassiveOptions(
            Enabled: config.Bind("Wanderer", "Enabled", true, "Enable the Wanderer passive (stacking layers, attack speed, range, parry crit).").Value,
            MaxLayers: config.Bind("Wanderer", "MaxLayers", 6, "Maximum passive layers.").Value,
            AttackSpeedPerLayer: config.Bind("Wanderer", "AttackSpeedPerLayer", 0.06, "Attack cycle speed increase per layer (time divided by 1 + perLayer * layers).").Value,
            RangeMultiplierAtMax: config.Bind("Wanderer", "RangeMultiplierAtMax", 1.25, "Nail attack X-scale multiplier while at max layers (range +25% default).").Value,
            DecayFirstDelaySeconds: config.Bind("Wanderer", "DecayFirstDelaySeconds", 6.0, "Seconds without dealing damage before the first layer decays.").Value,
            DecayIntervalSeconds: config.Bind("Wanderer", "DecayIntervalSeconds", 6.0, "Seconds between subsequent layer decays.").Value,
            ResetOnHeal: config.Bind("Wanderer", "ResetOnHeal", false, "Reset layers when the player heals (0.28.0: heal no longer clears by default).").Value,
            ResetOnDamage: config.Bind("Wanderer", "ResetOnDamage", false, "Reset layers when the player takes damage (final WAN-001 keeps this false).").Value);

        log.LogDebug($"[Wanderer] config bound: enabled={options.Enabled}, max={options.MaxLayers}, speedPerLayer={options.AttackSpeedPerLayer}, range={options.RangeMultiplierAtMax}");
        return options;
    }
}
