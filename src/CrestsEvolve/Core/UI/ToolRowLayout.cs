using System;
using System.Collections.Generic;
using System.Linq;

namespace CrestsEvolve.Core.UI;

public sealed record ToolRowLayout(float StartX, float RowY, float Spacing);

/// <summary>
/// 原版工具行“行尾追加”布局计算（纯逻辑）：
/// 间距优先取原版图标相邻间距的平均值（钳制 0.5~3），取不到回退配置间距。
/// </summary>
public static class ToolRowLayoutCalculator
{
    public const float MinSpacing = 0.5f;
    public const float MaxSpacing = 3f;

    public static ToolRowLayout Calculate(
        IReadOnlyList<float> iconPositionsX,
        float? referenceY,
        float fallbackSpacing,
        float fallbackStartX)
    {
        if (fallbackSpacing <= 0) throw new ArgumentOutOfRangeException(nameof(fallbackSpacing));

        var spacing = fallbackSpacing;
        var startX = fallbackStartX;

        if (iconPositionsX != null && iconPositionsX.Count > 0)
        {
            var sorted = iconPositionsX.Distinct().OrderBy(x => x).ToArray();
            if (sorted.Length >= 2)
            {
                var gap = (sorted[^1] - sorted[0]) / (sorted.Length - 1);
                if (gap > 0.01f) spacing = Math.Clamp(gap, MinSpacing, MaxSpacing);
            }
            startX = sorted[^1] + spacing;
        }

        return new ToolRowLayout(startX, referenceY ?? 0f, spacing);
    }
}
