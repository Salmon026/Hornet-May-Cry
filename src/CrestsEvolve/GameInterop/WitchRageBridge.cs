using System;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 女巫普通亡怒（WIT-020~023）静态桥。默认惰性值保证未接线时按原版运行。
/// </summary>
public static class WitchRageBridge
{
    public static Func<bool> IsActive { get; set; } = () => false;

    /// <summary>冲刺造成伤害 = 当前平A伤害 × 倍率（WIT-020）。</summary>
    public static Func<double> DashDamageMultiplier { get; set; } = () => 1.0;

    /// <summary>冲刺每命中恢复丝线数（WIT-024 亡怒plus；普通亡怒为 0）。</summary>
    public static Func<int> DashSilkPerHit { get; set; } = () => 0;

    /// <summary>锯齿环命中暴击率（WIT-021）。</summary>
    public static Func<double> SawbladeCritChance { get; set; } = () => 0.0;

    /// <summary>锯齿环工具 ID（WIT-021）。</summary>
    public static Func<string> SawbladeToolId { get; set; } = () => "Brolly Spike";

    /// <summary>缚丝回血技能命中伤害倍率（WIT-022）。</summary>
    public static Func<double> BindDamageMultiplier { get; set; } = () => 1.5;

    /// <summary>缚丝回血技能命中框范围倍率（WIT-022）。</summary>
    public static Func<double> BindRangeMultiplier { get; set; } = () => 1.5;

    /// <summary>是否启用命中框缩放旁路（U 启发式，失败时只保留伤害 ×1.5）。</summary>
    public static Func<bool> ScaleBindRange { get; set; } = () => true;
}
