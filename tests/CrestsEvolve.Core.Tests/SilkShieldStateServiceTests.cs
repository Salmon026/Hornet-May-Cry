using CrestsEvolve.Core.Combat;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class SilkShieldStateServiceTests
{
    [Fact]
    public void Default_Inactive()
    {
        var state = new SilkShieldStateService();

        Assert.False(state.IsActive);
        Assert.Null(state.Source);
    }

    [Fact]
    public void SetActive_True_RequiresSource()
    {
        var state = new SilkShieldStateService();

        Assert.Throws<ArgumentException>(() => state.SetActive(true, ""));

        state.SetActive(true, "MOT-001");
        Assert.True(state.IsActive);
        Assert.Equal("MOT-001", state.Source);
    }

    [Fact]
    public void SetActive_False_ClearsSource()
    {
        var state = new SilkShieldStateService();
        state.SetActive(true, "MOT-001");

        state.SetActive(false, "MOT-exit");

        Assert.False(state.IsActive);
        Assert.Null(state.Source);
    }

    [Fact]
    public void SetActive_RepeatedActivate_UpdatesSource()
    {
        var state = new SilkShieldStateService();
        state.SetActive(true, "MOT-001");

        state.SetActive(true, "MOT-002");

        Assert.True(state.IsActive);
        Assert.Equal("MOT-002", state.Source);
    }

    [Fact]
    public void Integration_ActiveShield_ChangesNegotiationResult()
    {
        var state = new SilkShieldStateService();
        var service = new DamageNegotiationService();
        service.Register(new SilkShieldNegotiator(
            "shield",
            50,
            new SilkShieldPolicy(),
            () => state.IsActive,
            () => 6,
            () => 3));

        Assert.Equal(DamageVerdict.Allow, service.Negotiate(2, "hazard.spikes").Verdict);

        state.SetActive(true, "MOT-001");
        var decision = service.Negotiate(2, "hazard.spikes");
        Assert.Equal(DamageVerdict.AbsorbWithSilk, decision.Verdict);
        Assert.Equal(6, decision.SilkToSpend);

        state.SetActive(false, "exit");
        Assert.Equal(DamageVerdict.Allow, service.Negotiate(2, "hazard.spikes").Verdict);
    }

    [Fact]
    public void Integration_WithInvulnerability_PriorityHolds()
    {
        var state = new SilkShieldStateService();
        var lease = new InvulnerabilityLeaseService(new FakeClock());
        var service = new DamageNegotiationService();
        service.Register(new InvulnerabilityNegotiator("inv", 100, () => lease.IsInvulnerable));
        service.Register(new SilkShieldNegotiator(
            "shield",
            50,
            new SilkShieldPolicy(),
            () => state.IsActive,
            () => 6,
            () => 3));
        state.SetActive(true, "MOT-001");
        using var activeLease = lease.Acquire("test", 1.0);

        var decision = service.Negotiate(2, "hazard.spikes");

        Assert.Equal(DamageVerdict.Cancel, decision.Verdict);
        Assert.Equal(0, decision.SilkToSpend);
    }
}
