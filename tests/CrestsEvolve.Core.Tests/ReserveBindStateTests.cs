using CrestsEvolve.Core.State;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ReserveBindStateTests
{
    [Fact]
    public void SetInitial_LevelIsCapAndCharges()
    {
        var state = new ReserveBindState();

        state.SetInitial(1);
        Assert.Equal(1, state.Level);
        Assert.Equal(1, state.Charges);

        state.SetInitial(3);
        Assert.Equal(3, state.Level);
        Assert.Equal(3, state.Charges);
    }

    [Fact]
    public void FreeBindUsed_DecrementsAndRequestsRestore()
    {
        var state = new ReserveBindState();
        state.SetInitial(2);

        Assert.True(state.OnFreeBindUsed());
        Assert.Equal(1, state.Charges);
    }

    [Fact]
    public void FreeBindUsedAtZero_DoesNotRestore()
    {
        var state = new ReserveBindState();
        state.SetInitial(1);

        Assert.True(state.OnFreeBindUsed());
        Assert.False(state.OnFreeBindUsed());
        Assert.Equal(0, state.Charges);
    }

    [Fact]
    public void EnemyKilledInWhiteSlot_IncrementsUpToLevel()
    {
        var state = new ReserveBindState();
        state.SetInitial(2);
        state.OnFreeBindUsed();
        Assert.Equal(1, state.Charges);

        state.OnEnemyKilledInWhiteSlot();
        Assert.Equal(2, state.Charges);

        state.OnEnemyKilledInWhiteSlot();
        Assert.Equal(2, state.Charges);
    }

    [Fact]
    public void Reset_ClearsCharges()
    {
        var state = new ReserveBindState();
        state.SetInitial(3);

        state.Reset();

        Assert.Equal(0, state.Charges);
    }
}
