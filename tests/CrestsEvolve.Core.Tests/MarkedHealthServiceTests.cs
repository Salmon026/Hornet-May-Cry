using System.Collections.Generic;
using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Health;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class MarkedHealthServiceTests
{
    private sealed class Harness
    {
        public List<int> SetCalls { get; } = new();
        public int Blue { get; set; }
        public int Queued { get; set; }
        public string Crest { get; set; } = "none";
        public MarkedHealthService Service { get; }

        public Harness(HealthBalanceOptions? options = null)
        {
            Service = new MarkedHealthService(
                options ?? HealthBalanceOptions.Defaults,
                () => Blue,
                () => Queued,
                () => Crest,
                amount =>
                {
                    Blue = amount;
                    SetCalls.Add(amount);
                });
        }
    }

    private static HealContext BeastHeal(
        int requested,
        int missing,
        bool syringe = true,
        HealSourceKind source = HealSourceKind.General,
        bool enhanced = true) =>
        new(requested, missing, "heal.addhealth", source, true, false, syringe, enhanced);

    [Fact]
    public void BeastGatedOverflow_AddsBlue()
    {
        var harness = new Harness();
        harness.Crest = "Warrior";

        var result = harness.Service.HandleHeal(BeastHeal(5, 3));

        Assert.Equal(3, result.WhiteHealthApplied);
        Assert.Equal(2, result.Overflow);
        Assert.Equal(2, result.ConvertedUnits);
        Assert.Equal("red", result.ConvertedTo);
        Assert.Equal(2, harness.Blue);
        Assert.Equal(2, harness.Service.Snapshot.Red);
    }

    [Fact]
    public void BeastCapEight_AccumulatesDiscard()
    {
        var harness = new Harness();
        harness.Crest = "Warrior";
        harness.Blue = 7;

        var first = harness.Service.HandleHeal(BeastHeal(5, 0));
        var second = harness.Service.HandleHeal(BeastHeal(5, 0));

        Assert.Equal(1, first.ConvertedUnits);
        Assert.Equal(8, harness.Blue);
        Assert.Equal(0, second.ConvertedUnits);
        Assert.Equal(8, harness.Blue);
        Assert.Equal(9, harness.Service.RedOverflow); // 第一次丢 4，第二次丢 5
        Assert.Equal(9, harness.Service.Snapshot.RedOverflow);
    }

    [Fact]
    public void WitchCapEight_Normal()
    {
        var harness = new Harness();
        harness.Crest = "Witch";
        harness.Blue = 8;

        var result = harness.Service.HandleHeal(new HealContext(
            5, 0, "heal.bind", HealSourceKind.Bind, false, true, true, false));

        Assert.Equal(0, result.ConvertedUnits);
        Assert.Equal(8, harness.Blue);
        Assert.Equal(5, harness.Service.GreenOverflow);
    }

    [Fact]
    public void WitchDirectGrant_ClampsToEight()
    {
        var harness = new Harness();
        harness.Crest = "Witch";
        harness.Blue = 8;

        harness.Service.GrantGreen(5);
        harness.Service.GrantGreen(100);

        Assert.Equal(8, harness.Blue);
        Assert.Equal(105, harness.Service.GreenOverflow);
    }

    [Fact]
    public void NonCustom_DoesNotAccumulateOverflow()
    {
        var harness = new Harness();
        harness.Crest = "Hunter";
        harness.Blue = 9; // 原版上限 9，已满

        harness.Service.GrantRed(2);
        harness.Service.GrantGreen(3);

        Assert.Equal(0, harness.Service.RedOverflow);
        Assert.Equal(0, harness.Service.GreenOverflow);
    }

    [Fact]
    public void ResetOverflow_OnCrestSwitchBenchDeath()
    {
        var harness = new Harness();
        harness.Crest = "Witch";
        harness.Blue = 8;
        harness.Service.GrantGreen(5);
        Assert.Equal(5, harness.Service.GreenOverflow);

        harness.Service.OnCrestSwitch();
        Assert.Equal(0, harness.Service.GreenOverflow);

        harness.Service.GrantGreen(4);
        harness.Service.OnBenchRested();
        Assert.Equal(0, harness.Service.GreenOverflow);

        harness.Service.GrantGreen(4);
        harness.Service.OnPlayerDied();
        Assert.Equal(0, harness.Service.GreenOverflow);
    }

    [Fact]
    public void Snapshot_IncludesOverflow()
    {
        var harness = new Harness();
        harness.Crest = "Warrior";
        harness.Blue = 8;
        harness.Service.GrantRed(6);
        harness.Crest = "Witch";
        harness.Service.GrantGreen(2);

        var snapshot = harness.Service.Snapshot;
        Assert.Equal(6, snapshot.RedOverflow);
        Assert.Equal(2, snapshot.GreenOverflow);
    }

    [Fact]
    public void UnmatchedOverflow_DoesNothing()
    {
        var harness = new Harness();
        harness.Crest = "Warrior";

        var result = harness.Service.HandleHeal(BeastHeal(5, 3, syringe: false));

        Assert.Equal(0, result.ConvertedUnits);
        Assert.Null(result.ConvertedTo);
        Assert.Equal(0, harness.Blue);
    }

    [Fact]
    public void WitchNonBindOverflow_DoesNothing()
    {
        var harness = new Harness();
        harness.Crest = "Witch";

        var result = harness.Service.HandleHeal(new HealContext(
            5, 3, "heal.addhealth", HealSourceKind.General, false, true, true, false));

        Assert.Equal(0, result.ConvertedUnits);
        Assert.Equal(0, harness.Blue);
    }

    [Fact]
    public void SetHealthBlueForEntry_ClampsToCurrentCap()
    {
        var harness = new Harness();
        harness.Crest = "Warrior";

        harness.Service.SetHealthBlueForEntry(10);

        Assert.Equal(8, harness.Blue);
    }

    [Fact]
    public void Snapshot_ProjectsByCurrentCrest()
    {
        var harness = new Harness();
        harness.Blue = 3;

        harness.Crest = "Warrior";
        Assert.Equal(3, harness.Service.Snapshot.Red);
        Assert.Equal(0, harness.Service.Snapshot.Green);
        Assert.Equal(3, harness.Service.Snapshot.Blue);

        harness.Crest = "Witch";
        Assert.Equal(0, harness.Service.Snapshot.Red);
        Assert.Equal(3, harness.Service.Snapshot.Green);
        Assert.Equal(3, harness.Service.Snapshot.Blue);

        harness.Crest = "Hunter";
        Assert.Equal(0, harness.Service.Snapshot.Red);
        Assert.Equal(0, harness.Service.Snapshot.Green);
        Assert.Equal(3, harness.Service.Snapshot.Blue);
    }

    [Fact]
    public void Snapshot_IncludesQueuedBlue()
    {
        var harness = new Harness();
        harness.Crest = "Warrior";
        harness.Blue = 3;
        harness.Queued = 2;

        Assert.Equal(5, harness.Service.Snapshot.Blue);
        Assert.Equal(5, harness.Service.Snapshot.Red);
    }
}
