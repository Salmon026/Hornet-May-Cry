using BepInEx.Configuration;

namespace CrestsEvolve.Features.Rage;

public sealed record RageInputOptions(
    bool ManualSuperRageEnabled,
    string UpActionCandidates,
    string HealActionCandidates);

/// <summary>亡怒工具门控配置：白色工具 <c>Fury of the Fallen</c> 只门控全部亡怒效果。</summary>
public sealed record RageToolOptions(string ToolName);

/// <summary>
/// 亡怒输入配置：只允许游戏 inputActions 成员名，禁止固定物理键。
/// “治疗/缚丝”动作 = `HeroActions.Cast`（E1 静态证据），默认候选 cast,quickcast；
/// 找不到时手动超级亡怒自动禁用。
/// </summary>
public static class RageBinder
{
    public static RageToolOptions BindTool(ConfigFile config) => new(
        ToolName: config.Bind(
            "Rage",
            "ToolName",
            "Fury of the Fallen",
            "White tool that gates all rage effects (normal rage + super rage / rage plus).").Value);

    public static RageInputOptions BindInput(ConfigFile config) => new(
        ManualSuperRageEnabled: config.Bind(
            "Rage.Input",
            "ManualSuperRageEnabled",
            true,
            "Enable up+heal manual super rage (HUN-022 等；动作名待探针，U).").Value,
        UpActionCandidates: config.Bind(
            "Rage.Input",
            "UpActionCandidates",
            "up,moveUp,verticalUp,menuUp",
            "Comma-separated game inputActions member names for 'up' [U].").Value,
        HealActionCandidates: config.Bind(
            "Rage.Input",
            "HealActionCandidates",
            "cast,quickcast",
            "Comma-separated game inputActions member names for heal/bind (HeroActions.Cast is the original bind button, E1).").Value);
}
