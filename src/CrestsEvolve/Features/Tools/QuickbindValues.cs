namespace CrestsEvolve.Features.Tools;

/// <summary>注丝套针 Bind 时长因子解析（Bind FSM `Quick Bind?` 的 FloatMultiply 乘数）。</summary>
public sealed record QuickbindValues(double DurationFactor);

public static class QuickbindValuesResolver
{
    /// <summary>
    /// 等级1=0.6（原版 +40%）；等级2=0.2（+80%）；等级3=0.1（+120%，钳制下限）；
    /// 白槽在基础因子上额外 ×0.6（+40%），下限 0.05。
    /// </summary>
    public static QuickbindValues Resolve(int level, bool inWhiteSlot)
    {
        var spec = ToolCatalog.Find("Quickbind")?.ResolveEffects(level, inWhiteSlot) ?? ToolEffectSpec.None;
        var factor = spec.QuickBindDurationFactor > 0.0 ? spec.QuickBindDurationFactor : 0.6;
        if (spec.QuickBindWhiteExtra)
        {
            factor *= 0.6;
        }
        return new QuickbindValues(factor < 0.05 ? 0.05 : factor);
    }
}
