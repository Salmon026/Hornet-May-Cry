using System;
using System.Collections.Generic;

namespace CrestsEvolve.Core.UI;

/// <summary>
/// 补面罩行排布（99 上限需要多行）：每行最多 <see cref="DefaultMaxPerRow"/> 格，
/// 超过后换下一行。
/// </summary>
public static class MarkedMaskRowLayout
{
    public const int DefaultMaxPerRow = 11;

    public static IReadOnlyList<(int Row, int Column)> Compute(int count, int maxPerRow = DefaultMaxPerRow)
    {
        if (count <= 0) return Array.Empty<(int, int)>();
        var rowCapacity = Math.Max(1, maxPerRow);
        var result = new List<(int, int)>(count);
        for (var i = 0; i < count; i++)
        {
            result.Add((i / rowCapacity, i % rowCapacity));
        }
        return result;
    }
}
