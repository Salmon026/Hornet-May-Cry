using CrestsEvolve.Core.Combat;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class DamageNegotiationServiceTests
{
    [Fact]
    public void NoNegotiators_AllowsFullDamage()
    {
        var service = new DamageNegotiationService();

        var decision = service.Negotiate(2, "hazard.spikes");

        Assert.Equal(DamageVerdict.Allow, decision.Verdict);
        Assert.Equal(2, decision.RemainingMaskDamage);
        Assert.Equal(0, decision.SilkToSpend);
    }

    [Fact]
    public void Invulnerable_CancelsDamage()
    {
        var service = new DamageNegotiationService();
        service.Register(new InvulnerabilityNegotiator("inv", 100, () => true));

        var decision = service.Negotiate(2, "hazard.spikes");

        Assert.Equal(DamageVerdict.Cancel, decision.Verdict);
        Assert.Equal(0, decision.RemainingMaskDamage);
    }

    [Fact]
    public void SilkShield_PartialAbsorb_LeavesRemainingDamage()
    {
        var service = new DamageNegotiationService();
        service.Register(new SilkShieldNegotiator(
            "shield",
            50,
            new SilkShieldPolicy(),
            () => true,
            () => 5,
            () => 3));

        var decision = service.Negotiate(2, "hazard.spikes");

        Assert.Equal(DamageVerdict.Allow, decision.Verdict);
        Assert.Equal(1, decision.RemainingMaskDamage);
        Assert.Equal(3, decision.SilkToSpend);
        Assert.True(decision.ExitsEnhancement);
    }

    [Fact]
    public void SilkShield_FullAbsorb_ReturnsAbsorbWithSilk()
    {
        var service = new DamageNegotiationService();
        service.Register(new SilkShieldNegotiator(
            "shield",
            50,
            new SilkShieldPolicy(),
            () => true,
            () => 6,
            () => 3));

        var decision = service.Negotiate(2, "hazard.spikes");

        Assert.Equal(DamageVerdict.AbsorbWithSilk, decision.Verdict);
        Assert.Equal(0, decision.RemainingMaskDamage);
        Assert.Equal(6, decision.SilkToSpend);
        Assert.False(decision.ExitsEnhancement);
    }

    [Fact]
    public void InactiveShield_AllowsFullDamage()
    {
        var service = new DamageNegotiationService();
        service.Register(new SilkShieldNegotiator(
            "shield",
            50,
            new SilkShieldPolicy(),
            () => false,
            () => 99,
            () => 3));

        var decision = service.Negotiate(2, "hazard.spikes");

        Assert.Equal(DamageVerdict.Allow, decision.Verdict);
        Assert.Equal(2, decision.RemainingMaskDamage);
        Assert.Equal(0, decision.SilkToSpend);
    }

    [Fact]
    public void Priority_HighCancel_WinsOverLowAbsorb()
    {
        var service = new DamageNegotiationService();
        service.Register(new SilkShieldNegotiator(
            "shield",
            50,
            new SilkShieldPolicy(),
            () => true,
            () => 99,
            () => 3));
        service.Register(new InvulnerabilityNegotiator("inv", 100, () => true));

        var decision = service.Negotiate(2, "hazard.spikes");

        Assert.Equal(DamageVerdict.Cancel, decision.Verdict);
        Assert.Equal(0, decision.SilkToSpend);
        Assert.Equal(0, decision.RemainingMaskDamage);
    }

    [Fact]
    public void ZeroDamage_AlwaysCancelled()
    {
        var service = new DamageNegotiationService();

        var decision = service.Negotiate(0, "hazard.spikes");

        Assert.Equal(DamageVerdict.Cancel, decision.Verdict);
    }

    [Fact]
    public void Integration_InvulnerableAndShieldActive_CancelsWithoutSilk()
    {
        var service = new DamageNegotiationService();
        var lease = new InvulnerabilityLeaseService(new FakeClock());
        using var activeLease = lease.Acquire("test.dash", 1.0);
        service.Register(new InvulnerabilityNegotiator("inv", 100, () => lease.IsInvulnerable));
        service.Register(new SilkShieldNegotiator(
            "shield",
            50,
            new SilkShieldPolicy(),
            () => true,
            () => 9,
            () => 3));

        var decision = service.Negotiate(2, "hazard.spikes");

        Assert.Equal(DamageVerdict.Cancel, decision.Verdict);
        Assert.Equal(0, decision.SilkToSpend);
    }

    [Fact]
    public void Integration_ShieldAbsorbsAll_SpendsSilk()
    {
        var service = new DamageNegotiationService();
        var lease = new InvulnerabilityLeaseService(new FakeClock());
        service.Register(new InvulnerabilityNegotiator("inv", 100, () => lease.IsInvulnerable));
        service.Register(new SilkShieldNegotiator(
            "shield",
            50,
            new SilkShieldPolicy(),
            () => true,
            () => 9,
            () => 3));

        var decision = service.Negotiate(2, "hazard.spikes");

        Assert.Equal(DamageVerdict.AbsorbWithSilk, decision.Verdict);
        Assert.Equal(6, decision.SilkToSpend);
        Assert.Equal(0, decision.RemainingMaskDamage);
    }
}
