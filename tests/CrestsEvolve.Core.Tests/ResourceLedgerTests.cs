using CrestsEvolve.Core.Resources;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ResourceLedgerTests
{
    [Fact]
    public void Reserve_Success_Deducts_AndCommitPersists()
    {
        var ledger = new ResourceLedger();
        ledger.Set("silk", 10);

        using (var transaction = ledger.Reserve("silk", 4, "test"))
        {
            Assert.True(transaction.Success);
            Assert.Equal(6, ledger.Get("silk"));
            transaction.Commit();
        }

        Assert.Equal(6, ledger.Get("silk"));
    }

    [Fact]
    public void Reserve_Success_DisposeWithoutCommit_Refunds()
    {
        var ledger = new ResourceLedger();
        ledger.Set("silk", 10);

        var transaction = ledger.Reserve("silk", 4, "test");
        transaction.Dispose();

        Assert.Equal(10, ledger.Get("silk"));
    }

    [Fact]
    public void Reserve_DoubleDispose_RefundsOnce()
    {
        var ledger = new ResourceLedger();
        ledger.Set("silk", 10);

        var transaction = ledger.Reserve("silk", 4, "test");
        transaction.Dispose();
        transaction.Dispose();

        Assert.Equal(10, ledger.Get("silk"));
    }

    [Fact]
    public void Reserve_Failure_ReturnsFailed_NoDeduction_AndCommitThrows()
    {
        var ledger = new ResourceLedger();
        ledger.Set("silk", 3);

        using var transaction = ledger.Reserve("silk", 4, "test");

        Assert.False(transaction.Success);
        Assert.Equal(3, ledger.Get("silk"));
        Assert.Throws<InvalidOperationException>(() => transaction.Commit());
    }

    [Fact]
    public void Set_Negative_ClampsToZero()
    {
        var ledger = new ResourceLedger();

        ledger.Set("silk", -10);

        Assert.Equal(0, ledger.Get("silk"));
    }

    [Fact]
    public void VirtualToolService_ActionThrows_RefundsReserved()
    {
        var ledger = new ResourceLedger();
        ledger.Set("silk", 10);
        var service = new VirtualToolService(ledger);

        Assert.Throws<InvalidOperationException>(() =>
            service.TryUse("tool", "silk", 4, () => throw new InvalidOperationException("boom")));

        Assert.Equal(10, ledger.Get("silk"));
    }

    [Fact]
    public void VirtualToolService_ActionFails_RefundsReserved()
    {
        var ledger = new ResourceLedger();
        ledger.Set("silk", 10);
        var service = new VirtualToolService(ledger);

        Assert.False(service.TryUse("tool", "silk", 4, () => false));

        Assert.Equal(10, ledger.Get("silk"));
    }

    [Fact]
    public void VirtualToolService_Success_CommitsConsumption()
    {
        var ledger = new ResourceLedger();
        ledger.Set("silk", 10);
        var service = new VirtualToolService(ledger);

        Assert.True(service.TryUse("tool", "silk", 4, () => true));

        Assert.Equal(6, ledger.Get("silk"));
    }
}
