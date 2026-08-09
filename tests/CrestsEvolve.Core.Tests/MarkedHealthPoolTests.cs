using CrestsEvolve.Core.Health;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class MarkedHealthPoolTests
{
    [Fact]
    public void AddRawHealing_AccumulatesRemainder_ThenConverts()
    {
        var pool = new MarkedHealthPool(MarkedHealthKind.BeastRed, capacity: 9, conversionUnit: 3);

        Assert.Equal(0, pool.AddRawHealing(2));
        Assert.Equal(0, pool.Value);
        Assert.Equal(2, pool.Remainder);

        Assert.Equal(1, pool.AddRawHealing(1));
        Assert.Equal(1, pool.Value);
        Assert.Equal(0, pool.Remainder);
    }

    [Fact]
    public void AddRawHealing_ClampsToCapacity()
    {
        var pool = new MarkedHealthPool(MarkedHealthKind.Blue, capacity: 2, conversionUnit: 1);

        Assert.Equal(2, pool.AddRawHealing(5));
        Assert.Equal(2, pool.Value);
    }

    [Fact]
    public void Consume_ClampsToAvailable()
    {
        var pool = new MarkedHealthPool(MarkedHealthKind.Blue, capacity: 9, conversionUnit: 1);
        pool.AddRawHealing(3);

        Assert.Equal(3, pool.Consume(5));
        Assert.Equal(0, pool.Value);
        Assert.Equal(0, pool.Consume(1));
    }

    [Fact]
    public void Clear_ResetsValueAndRemainder()
    {
        var pool = new MarkedHealthPool(MarkedHealthKind.Blue, capacity: 9, conversionUnit: 3);
        pool.AddRawHealing(4);
        Assert.Equal(1, pool.Value);
        Assert.Equal(1, pool.Remainder);

        pool.Clear();

        Assert.Equal(0, pool.Value);
        Assert.Equal(0, pool.Remainder);
    }

    [Fact]
    public void ConsumeAll_ReturnsValue_AndClearsRemainder()
    {
        var pool = new MarkedHealthPool(MarkedHealthKind.BeastRed, capacity: 9, conversionUnit: 3);
        pool.AddRawHealing(4);

        var consumed = pool.ConsumeAll();

        Assert.Equal(1, consumed);
        Assert.Equal(0, pool.Value);
        Assert.Equal(0, pool.Remainder);
    }

    [Fact]
    public void Constructor_InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MarkedHealthPool(MarkedHealthKind.Blue, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new MarkedHealthPool(MarkedHealthKind.Blue, 9, 0));
    }
}

public sealed class HealthConversionServiceTests
{
    [Fact]
    public void Apply_FillsWhiteFirst_ThenConvertsOverflow()
    {
        var pool = new MarkedHealthPool(MarkedHealthKind.BeastRed, capacity: 9, conversionUnit: 1);
        var service = new HealthConversionService();

        var transaction = service.Apply(requested: 5, missingWhiteHealth: 3, overflowPool: pool);

        Assert.Equal(5, transaction.Requested);
        Assert.Equal(3, transaction.WhiteHealthApplied);
        Assert.Equal(2, transaction.Overflow);
        Assert.Equal(2, transaction.ConvertedUnits);
        Assert.Equal(MarkedHealthKind.BeastRed, transaction.ConvertedTo);
        Assert.Equal(2, pool.Value);
    }

    [Fact]
    public void Apply_NegativeRequested_ClampsToZero()
    {
        var service = new HealthConversionService();

        var transaction = service.Apply(requested: -5, missingWhiteHealth: 3, overflowPool: null);

        Assert.Equal(0, transaction.WhiteHealthApplied);
        Assert.Equal(0, transaction.Overflow);
        Assert.Equal(0, transaction.ConvertedUnits);
    }

    [Fact]
    public void Apply_NegativeMissing_ClampsWhiteToZero()
    {
        var service = new HealthConversionService();

        var transaction = service.Apply(requested: 5, missingWhiteHealth: -2, overflowPool: null);

        Assert.Equal(0, transaction.WhiteHealthApplied);
        Assert.Equal(5, transaction.Overflow);
    }

    [Fact]
    public void Apply_NoOverflowPool_ReportsZeroConverted()
    {
        var service = new HealthConversionService();

        var transaction = service.Apply(requested: 5, missingWhiteHealth: 2, overflowPool: null);

        Assert.Equal(2, transaction.WhiteHealthApplied);
        Assert.Equal(3, transaction.Overflow);
        Assert.Equal(0, transaction.ConvertedUnits);
        Assert.Null(transaction.ConvertedTo);
    }
}
