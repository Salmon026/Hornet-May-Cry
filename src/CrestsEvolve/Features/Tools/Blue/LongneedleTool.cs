namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Longneedle（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class LongneedleTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Longneedle",
        IsBlue: true,
        Level1Effect: "针刺攻击判定长度+20%、宽度+7.5%（下劈范围同样增加）；女巫纹章下特殊倍率：长度×4.5%、宽度×26.5%",
        Level2Effect: "针刺攻击判定长度+40%、宽度+15%（下劈范围同样增加）；女巫纹章下特殊倍率：长度×9%、宽度×43%",
        Level3Effect: "针刺攻击判定长度+60%、宽度+22.5%（下劈范围同样增加）；女巫纹章下特殊倍率：长度×13.5%、宽度×69.5%",
        Level2Effects: new ToolEffectSpec(
            NailLengthMultiplier: 1.40,
            NailWidthMultiplier: 1.15,
            WitchNailLengthBonus: 0.09,
            WitchNailWidthBonus: 0.43),
        Level3Effects: new ToolEffectSpec(
            NailLengthMultiplier: 1.60,
            NailWidthMultiplier: 1.225,
            WitchNailLengthBonus: 0.135,
            WitchNailWidthBonus: 0.695),
        WhiteSlotEffects: new ToolEffectSpec(NailWhiteLengthMultiplier: 1.20));
}
