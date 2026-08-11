using CrestsEvolve.Core.Health;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class BeastEnhancementHealTrackerTests
{
    [Fact]
    public void ZeroQuota_DisablesTracking()
    {
        var tracker = new BeastEnhancementHealTracker(0);

        Assert.False(tracker.QuotaTrackingEnabled);
        Assert.False(tracker.IsExhausted);
        Assert.True(tracker.TryConsumeNormal(5));
    }

    [Fact]
    public void NormalHeal_ConsumesQuota_UntilExhausted()
    {
        var tracker = new BeastEnhancementHealTracker(2);

        Assert.True(tracker.TryConsumeNormal(1));
        Assert.Equal(1, tracker.Remaining);
        Assert.False(tracker.IsExhausted);

        Assert.True(tracker.TryConsumeNormal(2));
        Assert.Equal(0, tracker.Remaining);
        Assert.True(tracker.IsExhausted);

        Assert.False(tracker.TryConsumeNormal(1));
    }

    [Fact]
    public void Reset_RestoresQuota()
    {
        var tracker = new BeastEnhancementHealTracker(3);
        tracker.TryConsumeNormal(3);
        Assert.True(tracker.IsExhausted);

        tracker.Reset();

        Assert.Equal(3, tracker.Remaining);
        Assert.False(tracker.IsExhausted);
    }

    [Fact]
    public void Constructor_NegativeQuota_Throws()
    {
        Assert.Throws<System.ArgumentOutOfRangeException>(() => new BeastEnhancementHealTracker(-1));
    }
}
