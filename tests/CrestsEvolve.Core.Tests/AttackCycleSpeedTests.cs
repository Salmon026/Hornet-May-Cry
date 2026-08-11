using CrestsEvolve.Core.State;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class AttackCycleSpeedTests
{
    [Fact]
    public void ZeroLayers_ReturnsOne()
    {
        Assert.Equal(1.0, AttackCycleSpeed.TimeFactor(0));
    }

    [Fact]
    public void SixLayers_UsesInverseOfOnePlusPerLayerTimesLayers()
    {
        Assert.Equal(1.0 / 1.36, AttackCycleSpeed.TimeFactor(6, 0.06), precision: 10);
    }

    [Fact]
    public void NonPositivePerLayer_ReturnsOne()
    {
        Assert.Equal(1.0, AttackCycleSpeed.TimeFactor(6, 0));
        Assert.Equal(1.0, AttackCycleSpeed.TimeFactor(6, -0.1));
    }
}
