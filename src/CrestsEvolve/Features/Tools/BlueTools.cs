using System.Collections.Generic;
using CrestsEvolve.Features.Tools.Blue;

namespace CrestsEvolve.Features.Tools;

/// <summary>
/// 蓝色（战斗被动）工具目录。每个工具一个定义文件（Features/Tools/Blue/），
/// 等级 1/2/3 与后续功能在各自文件内登记。
/// </summary>
public static class BlueTools
{
    public static readonly IReadOnlyList<ToolDefinition> All = new[]
    {
        DazzleBindTool.Definition,
        DazzleBindUpgradedTool.Definition,
        MosscreepTool1.Definition,
        MosscreepTool2.Definition,
        FleaCharmTool.Definition,
        FracturedMaskTool.Definition,
        QuickbindTool.Definition,
        LongneedleTool.Definition,
        LavaCharmTool.Definition,
        RevengeCrystalTool.Definition,
        MultibindTool.Definition,
        PinstressTool.Definition,
        PoisonPouchTool.Definition,
        QuickSlingTool.Definition,
        ReserveBindTool.Definition,
        BrollySpikeTool.Definition,
        ThiefClawTool.Definition,
        SpoolExtenderTool.Definition,
        ZapImbuementTool.Definition,
        BellBindTool.Definition,
        WhiteRingTool.Definition,
        WispLanternTool.Definition,
        MaggotCharmTool.Definition,
    };
}
