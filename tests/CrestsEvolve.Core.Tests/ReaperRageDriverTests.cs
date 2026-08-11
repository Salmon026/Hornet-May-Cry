using BepInEx.Logging;
using CrestsEvolve.Features.Rage;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ReaperRageDriverTests
{
    [Fact]
    public void Active_ActivatesAndRefreshes()
    {
        var log = new ManualLogSource("test");
        var active = true;
        var activateCalls = 0;
        var refreshCalls = 0;
        var driver = new ReaperRageDriver(
            log,
            () => active,
            () => activateCalls++,
            () => refreshCalls++);

        driver.Tick();
        driver.Tick();

        Assert.Equal(1, activateCalls);
        Assert.Equal(2, refreshCalls);
    }

    [Fact]
    public void Inactive_DoesNothing()
    {
        var log = new ManualLogSource("test");
        var activateCalls = 0;
        var refreshCalls = 0;
        var driver = new ReaperRageDriver(
            log,
            () => false,
            () => activateCalls++,
            () => refreshCalls++);

        driver.Tick();

        Assert.Equal(0, activateCalls);
        Assert.Equal(0, refreshCalls);
    }

    [Fact]
    public void Deactivate_StopsRefreshing()
    {
        var log = new ManualLogSource("test");
        var active = true;
        var refreshCalls = 0;
        var driver = new ReaperRageDriver(
            log,
            () => active,
            () => { },
            () => refreshCalls++);
        driver.Tick();

        active = false;
        driver.Tick();

        Assert.Equal(1, refreshCalls);
    }
}
