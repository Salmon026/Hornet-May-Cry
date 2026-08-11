namespace CrestsEvolve.Features.Tools.Yellow;

/// <summary>
/// Sprintmaster (yellow) level definitions, from xlsx row 36.
/// Level 1 = vanilla; levels 2/3 use vanilla-proportional speed multipliers (user-confirmed):
/// sprint base x2.0/x2.5 (+100%/+150%), scuttle synergy x1.54/x1.81 (+54%/+81%).
/// White slot (no silk while sprinting) is wired via CheatManager.IsSilkDrainDisabled.
/// </summary>
public static class SprintmasterTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Sprintmaster",
        IsBlue: false,
        Level1Effect: "地面冲刺/疾跑速度+34%；约每6秒疾跑消耗1缕丝线（中断4秒内续跑会累计计时）；空中无加成也不消耗；搭配迅捷脊锁时其爬行速度+27%。",
        Level2Effect: "地面冲刺/疾跑速度+100%（原版+50%等比放大）；搭配迅捷脊锁时其爬行速度+54%。",
        Level3Effect: "地面冲刺/疾跑速度+150%；搭配迅捷脊锁时其爬行速度+81%。",
        Level2Effects: new ToolEffectSpec(
            SprintmasterSpeedMultiplier: 2.0,
            SprintmasterScuttleSpeedMultiplier: 1.54),
        Level3Effects: new ToolEffectSpec(
            SprintmasterSpeedMultiplier: 2.5,
            SprintmasterScuttleSpeedMultiplier: 1.81),
        WhiteSlotEffects: new ToolEffectSpec(SprintmasterWhiteNoSilkCost: true));
}
