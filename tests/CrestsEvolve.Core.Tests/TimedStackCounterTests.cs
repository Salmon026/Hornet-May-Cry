using CrestsEvolve.Core.State;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class TimedStackCounterTests
{
    [Fact]
    public void Add_ClampsToMax_AndRaisesEachThresholdOnce()
    {
        var clock = new FakeClock();
        var counter = new TimedStackCounter(maxStacks: 12, durationSeconds: 10, clock);
        var thresholds = new List<int>();
        counter.ThresholdReached += (_, e) => thresholds.Add(e.Threshold);

        for (var i = 0; i < 14; i++) counter.Add(1, refreshDuration: true, 6, 12);

        Assert.Equal(12, counter.Count);
        Assert.Equal(new[] { 6, 12 }, thresholds);
    }

    [Fact]
    public void Add_RefreshDuration_ResetsRemaining()
    {
        var clock = new FakeClock();
        var counter = new TimedStackCounter(maxStacks: 5, durationSeconds: 10, clock);

        counter.Add(1);
        clock.Advance(6);
        Assert.Equal(4, counter.RemainingSeconds, 6);

        counter.Add(1);
        Assert.Equal(10, counter.RemainingSeconds, 6);
    }

    [Fact]
    public void Set_WithoutRefresh_KeepsOriginalExpiry()
    {
        var clock = new FakeClock();
        var counter = new TimedStackCounter(maxStacks: 5, durationSeconds: 10, clock);

        counter.Add(1);
        clock.Advance(5);
        counter.Set(3, refreshDuration: false);

        Assert.Equal(3, counter.Count);
        Assert.Equal(5, counter.RemainingSeconds, 6);
    }

    [Fact]
    public void Tick_ExpiresOnce_ClearsCount_AndRaisesExpired()
    {
        var clock = new FakeClock();
        var counter = new TimedStackCounter(maxStacks: 5, durationSeconds: 10, clock);
        var expired = 0;
        var lastCurrent = -1;
        counter.Expired += (_, _) => expired++;
        counter.Changed += (_, e) => lastCurrent = e.Current;

        counter.Add(3);
        clock.Advance(10.5);
        counter.Tick();

        Assert.Equal(0, counter.Count);
        Assert.Equal(0, counter.RemainingSeconds);
        Assert.False(counter.IsActive);
        Assert.Equal(1, expired);
        Assert.Equal(0, lastCurrent);

        clock.Advance(5);
        counter.Tick();
        Assert.Equal(1, expired);
    }

    [Fact]
    public void Clear_ResetsCount_AndRaisesChanged()
    {
        var clock = new FakeClock();
        var counter = new TimedStackCounter(maxStacks: 5, durationSeconds: 10, clock);
        counter.Add(2);
        var previous = -1;
        var current = -1;
        counter.Changed += (_, e) =>
        {
            previous = e.Previous;
            current = e.Current;
        };

        counter.Clear();

        Assert.Equal(0, counter.Count);
        Assert.Equal(2, previous);
        Assert.Equal(0, current);

        counter.Clear();
        Assert.Equal(0, current);
    }

    [Fact]
    public void Set_Negative_ClampsToZero()
    {
        var clock = new FakeClock();
        var counter = new TimedStackCounter(maxStacks: 5, durationSeconds: 10, clock);

        counter.Add(1);
        counter.Set(-3);

        Assert.Equal(0, counter.Count);
        Assert.Equal(0, counter.RemainingSeconds);
    }

    [Fact]
    public void Set_NotIncreasing_DoesNotRaiseThresholdAgain()
    {
        var clock = new FakeClock();
        var counter = new TimedStackCounter(maxStacks: 12, durationSeconds: 10, clock);
        var thresholds = new List<int>();
        counter.ThresholdReached += (_, e) => thresholds.Add(e.Threshold);

        counter.Set(6, refreshDuration: false, 6);
        counter.Set(5, refreshDuration: false, 6);
        counter.Set(6, refreshDuration: false, 6);

        Assert.Equal(2, thresholds.Count);
    }

    [Fact]
    public void Constructor_InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TimedStackCounter(0, 10, new FakeClock()));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TimedStackCounter(5, 0, new FakeClock()));
        Assert.Throws<ArgumentNullException>(() => new TimedStackCounter(5, 10, null!));
    }
}
