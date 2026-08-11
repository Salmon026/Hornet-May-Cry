using System;
using System.Collections.Generic;
using System.Linq;
using CrestsEvolve.Features.Tools;

namespace CrestsEvolve.Features.StatusIcons;

public sealed record StatusIconEntryOptions(
    bool Enabled,
    int Max,
    string ColorHex,
    string Texture,
    string IconColorHex = "#FFFFFF");

/// <summary>
/// HUD 状态图标配置模型（纯数据，不引用 Unity）。
/// </summary>
public sealed class StatusIconOptions
{
    public bool Enabled { get; set; } = true;
    public string RowAnchor { get; set; } = "auto";
    public string FallbackOffset { get; set; } = "0,-2.2,0";
    public float Spacing { get; set; } = 1.1f;
    public bool SkillSignalEnabled { get; set; } = true;
    public string SkillActionCandidates { get; set; } = "cast";
    public bool RequireSpecialMode { get; set; }
    public bool LogHierarchyProbe { get; set; } = true;
    public IReadOnlyDictionary<string, StatusIconEntryOptions> Icons { get; set; } =
        StatusIconDefaults.CreateEntryDefaults();

    public StatusIconEntryOptions GetIcon(string key) =>
        Icons.TryGetValue(key, out var entry)
            ? entry
            : new StatusIconEntryOptions(true, 1, "#FFFFFF", "placeholder", "#FFFFFF");
}

public static class StatusIconDefaults
{
    public sealed record IconDefault(
        string Key,
        string Owner,
        int Max,
        string ColorHex,
        string IconColorHex = "#FFFFFF",
        string? Texture = null);

    /// <summary>
    /// 黄/蓝工具目录：内部 ToolItem.name -> 圆环颜色。
    /// </summary>
    public sealed record ToolIconDefault(string ToolName, string ColorHex);

    public const string YellowColor = "#E8C14A";
    public const string BlueColor = "#5A9BD6";
    public const string RedColor = "#B33A3A";
    public const string GreenColor = "#7FB069";

    public static readonly IReadOnlyList<IconDefault> All = new[]
    {
        new IconDefault("hunter.conqueror", "hunter", 12, YellowColor, Texture: "1.png"),
        new IconDefault("architect.charge", "architect-electrocute", 3, RedColor, Texture: "2.png"),
        new IconDefault("wanderer.combo", "wanderer", 6, YellowColor, Texture: "3.png"),
        new IconDefault("beast.enhancement", "beast", 10, RedColor, Texture: "4.png"),
        new IconDefault("beast.predator", "beast-predator", 10, RedColor, Texture: "16.png"),
        new IconDefault("witch.cycle", "witch", 4, GreenColor, Texture: "5.png"),
        new IconDefault("witch.swift", "witch-swift", 10, YellowColor, Texture: "10.png"),
        new IconDefault("architect.cycle", "architect", 10, BlueColor, Texture: "6.png"),
        new IconDefault("shaman.cycle", "shaman", 10, BlueColor, Texture: "7.png"),
        new IconDefault("shaman.phase", "shaman-phase", 8, BlueColor, Texture: "17.png"),
        new IconDefault("reaper.strong", "reaper-strong", 16, YellowColor, Texture: "9.png"),
        new IconDefault("reaper.subblade", "reaper-subblade", 3, RedColor, Texture: "11.png"),
        new IconDefault("reaper.fireblade", "reaper-fireblade", 3, RedColor, Texture: "game:tool:Flintslate"),
        new IconDefault("rage.fury", "rage", 1, RedColor, Texture: "placeholder"),
        new IconDefault("hunter.super-rage", "rage-plus", 10, "#FFFFFF", Texture: "placeholder"),
        new IconDefault("wanderer.super-rage", "rage-plus", 10, "#FFFFFF", Texture: "placeholder"),
    };

    private static readonly IReadOnlyList<ToolIconDefault> _toolIcons =
        ToolCatalog.All
            .Where(t => !WhiteTools.IsHiddenFromHud(t.Name))
            .Select(tool => new ToolIconDefault(tool.Name, ToolCatalog.ColorHex(tool.Name)))
            .ToArray();

    /// <summary>
    /// 黄/蓝工具目录（来自 Features/Tools/ToolCatalog）。
    /// </summary>
    public static IReadOnlyList<ToolIconDefault> ToolIcons => _toolIcons;

    public static string ToolKey(string toolName) => "tool." + toolName.Replace(' ', '_');

    public static string GetOwner(string key) =>
        All.FirstOrDefault(d => d.Key == key)?.Owner ?? "tool-equip";

    public static Dictionary<string, StatusIconEntryOptions> CreateEntryDefaults()
    {
        var result = new Dictionary<string, StatusIconEntryOptions>(StringComparer.Ordinal);
        foreach (var def in All)
        {
            var texture = def.Texture ?? "placeholder";
            var enabled = def.Key != "rage.fury";
            result[def.Key] = new StatusIconEntryOptions(enabled, def.Max, def.ColorHex, texture, def.IconColorHex);
        }
        foreach (var tool in ToolIcons)
        {
            var key = ToolKey(tool.ToolName);
            result[key] = new StatusIconEntryOptions(
                true,
                tool.ToolName == DiceToolState.ToolName ? 12 : WhiteTools.IsWhiteTool(tool.ToolName) ? 1 : 3,
                tool.ColorHex,
                "game:tool:" + tool.ToolName,
                "#FFFFFF");
        }
        return result;
    }
}
