using CrestsEvolve.Core.State;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class DecayingStackCounterTests
{
    [Fact]
    public void Add_RefreshesFirstDecayDelay()
    {
        var clock = new FakeClock();
        var counter = new DecayingStackCounter(clock, 6, 6.0, 3.0);

        counter.Add();
        clock.Advance(5.9);
        counter.Tick();
        Assert.Equal(1, counter.Count);

        clock.Advance(0.3);
        counter.Tick();
        Assert.Equal(0, counter.Count);
    }

    [Fact]
    public void Tick_DecaysEveryInterval()
    {
        var clock = new FakeClock();
        var counter = new DecayingStackCounter(clock, 6, 6.0, 3.0);

        counter.Add();
        counter.Add();
        counter.Add();
        Assert.Equal(3, counter.Count);

        clock.Advance(6.1);
        counter.Tick();
        Assert.Equal(2, counter.Count);

        clock.Advance(3.1);
        counter.Tick();
        Assert.Equal(1, counter.Count);

        clock.Advance(3.1);
        counter.Tick();
        Assert.Equal(0, counter.Count);
    }

    [Fact]
    public void Tick_AfterLongGap_DecaysMultipleSteps()
    {
        var clock = new FakeClock();
        var counter = new DecayingStackCounter(clock, 6, 6.0, 3.0);
        for (var i = 0; i < 4; i++) counter.Add();

        clock.Advance(13);
        counter.Tick();

        Assert.Equal(1, counter.Count);
    }

    [Fact]
    public void Add_RaisesThresholds()
    {
        var clock = new FakeClock();
        var counter = new DecayingStackCounter(clock, 12, 4.0, 3.0);
        var reached = new List<int>();
        counter.ThresholdReached += t => reached.Add(t);

        for (var i = 0; i < 6; i++) counter.Add(thresholds: new[] { 6, 12 });

        Assert.Contains(6, reached);
    }

    [Fact]
    public void Clear_ResetsCountAndTimer()
    {
        var clock = new FakeClock();
        var counter = new DecayingStackCounter(clock, 6, 6.0, 3.0);
        counter.Add();

        counter.Clear();
        clock.Advance(100);
        counter.Tick();

        Assert.Equal(0, counter.Count);
    }

    [Fact]
    public void Consume_ReducesCount_KeepsDecaySchedule()
    {
        var clock = new FakeClock();
        var counter = new DecayingStackCounter(clock, 12, 5.0, 5.0);
        counter.Add(6);

        counter.Consume(2);

        Assert.Equal(4, counter.Count);
        clock.Advance(5.0);
        counter.Tick();
        Assert.Equal(3, counter.Count);
    }

    [Fact]
    public void Consume_ToZero_StopsDecay()
    {
        var clock = new FakeClock();
        var counter = new DecayingStackCounter(clock, 12, 5.0, 5.0);
        counter.Add(2);

        counter.Consume(2);

        Assert.Equal(0, counter.Count);
        clock.Advance(100);
        counter.Tick();
        Assert.Equal(0, counter.Count);
    }

    [Fact]
    public void SetFloor_RaisesCountToFloor()
    {
        var clock = new FakeClock();
        var counter = new DecayingStackCounter(clock, 12, 5.0, 5.0);

        counter.SetFloor(6);

        Assert.Equal(6, counter.Count);
        Assert.Equal(6, counter.Floor);
    }

    [Fact]
    public void Tick_DoesNotDecayBelowFloor()
    {
        var clock = new FakeClock();
        var counter = new DecayingStackCounter(clock, 12, 5.0, 5.0);
        counter.SetFloor(6);
        counter.Add(2);
        Assert.Equal(8, counter.Count);

        clock.Advance(100);
        counter.Tick();

        Assert.Equal(6, counter.Count);
    }

    [Fact]
    public void Consume_StopsAtFloor()
    {
        var clock = new FakeClock();
        var counter = new DecayingStackCounter(clock, 12, 5.0, 5.0);
        counter.Add(8);
        counter.SetFloor(6);

        counter.Consume(5);

        Assert.Equal(6, counter.Count);
    }

    [Fact]
    public void Clear_ResetsToFloor_ThenFloorZeroReturnsZero()
    {
        var clock = new FakeClock();
        var counter = new DecayingStackCounter(clock, 12, 5.0, 5.0);
        counter.Add(8);
        counter.SetFloor(6);

        counter.Clear();
        Assert.Equal(6, counter.Count);

        counter.SetFloor(0);
        Assert.Equal(0, counter.Count);
    }
}
