using System.Collections.Generic;
using CrestsEvolve.Features.Passives;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class PassiveGateTests
{
    [Fact]
    public void IsActive_RequiresCrestMatchAndToolGate()
    {
        var gate = new PassiveGate("hunter", new[] { "hunter", "hunter_v2", "hunter_v3" });

        gate.Update("hunter", toolGateActive: true);
        Assert.True(gate.IsActive);

        gate.Update("hunter_v2", true);
        Assert.True(gate.IsActive);

        gate.Update("wanderer", true);
        Assert.False(gate.IsActive);

        gate.Update("hunter", false);
        Assert.False(gate.IsActive);
    }

    [Fact]
    public void SetEnabled_ClosesAndReopensGate()
    {
        var gate = new PassiveGate("hunter", new[] { "hunter" });
        gate.Update("hunter", true);
        Assert.True(gate.IsActive);

        gate.SetEnabled(false);
        Assert.False(gate.IsActive);

        gate.SetEnabled(true);
        Assert.True(gate.IsActive);
    }

    [Fact]
    public void ActiveChanged_FiresOnlyOnFlip()
    {
        var gate = new PassiveGate("hunter", new[] { "hunter" });
        var changes = new List<bool>();
        gate.ActiveChanged += active => changes.Add(active);

        gate.Update("hunter", true);
        gate.Update("hunter", true);
        gate.Update("hunter_v2", true);
        gate.Update("hunter", false);
        gate.Update("hunter", true);

        Assert.Equal(new[] { true, false, true }, changes);
    }
}
