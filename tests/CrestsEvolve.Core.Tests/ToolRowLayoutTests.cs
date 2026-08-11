using CrestsEvolve.Core.UI;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ToolRowLayoutTests
{
    [Fact]
    public void EmptyRow_UsesFallbacks()
    {
        var layout = ToolRowLayoutCalculator.Calculate(Array.Empty<float>(), null, 1.1f, 5f);

        Assert.Equal(5f, layout.StartX);
        Assert.Equal(0f, layout.RowY);
        Assert.Equal(1.1f, layout.Spacing);
    }

    [Fact]
    public void SingleIcon_StartsAfterItWithFallbackSpacing()
    {
        var layout = ToolRowLayoutCalculator.Calculate(new[] { 3f }, 2f, 1.1f, 0f);

        Assert.Equal(4.1f, layout.StartX);
        Assert.Equal(2f, layout.RowY);
        Assert.Equal(1.1f, layout.Spacing);
    }

    [Fact]
    public void UniformRow_UsesAverageGapAsSpacing()
    {
        var layout = ToolRowLayoutCalculator.Calculate(new[] { 0f, 1f, 2f }, -1.5f, 1.1f, 0f);

        Assert.Equal(1f, layout.Spacing);
        Assert.Equal(3f, layout.StartX);
        Assert.Equal(-1.5f, layout.RowY);
    }

    [Fact]
    public void Spacing_IsClamped()
    {
        var layout = ToolRowLayoutCalculator.Calculate(new[] { 0f, 10f }, 0f, 1.1f, 0f);

        Assert.Equal(ToolRowLayoutCalculator.MaxSpacing, layout.Spacing);
        Assert.Equal(13f, layout.StartX);
    }

    [Fact]
    public void UnsortedPositions_AreSortedBeforeMeasuring()
    {
        var layout = ToolRowLayoutCalculator.Calculate(new[] { 5f, 0f, 3f }, 0f, 1.1f, 0f);

        Assert.Equal(2.5f, layout.Spacing);
        Assert.Equal(7.5f, layout.StartX);
    }
}
