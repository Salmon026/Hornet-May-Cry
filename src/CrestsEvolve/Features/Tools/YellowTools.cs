using System.Collections.Generic;
using CrestsEvolve.Features.Tools.Yellow;

namespace CrestsEvolve.Features.Tools;

/// <summary>
/// 黄色（探索/资源被动）工具目录。每个工具一个定义文件（Features/Tools/Yellow/），
/// 等级 1/2/3 与后续功能在各自文件内登记。
/// </summary>
public static class YellowTools
{
    public static readonly IReadOnlyList<ToolDefinition> All = new[]
    {
        WallclingTool.Definition,
        BarbedWireTool.Definition,
        CompassTool.Definition,
        DeadMansPurseTool.Definition,
        RosaryMagnetTool.Definition,
        MagnetiteDiceTool.Definition,
        ScuttlebraceTool.Definition,
        BoneNecklaceTool.Definition,
        ShellSatchelTool.Definition,
        SprintmasterTool.Definition,
        MusicianCharmTool.Definition,
        ThiefCharmTool.Definition,
        WeightedAnkletTool.Definition,
    };
}
