namespace CrestsEvolve.Features.Tools;

/// <summary>
/// 工具等级效果的统一生效门控（C3）：必须佩戴对应工具，且达到 L2/L3 或处于白槽。
/// 避免国王之魂/编织者之歌/猎手满层把等级抬高后，未佩戴的工具也被 FSM 补丁修改。
/// </summary>
public static class ToolLevelGate
{
    public static bool ShouldApply(int level, bool white, bool equipped) =>
        equipped && (level >= 2 || white);
}
