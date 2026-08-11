using BepInEx.Configuration;
using BepInEx.Logging;

namespace CrestsEvolve.Features.Passives;

/// <summary>
/// 被动效果总开关与分纹章开关；全部关闭 = 回到原版（什么都不增加）。
/// </summary>
public sealed class PassiveEffectOptions
{
    public bool Enabled { get; set; } = true;
    public string PassiveToolName { get; set; } = "Ionia";
    public bool Hunter { get; set; } = true;
    public bool Wanderer { get; set; } = true;
    public bool Reaper { get; set; } = true;
    public bool Beast { get; set; } = true;
    public bool Witch { get; set; } = true;
    public bool Architect { get; set; } = true;
    public bool Shaman { get; set; } = true;
    public bool SilkMother { get; set; } = true;
}

public static class PassiveEffectBinder
{
    public static PassiveEffectOptions Bind(ConfigFile config, ManualLogSource log)
    {
        var options = new PassiveEffectOptions
        {
            Enabled = config.Bind("Passives", "Enabled", true, "Master switch for all passive effects; disable to return to vanilla.").Value,
            PassiveToolName = config.Bind(
                "Passives", "PassiveToolName", "Ionia",
                "White tool that gates all crest passive effects.").Value,
            Hunter = config.Bind("Passives.Hunter", "Enabled", true, "Hunter passive (combo decay + HUD icon).").Value,
            Wanderer = config.Bind("Passives.Wanderer", "Enabled", true, "Wanderer passive (combo decay + HUD icon).").Value,
            Reaper = config.Bind("Passives.Reaper", "Enabled", true, "Reaper charge passive (HUD icon).").Value,
            Beast = config.Bind("Passives.Beast", "Enabled", true, "Beast enhancement timer passive (HUD icon).").Value,
            Witch = config.Bind("Passives.Witch", "Enabled", true, "Witch 10s cycle passive (HUD icon).").Value,
            Architect = config.Bind("Passives.Architect", "Enabled", true, "Architect 10s cycle passive (HUD icon).").Value,
            Shaman = config.Bind("Passives.Shaman", "Enabled", true, "Shaman 10s cycle passive (HUD icon).").Value,
            SilkMother = config.Bind("Passives.SilkMother", "Enabled", true, "Silk Mother stage/shield passive (crest-gated).").Value,
        };
        log.LogDebug($"[Passives] config bound: enabled={options.Enabled}");
        return options;
    }
}
