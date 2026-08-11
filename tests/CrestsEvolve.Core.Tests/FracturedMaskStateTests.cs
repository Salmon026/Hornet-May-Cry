using CrestsEvolve.Core.State;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class FracturedMaskStateTests
{
    [Fact]
    public void SetInitial_ClampsLevelToCharges()
    {
        var state = new FracturedMaskState();

        state.SetInitial(1);
        Assert.Equal(1, state.Charges);

        state.SetInitial(3);
        Assert.Equal(3, state.Charges);
    }

    [Fact]
    public void Break_DecrementsAndRequestsRepair()
    {
        var state = new FracturedMaskState();
        state.SetInitial(2);

        Assert.True(state.OnBreak());
        Assert.Equal(1, state.Charges);
    }

    [Fact]
    public void BreakAtZero_DoesNotRepair()
    {
        var state = new FracturedMaskState();
        state.SetInitial(1);

        Assert.True(state.OnBreak());
        Assert.False(state.OnBreak());
        Assert.Equal(0, state.Charges);
    }

    [Fact]
    public void EnemyKilledInWhiteSlot_IncrementsAndCapsAtMax()
    {
        var state = new FracturedMaskState(max: 6);
        state.SetInitial(6);

        state.OnEnemyKilledInWhiteSlot();

        Assert.Equal(6, state.Charges);
    }

    [Fact]
    public void Reset_ClearsCharges()
    {
        var state = new FracturedMaskState();
        state.SetInitial(3);

        state.Reset();

        Assert.Equal(0, state.Charges);
    }
}
