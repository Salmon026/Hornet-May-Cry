namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Quickbind（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class QuickbindTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Quickbind",
        IsBlue: true,
        Level1Effect: "治疗（Bind）速度+40%；同时加快野兽纹章、女巫纹章的治疗",
        Level2Effect: "治疗（Bind）速度+80%；同时加快野兽纹章、女巫纹章的治疗",
        Level3Effect: "治疗（Bind）速度+120%；同时加快野兽纹章、女巫纹章的治疗",
        Level2Effects: new ToolEffectSpec(QuickBindDurationFactor: 0.2),
        Level3Effects: new ToolEffectSpec(QuickBindDurationFactor: 0.1),
        WhiteSlotEffects: new ToolEffectSpec(QuickBindWhiteExtra: true));
}
