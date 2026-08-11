using CrestsEvolve.Core.UI;
using CrestsEvolve.UI;
using System.Linq;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class StatusIconProjectorTests
{
    [Fact]
    public void ZeroStackIcon_IsHiddenInProjection()
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("hunter.conqueror", "hunter", 12));
        ledger.SetVisible("hunter.conqueror", "hunter", true);
        var presenter = new FakePresenter();
        var projector = new StatusIconProjector(ledger, presenter);
        try
        {
            ledger.Set("hunter.conqueror", "hunter", 0);
            Assert.NotNull(presenter.Last);
            var state = presenter.Last.Icons.Single(i => i.Key == "hunter.conqueror");
            Assert.False(state.Visible);
        }
        finally
        {
            projector.Dispose();
        }
    }

    [Theory]
    [InlineData("architect.cycle")]
    [InlineData("shaman.cycle")]
    [InlineData("beast.predator")]
    [InlineData("reaper.subblade")]
    [InlineData("architect.charge")]
    public void ZeroTimerIcon_StaysVisible(string key)
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition(key, "test", 10));
        ledger.SetVisible(key, "test", true);
        var presenter = new FakePresenter();
        var projector = new StatusIconProjector(ledger, presenter);
        try
        {
            ledger.Set(key, "test", 0);
            Assert.NotNull(presenter.Last);
            var state = presenter.Last.Icons.Single(i => i.Key == key);
            Assert.True(state.Visible);
        }
        finally
        {
            projector.Dispose();
        }
    }

    [Fact]
    public void ZeroRageIcon_StaysVisible()
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("rage.fury", "rage", 1));
        ledger.SetVisible("rage.fury", "rage", true);
        var presenter = new FakePresenter();
        var projector = new StatusIconProjector(ledger, presenter);
        try
        {
            ledger.Set("rage.fury", "rage", 0);
            Assert.NotNull(presenter.Last);
            var state = presenter.Last.Icons.Single(i => i.Key == "rage.fury");
            Assert.True(state.Visible);
        }
        finally
        {
            projector.Dispose();
        }
    }

    [Fact]
    public void ExplicitlyHidden_StaysHiddenEvenWithLayers()
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("witch.swift", "witch-swift", 10));
        ledger.SetVisible("witch.swift", "witch-swift", false);
        var presenter = new FakePresenter();
        var projector = new StatusIconProjector(ledger, presenter);
        try
        {
            ledger.Set("witch.swift", "witch-swift", 3);
            Assert.NotNull(presenter.Last);
            var state = presenter.Last.Icons.Single(i => i.Key == "witch.swift");
            Assert.False(state.Visible);
        }
        finally
        {
            projector.Dispose();
        }
    }

    private sealed class FakePresenter : IStatusIconPresenter
    {
        public StatusIconProjection? Last { get; private set; }

        public void Present(StatusIconProjection projection) => Last = projection;

        public void Hide() => Last = null;
    }
}
