using CrestsEvolve.Core.State;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ReserveBindStateTests
{
    [Fact]
    public void SetInitial_AlwaysThreeWithMaxSix()
    {
        var state = new ReserveBindState();

        state.SetInitial(1);
        Assert.Equal(3, state.Charges);

        state.SetInitial(3);
        Assert.Equal(3, state.Charges);
        Assert.Equal(6, ReserveBindState.Max);
    }

    [Fact]
    public void FreeBindUsed_DecrementsAndRequestsRestore()
    {
        var state = new ReserveBindState();
        state.SetInitial(1);

        Assert.True(state.OnFreeBindUsed());
        Assert.Equal(2, state.Charges);
    }

    [Fact]
    public void FreeBindUsedAtZero_DoesNotRestore()
    {
        var state = new ReserveBindState();
        state.SetInitial(1);

        Assert.True(state.OnFreeBindUsed());
        Assert.True(state.OnFreeBindUsed());
        Assert.True(state.OnFreeBindUsed());
        Assert.False(state.OnFreeBindUsed());
        Assert.Equal(0, state.Charges);
    }

    [Fact]
    public void EnemyKilledInWhiteSlot_IncrementsUpToMax()
    {
        var state = new ReserveBindState();
        state.SetInitial(1);
        state.OnFreeBindUsed();
        state.OnFreeBindUsed();
        state.OnFreeBindUsed();
        Assert.Equal(0, state.Charges);

        for (var i = 0; i < ReserveBindState.Max; i++)
        {
            state.OnEnemyKilledInWhiteSlot();
        }

        Assert.Equal(ReserveBindState.Max, state.Charges);
        state.OnEnemyKilledInWhiteSlot();
        Assert.Equal(ReserveBindState.Max, state.Charges);
    }

    [Fact]
    public void Reset_ClearsCharges()
    {
        var state = new ReserveBindState();
        state.SetInitial(1);

        state.Reset();

        Assert.Equal(0, state.Charges);
    }
}
