using BepInEx.Configuration;
using BepInEx.Logging;
using System;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>建筑师电刑（ARC-051）：15 秒基础 +1 层，伤害 +1 层，满 3 层下一击燃爆。</summary>
public sealed record ArchitectElectrocuteOptions(
    bool Enabled,
    double ChargeDelaySeconds,
    int MaxLayers,
    double ExplosionRadius,
    double ExplosionDamageMultiplier);

public sealed record ArchitectOptions(ArchitectElectrocuteOptions Electrocute);

public static class ArchitectBinder
{
    public static ArchitectOptions Bind(ConfigFile config, ManualLogSource log)
    {
        var enabled = config.Bind("Architect.Electrocute", "Enabled", true, "Enable the Architect Electrocute passive (ARC-051).").Value;
        var delay = config.Bind("Architect.Electrocute", "ChargeDelaySeconds", 15.0, "Base seconds between +1 layers.").Value;
        var max = config.Bind("Architect.Electrocute", "MaxLayers", 3, "Layer cap.").Value;
        var radius = config.Bind("Architect.Electrocute", "ExplosionRadius", 3.0, "Explosion radius in meters ([待实测]).").Value;
        var multiplier = config.Bind("Architect.Electrocute", "ExplosionDamageMultiplier", 3.0, "Explosion damage multiplier over the triggering hit's base damage ([待实测]).").Value;
        var options = new ArchitectElectrocuteOptions(
            enabled,
            Math.Max(0.1, delay),
            Math.Max(1, max),
            Math.Max(0.1, radius),
            Math.Max(0.0, multiplier));
        log.LogDebug($"[Architect] config bound: {options}");
        return new ArchitectOptions(options);
    }
}
