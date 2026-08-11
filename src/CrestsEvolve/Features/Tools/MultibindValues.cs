namespace CrestsEvolve.Features.Tools;

/// <summary>多重缚丝器等级/白槽解析结果（纯数据，供 FSM 补丁与测试使用）。</summary>
public sealed record MultibindValues(
    int SegmentCount,
    int HealPerSegment,
    float SegmentSeconds,
    int BeastWitchHealCap);

/// <summary>
/// 把 ToolEffectSpec 解析为 Bind FSM 实际使用的数值；等级 0/1 非白槽回退原版
/// （2 段 × 0.8 秒 × 2 格，野兽/女巫上限 4）。
/// </summary>
public static class MultibindValuesResolver
{
    public static MultibindValues Resolve(int level, bool inWhiteSlot)
    {
        var spec = ToolCatalog.Find("Multibind")?.ResolveEffects(level, inWhiteSlot) ?? ToolEffectSpec.None;
        return new MultibindValues(
            SegmentCount: spec.MultibindSegmentCount > 0 ? spec.MultibindSegmentCount : 2,
            HealPerSegment: spec.MultibindWhiteHealPerSegment > 0
                ? spec.MultibindWhiteHealPerSegment
                : spec.MultibindHealPerSegment > 0 ? spec.MultibindHealPerSegment : 2,
            SegmentSeconds: spec.MultibindSegmentSeconds > 0f ? spec.MultibindSegmentSeconds : 0.8f,
            BeastWitchHealCap: spec.MultibindBeastWitchHealCap > 0 ? spec.MultibindBeastWitchHealCap : 4);
    }
}
