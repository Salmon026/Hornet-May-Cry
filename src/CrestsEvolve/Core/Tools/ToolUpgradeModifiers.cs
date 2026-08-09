namespace CrestsEvolve.Core.Tools;

/// <summary>
/// 工具升级后的运行时修饰结果。全部为纯数值，不引用游戏类型。
/// </summary>
public sealed record ToolUpgradeModifiers(
    string ToolId,
    ToolColorKind Color,
    int Level,
    double DamageMultiplier,
    double AmmoMultiplier,
    double CostMultiplier,
    double CooldownMultiplier)
{
    public static ToolUpgradeModifiers Identity(string toolId, ToolColorKind color) => new(
        toolId, color, 0, 1.0, 1.0, 1.0, 1.0);
}
