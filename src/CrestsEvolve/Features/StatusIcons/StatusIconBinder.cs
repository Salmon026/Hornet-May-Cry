using BepInEx.Configuration;
using BepInEx.Logging;
using CrestsEvolve.Features.Tools;

namespace CrestsEvolve.Features.StatusIcons;

public static class StatusIconBinder
{
    public static StatusIconOptions Bind(ConfigFile config, ManualLogSource log)
    {
        var options = new StatusIconOptions
        {
            Enabled = config.Bind("UI.StatusIcons", "Enabled", true, "Master switch: false disables the whole HUD icon system AND passive gameplay (returns to vanilla).").Value,
            RowAnchor = config.Bind("UI.StatusIcons", "RowAnchor", "auto", "Object path relative to BindOrbHudFrame where the vanilla equipped-tool row lives; 'auto' uses the fallback offset until the probe fills this in.").Value,
            FallbackOffset = config.Bind("UI.StatusIcons", "FallbackOffset", "0,-2.2,0", "Local position (x,y,z) used when RowAnchor is 'auto' or not found.").Value,
            Spacing = config.Bind("UI.StatusIcons", "Spacing", 1.1f, "Horizontal spacing between status icons.").Value,
            SkillSignalEnabled = config.Bind("UI.StatusIcons", "SkillSignalEnabled", true, "Enable the input probe that publishes skill-press events (candidate actions from SkillActionCandidates).").Value,
            SkillActionCandidates = config.Bind("UI.StatusIcons", "SkillActionCandidates", "cast", "Comma-separated native input action candidates for the skill key (probe).").Value,
            RequireSpecialMode = config.Bind("UI.StatusIcons", "RequireSpecialMode", false, "When true, the fire-blade window only counts inside the Reaper special mode (mode wiring lands later).").Value,
            LogHierarchyProbe = config.Bind("UI.StatusIcons", "LogHierarchyProbe", true, "Log the HUD child hierarchy once per HUD creation so the vanilla tool row path can be filled into RowAnchor.").Value,
        };

        var icons = new Dictionary<string, StatusIconEntryOptions>(StringComparer.Ordinal);
        foreach (var def in StatusIconDefaults.All)
        {
            var section = $"UI.StatusIcons.{def.Key}";
            var textureDefault = def.Texture ?? "placeholder";
            var enabledDefault = true;
            icons[def.Key] = new StatusIconEntryOptions(
                Enabled: config.Bind(section, "Enabled", enabledDefault, $"Show the {def.Key} icon.").Value,
                Max: config.Bind(section, "Max", def.Max, $"Maximum value for {def.Key}.").Value,
                ColorHex: config.Bind(section, "Color", def.ColorHex, $"Ring color for {def.Key} (hex #RRGGBB or #RRGGBBAA).").Value,
                IconColorHex: config.Bind(section, "IconColor", def.IconColorHex, $"Center icon tint for {def.Key} (hex #RRGGBB or #RRGGBBAA).").Value,
                Texture: config.Bind(section, "Texture", textureDefault, $"Texture source for {def.Key}: 'placeholder', a PNG file name under BepInEx/plugins/CrestsEvolve/Textures, an absolute path, or 'game:tool:<internal tool id>' (e.g. game:tool:Longneedle).").Value);

            // 旧运行配置里还是占位图/长爪默认时，迁移到新默认贴图。
            if (def.Texture != null &&
                (icons[def.Key].Texture == "placeholder" || icons[def.Key].Texture == "game:Longneedle"))
            {
                log.LogWarning($"[StatusIcons] migrating {def.Key} texture to '{def.Texture}' (stale config default).");
                icons[def.Key] = icons[def.Key] with { Texture = def.Texture };
            }
        }

        // 不灭之握固定 4/4：旧运行配置里可能残留 Max=10，强制收敛到 4。
        if (icons.TryGetValue(WitchGraspDriver.IconKey, out var grasp) && grasp.Max != 4)
        {
            log.LogWarning($"[StatusIcons] forcing {WitchGraspDriver.IconKey} max to 4 (不灭之握 4/4).");
            icons[WitchGraspDriver.IconKey] = grasp with { Max = 4 };
        }

        foreach (var tool in StatusIconDefaults.ToolIcons)
        {
            var key = StatusIconDefaults.ToolKey(tool.ToolName);
            var section = $"UI.StatusIcons.{key}";
            var textureDefault = "game:tool:" + tool.ToolName;
            var maxDefault = tool.ToolName == DiceToolState.ToolName
                ? 12
                : WhiteTools.IsWhiteTool(tool.ToolName)
                    ? 1
                    : 3;
            var max = config.Bind(
                section,
                "Max",
                maxDefault,
                $"Maximum value for equipped-tool icon {tool.ToolName}.").Value;
            if (WhiteTools.IsWhiteTool(tool.ToolName) && max != 1)
            {
                log.LogWarning($"[StatusIcons] migrating {key} max {max} -> 1 (white tools are 1/1).");
                max = 1;
            }
            icons[key] = new StatusIconEntryOptions(
                Enabled: config.Bind(section, "Enabled", true, $"Show the equipped-tool icon for {tool.ToolName}.").Value,
                Max: max,
                ColorHex: config.Bind(section, "Color", tool.ColorHex, $"Ring color for equipped-tool icon {tool.ToolName} (hex #RRGGBB or #RRGGBBAA).").Value,
                IconColorHex: config.Bind(section, "IconColor", "#FFFFFF", $"Center icon tint for {tool.ToolName}.").Value,
                Texture: config.Bind(section, "Texture", textureDefault, $"Texture source for {tool.ToolName}.").Value);
        }
        options.Icons = icons;

        log.LogDebug($"[StatusIcons] config bound: enabled={options.Enabled}, rowAnchor={options.RowAnchor}, icons={icons.Count}");
        return options;
    }
}
