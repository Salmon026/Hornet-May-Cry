using System;

namespace CrestsEvolve.Core.Health;

/// <summary>
/// 标记血总账：红/绿/紫/蓝四个池 + 碎面甲恢复次数（BEA/WIT/ARC 共用）。
/// 切换纹章时 TransferMarkedToBlue() 把红/绿/紫转为蓝血；临时上限只投影不写存档。
/// </summary>
public sealed class MarkedHealthLedger
{
    private readonly MarkedHealthPool _red;
    private readonly MarkedHealthPool _green;
    private readonly MarkedHealthPool _purple;
    private readonly MarkedHealthPool _blue;
    private readonly int _shardRepairCapacity;
    private readonly int _shardConversionUnit;
    private int _shardRepairCount;
    private int _shardRepairRemainder;

    public MarkedHealthLedger(
        int redCapacity,
        int greenCapacity,
        int purpleCapacity,
        int blueCapacity,
        int shardRepairCapacity,
        int shardConversionUnit = 3)
    {
        if (shardRepairCapacity < 0) throw new ArgumentOutOfRangeException(nameof(shardRepairCapacity));
        if (shardConversionUnit <= 0) throw new ArgumentOutOfRangeException(nameof(shardConversionUnit));
        _red = new MarkedHealthPool(MarkedHealthKind.BeastRed, redCapacity, 1);
        _green = new MarkedHealthPool(MarkedHealthKind.WitchGreen, greenCapacity, 1);
        _purple = new MarkedHealthPool(MarkedHealthKind.ArchitectPurple, purpleCapacity, 1);
        _blue = new MarkedHealthPool(MarkedHealthKind.Blue, blueCapacity, 1);
        _shardRepairCapacity = shardRepairCapacity;
        _shardConversionUnit = shardConversionUnit;
    }

    public int ShardRepairCount => _shardRepairCount;
    public int ShardRepairRemainder => _shardRepairRemainder;

    public int GetValue(MarkedHealthKind kind) => PoolFor(kind).Value;
    public int RemainderOf(MarkedHealthKind kind) => PoolFor(kind).Remainder;

    public int AddRawHealing(MarkedHealthKind kind, int rawHealing)
    {
        if (rawHealing <= 0) return 0;
        if (kind == MarkedHealthKind.ShardRepair) return AddShardRepairRaw(rawHealing);
        return PoolFor(kind).AddRawHealing(rawHealing);
    }

    public int AddShardRepairRaw(int rawHealing)
    {
        if (rawHealing <= 0) return 0;
        var total = _shardRepairRemainder + rawHealing;
        var units = total / _shardConversionUnit;
        _shardRepairRemainder = total % _shardConversionUnit;
        var accepted = Math.Min(units, _shardRepairCapacity - _shardRepairCount);
        _shardRepairCount += accepted;
        return accepted;
    }

    public int ConsumeForHeal(MarkedHealthKind kind, int amount) => PoolFor(kind).Consume(amount);

    public int ConsumeAll(MarkedHealthKind kind) => PoolFor(kind).ConsumeAll();

    /// <summary>
    /// 切换纹章时红/绿/紫标记血转为蓝血（BEA-014/WIT-014）；蓝血容量溢出部分丢弃。
    /// </summary>
    public int TransferMarkedToBlue()
    {
        int converted = ConsumeAll(MarkedHealthKind.BeastRed)
                      + ConsumeAll(MarkedHealthKind.WitchGreen)
                      + ConsumeAll(MarkedHealthKind.ArchitectPurple);
        if (converted > 0) _blue.AddRawHealing(converted);
        return converted;
    }

    public void ResetTransient()
    {
        _red.Clear();
        _green.Clear();
        _purple.Clear();
        _blue.Clear();
        _shardRepairCount = 0;
        _shardRepairRemainder = 0;
    }

    private MarkedHealthPool PoolFor(MarkedHealthKind kind) => kind switch
    {
        MarkedHealthKind.BeastRed => _red,
        MarkedHealthKind.WitchGreen => _green,
        MarkedHealthKind.ArchitectPurple => _purple,
        MarkedHealthKind.Blue => _blue,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "ShardRepair is tracked separately."),
    };
}
