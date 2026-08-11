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
        public bool WitchSuperRage { get; set; }
        public MarkedHealthService Service { get; }

        public Harness(HealthBalanceOptions? options = null)
        {
            Service = new MarkedHealthService(
                options ?? HealthBalanceOptions.Defaults,
                () => Blue,
                () => Queued,
                () => Crest,
                () => WitchSuperRage,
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
    public void BeastCapEight_DiscardsOverflow()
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
    }

    [Fact]
    public void WitchSuperRageCap_NinetyNine()
    {
        var harness = new Harness();
        harness.Crest = "Witch";
        harness.WitchSuperRage = true;
        harness.Blue = 8;

        harness.Service.GrantGreen(5);
        harness.Service.GrantGreen(100);

        Assert.Equal(99, harness.Blue);
    }

    [Fact]
    public void ExitSuperRage_ClampsToEight()
    {
        var harness = new Harness();
        harness.Crest = "Witch";
        harness.WitchSuperRage = true;
        harness.Service.TickSuperRage(true);
        harness.Blue = 99;

        harness.WitchSuperRage = false;
        harness.Service.TickSuperRage(false);

        Assert.Equal(8, harness.Blue);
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
    public void BeastSuperRageHeal_ConvertsThreeToOne_WithCap()
    {
        var harness = new Harness();

        harness.Service.HandleBeastSuperRageHeal(8);

        Assert.Equal(2, harness.Service.Snapshot.ShardRepairCount);
        Assert.Equal(2, harness.Service.Snapshot.ShardRepairRemainder);

        harness.Service.HandleBeastSuperRageHeal(1); // 余数 2 + 1 = 3 → +1，上限 6
        Assert.Equal(3, harness.Service.Snapshot.ShardRepairCount);
        Assert.Equal(0, harness.Service.Snapshot.ShardRepairRemainder);

        harness.Service.GrantBeastSuperRageRepair(5);
        Assert.Equal(6, harness.Service.Snapshot.ShardRepairCount); // 3+5=8 封顶 6
    }

    [Fact]
    public void BeastSuperRageRepair_ConsumeAndReset()
    {
        var harness = new Harness();
        harness.Service.GrantBeastSuperRageRepair(2);

        Assert.True(harness.Service.TryConsumeBeastSuperRageRepair());
        Assert.Equal(1, harness.Service.Snapshot.ShardRepairCount);
        Assert.True(harness.Service.TryConsumeBeastSuperRageRepair());
        Assert.False(harness.Service.TryConsumeBeastSuperRageRepair());

        harness.Service.GrantBeastSuperRageRepair(3);
        harness.Service.ResetSuperRageConversion();
        Assert.Equal(0, harness.Service.Snapshot.ShardRepairCount);
        Assert.Equal(0, harness.Service.Snapshot.ShardRepairRemainder);
    }

    [Fact]
    public void WitchSuperRageHeal_ConvertsTwoToOne_WithCap()
    {
        var harness = new Harness();
        harness.Crest = "Witch";
        harness.WitchSuperRage = true;

        harness.Service.HandleWitchSuperRageHeal(5);

        Assert.Equal(2, harness.Blue); // 5 → 2 格蓝血，余 1
        Assert.Equal(2, harness.Service.Snapshot.Green);

        harness.Service.HandleWitchSuperRageHeal(1); // 余 1 + 1 = 2 → +1
        Assert.Equal(3, harness.Blue);
    }

    [Fact]
    public void WitchSuperRageHeal_RespectsCapAndKeepsRemainder()
    {
        var harness = new Harness();
        harness.Crest = "Witch";
        harness.WitchSuperRage = true;
        harness.Blue = 99;

        harness.Service.HandleWitchSuperRageHeal(4);

        Assert.Equal(99, harness.Blue); // 满 99 不再转换
        harness.Service.ResetSuperRageConversion();
        Assert.Equal(0, harness.Service.Snapshot.ShardRepairCount);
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

    [Fact]
    public void BeastSuperRageRepairCap_ConstructorClampsPositive()
    {
        Assert.Throws<System.ArgumentOutOfRangeException>(() => new MarkedHealthService(
            HealthBalanceOptions.Defaults,
            () => 0,
            () => 0,
            () => "Warrior",
            () => false,
            _ => { },
            0));
    }
}
