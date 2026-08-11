using System;
using System.Collections.Generic;
using System.Linq;

namespace CrestsEvolve.Features.Tools;

/// <summary>
/// 全部黄/蓝工具目录（注册、查询、颜色）。
/// </summary>
public static class ToolCatalog
{
    public static readonly IReadOnlyList<ToolDefinition> All =
        BlueTools.All.Concat(WhiteTools.All).Concat(YellowTools.All).ToArray();

    public const string YellowColor = "#E8C14A";
    public const string BlueColor = "#5A9BD6";
    public const string WhiteColor = "#FFFFFF";

    public static string ColorHex(string toolName) =>
        WhiteTools.RingColorHexFor(toolName) ?? (
        BlueTools.All.Any(t => t.Name == toolName)
            ? BlueColor
            : WhiteTools.All.Any(t => t.Name == toolName)
                ? WhiteColor
                : YellowColor);

    public static ToolDefinition? Find(string toolName) =>
        All.FirstOrDefault(t => string.Equals(t.Name, toolName, StringComparison.Ordinal));

    public static string IconKey(string toolName) => "tool." + toolName.Replace(' ', '_');
}
