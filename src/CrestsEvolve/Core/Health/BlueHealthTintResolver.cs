using System;

namespace CrestsEvolve.Core.Health;

public enum BlueHealthTintKind { None, Red, Green }

/// <summary>
/// 蓝血面罩染色判定（纯逻辑）：当前纹章 + 是否紫血决定是否染红/绿。
/// 紫血（Is Poison=true，例如花芯囊 Pimpilo + 等离子药瓶）永远不参与染色。
/// </summary>
public static class BlueHealthTintResolver
{
    public static bool IsBeastCrest(string crestId) =>
        string.Equals(crestId, "Warrior", StringComparison.OrdinalIgnoreCase)
        || string.Equals(crestId, "Beast", StringComparison.OrdinalIgnoreCase);

    public static bool IsWitchCrest(string crestId) =>
        string.Equals(crestId, "Witch", StringComparison.OrdinalIgnoreCase);

    public static BlueHealthTintKind Resolve(string crestId, bool isPoison)
    {
        if (isPoison) return BlueHealthTintKind.None;
        if (IsBeastCrest(crestId)) return BlueHealthTintKind.Red;
        if (IsWitchCrest(crestId)) return BlueHealthTintKind.Green;
        return BlueHealthTintKind.None;
    }
}
