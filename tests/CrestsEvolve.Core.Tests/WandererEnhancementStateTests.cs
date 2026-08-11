using CrestsEvolve.Core.State;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class WandererEnhancementStateTests
{
    [Fact]
    public void Set_TogglesAndRaisesEvent()
    {
        var state = new WandererEnhancementState();
        var changes = new List<bool>();
        state.Changed += value => changes.Add(value);

        state.Set(true);
        state.Set(true);
        state.Set(false);

        Assert.Equal(new[] { true, false }, changes);
        Assert.False(state.IsEnhanced);
        state.Dispose();
    }

    [Fact]
    public void Dispose_ClearsStaticCurrent()
    {
        var state = new WandererEnhancementState();
        Assert.Same(state, WandererEnhancementState.Current);

        state.Dispose();

        Assert.Null(WandererEnhancementState.Current);
    }
}
