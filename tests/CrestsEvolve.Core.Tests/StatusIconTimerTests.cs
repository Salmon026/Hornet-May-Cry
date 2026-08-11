using CrestsEvolve.Core.UI;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class StatusIconTimerTests
{
    private static (StatusIconLedger Ledger, FakeClock Clock, StatusIconTimer Timer) Create(
        string key,
        int max,
        StatusIconCountDirection direction,
        bool holdAtEnd,
        int initial = 0)
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(key, "test", max));
        var clock = new FakeClock();
        var timer = new StatusIconTimer(
            ledger,
            new StatusIconDefinition(key, "test", max),
            direction,
            holdAtEnd,
            clock,
            initial);
        return (ledger, clock, timer);
    }

    private static int Current(StatusIconLedger ledger, string key) =>
        ledger.Snapshot().Icons.Single(i => i.Key == key).Current;

    [Fact]
    public void CountUp_HoldsAtMax_UntilConsumed()
    {
        var (ledger, clock, timer) = Create("up", 5, StatusIconCountDirection.CountUp, holdAtEnd: true);
        for (var i = 0; i < 5; i++) timer.Tick(1);

        Assert.Equal(5, Current(ledger, "up"));
        Assert.True(timer.Reached);

        timer.Tick(10);
        Assert.Equal(5, Current(ledger, "up"));

        timer.Consume();
        Assert.Equal(0, Current(ledger, "up"));
        Assert.False(timer.Reached);

        timer.Tick(1);
        Assert.Equal(1, Current(ledger, "up"));
    }

    [Fact]
    public void CountDown_HoldsAtZero_UntilConsumed()
    {
        var (ledger, clock, timer) = Create("down", 5, StatusIconCountDirection.CountDown, holdAtEnd: true, initial: 5);
        for (var i = 0; i < 5; i++) timer.Tick(1);

        Assert.Equal(0, Current(ledger, "down"));
        Assert.True(timer.Reached);

        timer.Tick(10);
        Assert.Equal(0, Current(ledger, "down"));

        timer.Consume();
        Assert.Equal(5, Current(ledger, "down"));
    }

    [Fact]
    public void CountUp_NoHold_WrapsAndKeepsCounting()
    {
        var (ledger, clock, timer) = Create("up", 5, StatusIconCountDirection.CountUp, holdAtEnd: false);
        for (var i = 0; i < 6; i++) timer.Tick(1);

        Assert.Equal(1, Current(ledger, "up"));
        Assert.False(timer.Reached);
    }

    [Fact]
    public void Tick_AccumulatesPartialSeconds()
    {
        var (ledger, clock, timer) = Create("up", 5, StatusIconCountDirection.CountUp, holdAtEnd: true);

        timer.Tick(0.5);
        Assert.Equal(0, Current(ledger, "up"));
        timer.Tick(0.6);
        Assert.Equal(1, Current(ledger, "up"));
    }

    [Fact]
    public void ResetToZero_ClearsCountDownAndLedger()
    {
        var (ledger, clock, timer) = Create("down", 8, StatusIconCountDirection.CountDown, holdAtEnd: true, initial: 8);

        timer.ResetToZero();

        Assert.Equal(0, Current(ledger, "down"));
        Assert.Equal(0, timer.Current);
        Assert.False(timer.Reached);
    }
}
