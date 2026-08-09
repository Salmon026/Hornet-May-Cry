using CrestsEvolve.Core.State;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class CrestRuntimeStateTests
{
    [Fact]
    public void Activate_ResetsTransient_AndSetsCrest()
    {
        var state = new CrestRuntimeState();
        state.Set("stacks", 6);
        state.Rage = RageMode.Rage;
        state.SpecialMode = true;

        state.Activate("hunter");

        Assert.Equal("hunter", state.CrestId);
        Assert.Equal(RageMode.None, state.Rage);
        Assert.False(state.SpecialMode);
        Assert.Equal(0, state.Get("stacks", 0));
    }

    [Fact]
    public void SetGet_TypedValues_RoundTrip()
    {
        var state = new CrestRuntimeState();

        state.Set("stacks", 6);
        state.Set("label", "hunter");

        Assert.Equal(6, state.Get("stacks", -1));
        Assert.Equal("hunter", state.Get("label", "fallback"));
    }

    [Fact]
    public void Get_WrongType_ReturnsFallback()
    {
        var state = new CrestRuntimeState();
        state.Set("stacks", 6);

        Assert.Equal("fallback", state.Get("stacks", "fallback"));
        Assert.Equal(0, state.Get("missing", 0));
    }

    [Fact]
    public void ResetTransient_ClearsState_AndBumpsRevision()
    {
        var state = new CrestRuntimeState();
        state.Activate("hunter");
        var revisionAfterActivate = state.Revision;
        state.Set("stacks", 6);
        state.Rage = RageMode.SuperRage;
        state.SpecialMode = true;

        state.ResetTransient();

        Assert.Equal("hunter", state.CrestId);
        Assert.Equal(RageMode.None, state.Rage);
        Assert.False(state.SpecialMode);
        Assert.Equal(0, state.Get("stacks", 0));
        Assert.True(state.Revision > revisionAfterActivate);
    }

    [Fact]
    public void Remove_BumpsRevision()
    {
        var state = new CrestRuntimeState();
        state.Set("stacks", 6);
        var revision = state.Revision;

        state.Remove("stacks");
        state.Remove("missing");

        Assert.Equal(0, state.Get("stacks", 0));
        Assert.True(state.Revision > revision);
    }
}
