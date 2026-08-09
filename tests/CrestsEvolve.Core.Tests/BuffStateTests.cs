using CrestsEvolve.Core.Buffs;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class BuffStateTests
{
    [Fact]
    public void Add_SetsStacksAndDuration()
    {
        var clock = new FakeClock();
        var buff = new BuffState(BuffKind.Fire, 3, 10, clock);

        buff.Add();

        Assert.Equal(1, buff.Stacks);
        Assert.True(buff.IsActive);
        Assert.Equal(10, buff.RemainingSeconds, 6);
    }

    [Fact]
    public void Add_RefreshDuration_ResetsRemaining()
    {
        var clock = new FakeClock();
        var buff = new BuffState(BuffKind.Fire, 3, 10, clock);
        buff.Add();
        clock.Advance(6);

        buff.Add();

        Assert.Equal(10, buff.RemainingSeconds, 6);
    }

    [Fact]
    public void Add_ClampsToMaxStacks()
    {
        var clock = new FakeClock();
        var buff = new BuffState(BuffKind.Fire, 2, 10, clock);
        buff.Add();
        buff.Add();
        buff.Add();

        Assert.Equal(2, buff.Stacks);
    }

    [Fact]
    public void Tick_Expiry_ClearsBuff()
    {
        var clock = new FakeClock();
        var buff = new BuffState(BuffKind.Fire, 3, 10, clock);
        buff.Add();
        clock.Advance(10.5);

        buff.Tick();

        Assert.Equal(0, buff.Stacks);
        Assert.False(buff.IsActive);
    }

    [Fact]
    public void Consume_ReducesStacks()
    {
        var clock = new FakeClock();
        var buff = new BuffState(BuffKind.Fire, 3, 10, clock);
        buff.Add(2);

        Assert.True(buff.Consume(1));

        Assert.Equal(1, buff.Stacks);
    }

    [Fact]
    public void Consume_OnInactiveOrExpired_ReturnsFalse()
    {
        var clock = new FakeClock();
        var buff = new BuffState(BuffKind.Fire, 3, 10, clock);

        Assert.False(buff.Consume(1));

        buff.Add();
        clock.Advance(11);
        Assert.False(buff.Consume(1));
    }

    [Fact]
    public void Clear_ResetsBuff()
    {
        var clock = new FakeClock();
        var buff = new BuffState(BuffKind.Fire, 3, 10, clock);
        buff.Add(2);

        buff.Clear();

        Assert.Equal(0, buff.Stacks);
        Assert.False(buff.IsActive);
    }
}
