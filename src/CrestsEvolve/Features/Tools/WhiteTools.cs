using System.Collections.Generic;
using System.Linq;

namespace CrestsEvolve.Features.Tools;

/// <summary>
/// 白色工具目录：只能进入白色槽位；佩戴时激活对应被动效果。
/// </summary>
public static class WhiteTools
{
    public const string IoniaName = "Ionia";

    /// <summary>不显示 HUD 图标的白色工具（仅亡者之怒保留 HUD 图标）。</summary>
    public static readonly IReadOnlyList<string> HiddenFromHud = new[]
    {
        IoniaName,
        "Void Heart",
        "Hiveblood",
        "Kingsoul",
        "Weaversong",
    };

    public sealed record WhiteToolSpec(string Name, string TextureFile, string RingColorHex);

    /// <summary>五个白色被动工具（用户 2026-08-11 指定：红/黑/黄/白/白，数量 1/1/1/1/1）。</summary>
    public static readonly IReadOnlyList<WhiteToolSpec> Specs = new[]
    {
        new WhiteToolSpec("Fury of the Fallen", "Fury_of_the_Fallen.png", "#B33A3A"),
        new WhiteToolSpec("Void Heart", "Void_Heart.png", "#333333"),
        new WhiteToolSpec("Hiveblood", "Hiveblood.png", "#E8C14A"),
        new WhiteToolSpec("Kingsoul", "Kingsoul.png", "#FFFFFF"),
        new WhiteToolSpec("Weaversong", "Weaversong.png", "#FFFFFF"),
    };

    public static readonly IReadOnlyList<ToolDefinition> All = BuildAll();

    public static bool IsWhiteTool(string toolName) =>
        All.Any(t => string.Equals(t.Name, toolName, System.StringComparison.Ordinal));

    public static bool IsWhiteToolIconKey(string key) =>
        All.Any(t => t.Name != IoniaName && ToolCatalog.IconKey(t.Name) == key);

    public static bool IsHiddenFromHud(string toolName) =>
        HiddenFromHud.Contains(toolName, System.StringComparer.Ordinal);

    public static string? RingColorHexFor(string toolName) =>
        toolName == IoniaName
            ? "#FFFFFF"
            : Specs.FirstOrDefault(s => s.Name == toolName)?.RingColorHex;

    private static IReadOnlyList<ToolDefinition> BuildAll()
    {
        var list = new List<ToolDefinition>
        {
            new(
                IoniaName,
                IsBlue: false,
                "White tool: used for white dice display and gates all crest passives."),
        };
        foreach (var spec in Specs)
        {
            list.Add(new ToolDefinition(spec.Name, IsBlue: false, $"White tool: {spec.Name}"));
        }
        return list;
    }
}
