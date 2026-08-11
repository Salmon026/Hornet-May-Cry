using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.StatusIcons;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class StatusIconFeatureTests
{
    [Fact]
    public void ShouldStart_ReflectsMasterSwitch()
    {
        Assert.True(StatusIconFeature.ShouldStart(new StatusIconOptions { Enabled = true }));
        Assert.False(StatusIconFeature.ShouldStart(new StatusIconOptions { Enabled = false }));
        Assert.False(StatusIconFeature.ShouldStart(null));
    }

    [Fact]
    public void RegisterAllIcons_PassivesOn_RegistersPassiveRageAndTools()
    {
        var ledger = new StatusIconLedger();
        var options = new StatusIconOptions();

        StatusIconFeature.RegisterAllIcons(ledger, options, new PassiveEffectOptions { Enabled = true });

        var keys = ledger.Snapshot().Icons.Select(i => i.Key).ToArray();
        Assert.Contains("hunter.conqueror", keys);
        Assert.Contains("wanderer.combo", keys);
        Assert.Contains("rage.fury", keys);
        Assert.Contains(StatusIconDefaults.ToolKey("Longneedle"), keys);
    }

    [Fact]
    public void RegisterAllIcons_PassivesOff_SkipsPassiveIcons()
    {
        var ledger = new StatusIconLedger();
        var options = new StatusIconOptions();

        StatusIconFeature.RegisterAllIcons(ledger, options, new PassiveEffectOptions { Enabled = false });

        var keys = ledger.Snapshot().Icons.Select(i => i.Key).ToArray();
        Assert.DoesNotContain("hunter.conqueror", keys);
        Assert.DoesNotContain("wanderer.combo", keys);
        Assert.Contains("rage.fury", keys);
        Assert.Contains(StatusIconDefaults.ToolKey("Longneedle"), keys);
    }

    [Fact]
    public void RegisterAllIcons_IsIdempotent()
    {
        var ledger = new StatusIconLedger();
        var options = new StatusIconOptions();
        var passives = new PassiveEffectOptions { Enabled = true };

        StatusIconFeature.RegisterAllIcons(ledger, options, passives);
        var revision = ledger.Revision;

        StatusIconFeature.RegisterAllIcons(ledger, options, passives);

        Assert.Equal(revision, ledger.Revision);
    }

    [Fact]
    public void RegisterAllIcons_OnlyFuryWhiteToolIsRegistered()
    {
        var ledger = new StatusIconLedger();
        var options = new StatusIconOptions();

        StatusIconFeature.RegisterAllIcons(ledger, options, new PassiveEffectOptions { Enabled = true });

        var keys = ledger.Snapshot().Icons.Select(i => i.Key).ToArray();
        Assert.Contains(StatusIconDefaults.ToolKey("Fury of the Fallen"), keys);
        Assert.DoesNotContain(StatusIconDefaults.ToolKey("Void Heart"), keys);
        Assert.DoesNotContain(StatusIconDefaults.ToolKey("Hiveblood"), keys);
        Assert.DoesNotContain(StatusIconDefaults.ToolKey("Kingsoul"), keys);
        Assert.DoesNotContain(StatusIconDefaults.ToolKey("Weaversong"), keys);
        Assert.DoesNotContain(StatusIconDefaults.ToolKey("Ionia"), keys);
    }
}
