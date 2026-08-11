using CrestsEvolve.Features.Tools;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ToolLevelGateTests
{
    [Theory]
    [InlineData(2, false, true, true)]
    [InlineData(3, false, true, true)]
    [InlineData(2, true, true, true)]
    [InlineData(1, false, true, false)]
    [InlineData(1, true, true, true)]
    [InlineData(2, false, false, false)]
    [InlineData(3, true, false, false)]
    public void ShouldApply_RequiresEquippedAndLevelOrWhite(
        int level,
        bool white,
        bool equipped,
        bool expected)
    {
        Assert.Equal(expected, ToolLevelGate.ShouldApply(level, white, equipped));
    }
}
