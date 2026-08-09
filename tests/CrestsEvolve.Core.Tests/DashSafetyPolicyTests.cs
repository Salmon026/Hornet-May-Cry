using CrestsEvolve.Core.CrestSwitching;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class DashSafetyPolicyTests
{
    private static DashSafetyPolicy Create(int settleFrames = 3) =>
        new(() => settleFrames);

    [Fact]
    public void HasDashSettled_InitiallyTrue()
    {
        var policy = Create();

        Assert.True(policy.HasDashSettled(100));
    }

    [Fact]
    public void RecordDash_RequiresSettleFramesBeforeSettled()
    {
        var policy = Create(settleFrames: 3);
        policy.RecordFrame(100, dashActive: true, unsafeNow: true);

        Assert.False(policy.HasDashSettled(101));
        Assert.False(policy.HasDashSettled(102));
        Assert.True(policy.HasDashSettled(103));
    }

    [Fact]
    public void EarliestFrame_UsesMaxOfNextAndLastUnsafe()
    {
        var policy = Create();
        policy.RecordFrame(50, dashActive: false, unsafeNow: true);

        Assert.Equal(51, policy.EarliestFrame(40));
        Assert.Equal(61, policy.EarliestFrame(60));
    }

    [Fact]
    public void RecordUnsafe_ExtendsEarliestFrame()
    {
        var policy = Create();
        policy.RecordFrame(10, dashActive: false, unsafeNow: true);
        policy.RecordFrame(20, dashActive: false, unsafeNow: true);

        Assert.Equal(21, policy.EarliestFrame(15));
    }

    [Fact]
    public void RecordDash_UpdatesLastDashFrame()
    {
        var policy = Create();
        policy.RecordFrame(30, dashActive: true, unsafeNow: false);

        Assert.Equal(30, policy.LastDashFrame);
    }

    [Fact]
    public void Reset_ClearsTracking()
    {
        var policy = Create();
        policy.RecordFrame(30, dashActive: true, unsafeNow: true);

        policy.Reset();

        Assert.True(policy.HasDashSettled(31));
        Assert.Equal(32, policy.EarliestFrame(31));
    }

    [Fact]
    public void Constructor_NullProvider_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new DashSafetyPolicy(null!));
    }
}
