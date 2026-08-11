using CrestsEvolve.Core.State;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class FracturedMaskStateTests
{
    [Fact]
    public void SetInitial_AlwaysThree()
    {
        var state = new FracturedMaskState();

        state.SetInitial(1);
        Assert.Equal(3, state.Charges);

        state.SetInitial(3);
        Assert.Equal(3, state.Charges);

        state.SetInitial(6);
        Assert.Equal(3, state.Charges);
    }

    [Fact]
    public void Break_DecrementsAndRequestsRepair()
    {
        var state = new FracturedMaskState();
        state.SetInitial(1);

        Assert.True(state.OnBreak());
        Assert.Equal(2, state.Charges);
    }

    [Fact]
    public void BreakAtOne_BreaksWithoutRepair()
    {
        var state = new FracturedMaskState();
        state.SetInitial(1);

        Assert.True(state.OnBreak());
        Assert.True(state.OnBreak());
        Assert.False(state.OnBreak());
        Assert.Equal(0, state.Charges);
        Assert.False(state.OnBreak());
    }

    [Fact]
    public void EnemyKilledInWhiteSlot_IncrementsAndCapsAtMax()
    {
        var state = new FracturedMaskState(max: 6);
        state.SetInitial(1);

        for (var i = 0; i < 3; i++)
        {
            state.OnEnemyKilledInWhiteSlot();
        }

        Assert.Equal(6, state.Charges);
        state.OnEnemyKilledInWhiteSlot();
        Assert.Equal(6, state.Charges);
    }

    [Fact]
    public void Reset_ClearsCharges()
    {
        var state = new FracturedMaskState();
        state.SetInitial(1);

        state.Reset();

        Assert.Equal(0, state.Charges);
    }
}
