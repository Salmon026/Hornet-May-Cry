namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Multibind（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class MultibindTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Multibind",
        IsBlue: true,
        Level1Effect: "治疗（Bind）变为2段动画，每段0.8秒、各回复2格面具，共4格（原版3格）；野兽纹章狂暴治疗上限变为4格",
        Level2Effect: "3段动画，共回6格，每段动画0.6秒；野兽女巫治疗上限变为6格",
        Level3Effect: "4段动画，共回8格，每段动画0.5秒；野兽女巫治疗上限变为8格",
        Level2Effects: new ToolEffectSpec(
            MultibindSegmentCount: 3,
            MultibindSegmentSeconds: 0.6f,
            MultibindHealPerSegment: 2,
            MultibindBeastWitchHealCap: 6),
        Level3Effects: new ToolEffectSpec(
            MultibindSegmentCount: 4,
            MultibindSegmentSeconds: 0.5f,
            MultibindHealPerSegment: 2,
            MultibindBeastWitchHealCap: 8),
        WhiteSlotEffects: new ToolEffectSpec(MultibindWhiteHealPerSegment: 3));
}
