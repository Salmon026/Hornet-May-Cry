using CrestsEvolve.Core.Health;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class MarkedHealthLedgerTests
{
    private static MarkedHealthLedger Create(int blueCap = 99, int shardCap = 9) =>
        new(redCapacity: 9, greenCapacity: 9, purpleCapacity: 8, blueCapacity: blueCap, shardRepairCapacity: shardCap);

    [Fact]
    public void AddRawHealing_StoresPointsPerKind()
    {
        var ledger = Create();

        ledger.AddRawHealing(MarkedHealthKind.BeastRed, 3);
        ledger.AddRawHealing(MarkedHealthKind.WitchGreen, 2);

        Assert.Equal(3, ledger.GetValue(MarkedHealthKind.BeastRed));
        Assert.Equal(2, ledger.GetValue(MarkedHealthKind.WitchGreen));
        Assert.Equal(0, ledger.GetValue(MarkedHealthKind.Blue));
    }

    [Fact]
    public void AddRawHealing_NegativeOrZero_Noop()
    {
        var ledger = Create();

        Assert.Equal(0, ledger.AddRawHealing(MarkedHealthKind.BeastRed, -5));
        Assert.Equal(0, ledger.AddRawHealing(MarkedHealthKind.BeastRed, 0));
        Assert.Equal(0, ledger.GetValue(MarkedHealthKind.BeastRed));
    }

    [Fact]
    public void AddShardRepairRaw_NegativeOrZero_Noop()
    {
        var ledger = Create();

        Assert.Equal(0, ledger.AddShardRepairRaw(-3));
        Assert.Equal(0, ledger.AddShardRepairRaw(0));
        Assert.Equal(0, ledger.ShardRepairCount);
    }

    [Fact]
    public void Capacity_ClampsPerPool()
    {
        var ledger = Create(blueCap: 2);

        ledger.AddRawHealing(MarkedHealthKind.Blue, 5);

        Assert.Equal(2, ledger.GetValue(MarkedHealthKind.Blue));
    }

    [Fact]
    public void ShardRepair_AccumulatesByConversionUnit()
    {
        var ledger = Create();

        Assert.Equal(0, ledger.AddShardRepairRaw(2));
        Assert.Equal(1, ledger.AddShardRepairRaw(1));
        Assert.Equal(1, ledger.ShardRepairCount);
        Assert.Equal(0, ledger.ShardRepairRemainder);
    }

    [Fact]
    public void ShardRepair_CapClamps()
    {
        var ledger = Create(shardCap: 1);

        ledger.AddShardRepairRaw(6);

        Assert.Equal(1, ledger.ShardRepairCount);
        Assert.Equal(0, ledger.ShardRepairRemainder);
    }

    [Fact]
    public void ConsumeForHeal_ClampsToAvailable()
    {
        var ledger = Create();
        ledger.AddRawHealing(MarkedHealthKind.BeastRed, 3);

        Assert.Equal(2, ledger.ConsumeForHeal(MarkedHealthKind.BeastRed, 2));
        Assert.Equal(1, ledger.ConsumeForHeal(MarkedHealthKind.BeastRed, 5));
        Assert.Equal(0, ledger.GetValue(MarkedHealthKind.BeastRed));
    }

    [Fact]
    public void ConsumeAll_ClearsPoolAndRemainder()
    {
        var ledger = Create();
        ledger.AddRawHealing(MarkedHealthKind.WitchGreen, 3);

        Assert.Equal(3, ledger.ConsumeAll(MarkedHealthKind.WitchGreen));
        Assert.Equal(0, ledger.GetValue(MarkedHealthKind.WitchGreen));
    }

    [Fact]
    public void TransferMarkedToBlue_ConvertsAndConserves()
    {
        var ledger = Create(blueCap: 99);
        ledger.AddRawHealing(MarkedHealthKind.BeastRed, 2);
        ledger.AddRawHealing(MarkedHealthKind.WitchGreen, 3);
        ledger.AddRawHealing(MarkedHealthKind.ArchitectPurple, 1);

        var converted = ledger.TransferMarkedToBlue();

        Assert.Equal(6, converted);
        Assert.Equal(6, ledger.GetValue(MarkedHealthKind.Blue));
        Assert.Equal(0, ledger.GetValue(MarkedHealthKind.BeastRed));
        Assert.Equal(0, ledger.GetValue(MarkedHealthKind.WitchGreen));
        Assert.Equal(0, ledger.GetValue(MarkedHealthKind.ArchitectPurple));
    }

    [Fact]
    public void TransferMarkedToBlue_BlueCapOverflow_DropsExcess()
    {
        var ledger = Create(blueCap: 4);
        ledger.AddRawHealing(MarkedHealthKind.BeastRed, 6);

        var converted = ledger.TransferMarkedToBlue();

        Assert.Equal(6, converted);
        Assert.Equal(4, ledger.GetValue(MarkedHealthKind.Blue));
        Assert.Equal(0, ledger.GetValue(MarkedHealthKind.BeastRed));
    }

    [Fact]
    public void TransferMarkedToBlue_WhenEmpty_ReturnsZero()
    {
        var ledger = Create();

        Assert.Equal(0, ledger.TransferMarkedToBlue());
    }

    [Fact]
    public void ResetTransient_ClearsAll()
    {
        var ledger = Create();
        ledger.AddRawHealing(MarkedHealthKind.BeastRed, 2);
        ledger.AddShardRepairRaw(5);

        ledger.ResetTransient();

        Assert.Equal(0, ledger.GetValue(MarkedHealthKind.BeastRed));
        Assert.Equal(0, ledger.ShardRepairCount);
        Assert.Equal(0, ledger.ShardRepairRemainder);
    }

    [Fact]
    public void Constructor_InvalidShardUnit_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MarkedHealthLedger(9, 9, 8, 99, 9, shardConversionUnit: 0));
    }
}
