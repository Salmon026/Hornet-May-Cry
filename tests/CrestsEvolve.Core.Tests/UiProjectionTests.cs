using CrestsEvolve.UI;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class UiProjectionTests
{
    [Fact]
    public void Revision_DistinguishesProjections()
    {
        var first = new UiProjection(
            "hunter", 0, 0, 0, 0, 0, 0, 0, 0, 0,
            false, false, false, 0, 0, 0, 1);
        var second = first with { Revision = 2 };

        Assert.NotEqual(first, second);
        Assert.Equal(2, second.Revision);
    }

    [Fact]
    public void HorizontalFields_ArePartOfProjection()
    {
        var projection = new UiProjection(
            "hunter", 6, 3.5, 12, 2, 3, 1, 4, 5, 6,
            true, true, true, 2, 6, 4.2, 7);

        Assert.Equal(2, projection.RedMarkedHealth);
        Assert.Equal(3, projection.GreenMarkedHealth);
        Assert.Equal(1, projection.PurpleMarkedHealth);
        Assert.Equal(4, projection.BlueMarkedHealth);
        Assert.Equal(5, projection.RedOverflow);
        Assert.Equal(6, projection.GreenOverflow);
        Assert.Equal(2, projection.CharmLevelOffset);
        Assert.Equal(6, projection.SilkShieldRemaining);
        Assert.Equal(4.2, projection.RageRemainingSeconds);
        Assert.Equal(7, projection.Revision);
    }
}
