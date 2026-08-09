using CrestsEvolve.Core.Resources;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class VirtualToolInventoryTests
{
    [Fact]
    public void Add_Get_RoundTrip()
    {
        var inventory = new VirtualToolInventory();

        inventory.Add("pin", 3);

        Assert.Equal(3, inventory.Get("pin"));
        Assert.Equal(0, inventory.Get("missing"));
    }

    [Fact]
    public void TryConsume_Success_ReducesStock()
    {
        var inventory = new VirtualToolInventory();
        inventory.Add("pin", 2);

        Assert.True(inventory.TryConsume("pin"));

        Assert.Equal(1, inventory.Get("pin"));
    }

    [Fact]
    public void TryConsume_ZeroAmount_ReturnsTrueWithoutChange()
    {
        var inventory = new VirtualToolInventory();

        Assert.True(inventory.TryConsume("pin", 0));
        Assert.Equal(0, inventory.Get("pin"));
    }

    [Fact]
    public void TryConsume_Insufficient_FiresShortage_AndFails()
    {
        var inventory = new VirtualToolInventory();
        var shortage = new List<(string ToolId, int Missing)>();
        inventory.ToolShortage += (id, amount) => shortage.Add((id, amount));

        Assert.False(inventory.TryConsume("pin"));

        var hit = Assert.Single(shortage);
        Assert.Equal("pin", hit.ToolId);
        Assert.Equal(1, hit.Missing);
    }

    [Fact]
    public void Replenish_FiresRequest_AndRefills()
    {
        var inventory = new VirtualToolInventory();
        var requests = new List<(string ToolId, int Amount)>();
        inventory.ToolReplenishRequested += (id, amount) => requests.Add((id, amount));
        inventory.Add("pin", 1);

        Assert.True(inventory.Replenish("pin", 3));

        Assert.Equal(3, inventory.Get("pin"));
        var hit = Assert.Single(requests);
        Assert.Equal(2, hit.Amount);
    }

    [Fact]
    public void Replenish_AlreadyAtTarget_NoEvent()
    {
        var inventory = new VirtualToolInventory();
        var requests = new List<(string ToolId, int Amount)>();
        inventory.ToolReplenishRequested += (id, amount) => requests.Add((id, amount));
        inventory.Add("pin", 3);

        inventory.Replenish("pin", 3);

        Assert.Empty(requests);
        Assert.Equal(3, inventory.Get("pin"));
    }

    [Fact]
    public void NegativeArguments_Throw()
    {
        var inventory = new VirtualToolInventory();

        Assert.Throws<ArgumentOutOfRangeException>(() => inventory.Add("pin", -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => inventory.TryConsume("pin", -1));
        Assert.Throws<ArgumentException>(() => inventory.TryConsume("", 1));
    }
}

public sealed class VirtualToolServiceVirtualTests
{
    [Fact]
    public void TryUseVirtual_Success_ConsumesToolAndResource()
    {
        var ledger = new ResourceLedger();
        ledger.Set("silk", 10);
        var inventory = new VirtualToolInventory();
        inventory.Add("pin", 1);
        var service = new VirtualToolService(ledger);

        Assert.True(service.TryUseVirtual("pin", inventory, "silk", 4, () => true));

        Assert.Equal(0, inventory.Get("pin"));
        Assert.Equal(6, ledger.Get("silk"));
    }

    [Fact]
    public void TryUseVirtual_LedgerInsufficient_RefundsTool()
    {
        var ledger = new ResourceLedger();
        ledger.Set("silk", 2);
        var inventory = new VirtualToolInventory();
        inventory.Add("pin", 1);
        var service = new VirtualToolService(ledger);

        Assert.False(service.TryUseVirtual("pin", inventory, "silk", 4, () => true));

        Assert.Equal(1, inventory.Get("pin"));
        Assert.Equal(2, ledger.Get("silk"));
    }

    [Fact]
    public void TryUseVirtual_ActionFails_RefundsTool()
    {
        var ledger = new ResourceLedger();
        ledger.Set("silk", 10);
        var inventory = new VirtualToolInventory();
        inventory.Add("pin", 1);
        var service = new VirtualToolService(ledger);

        Assert.False(service.TryUseVirtual("pin", inventory, "silk", 4, () => false));

        Assert.Equal(1, inventory.Get("pin"));
        Assert.Equal(10, ledger.Get("silk"));
    }

    [Fact]
    public void TryUseVirtual_ActionThrows_RefundsTool()
    {
        var ledger = new ResourceLedger();
        ledger.Set("silk", 10);
        var inventory = new VirtualToolInventory();
        inventory.Add("pin", 1);
        var service = new VirtualToolService(ledger);

        Assert.Throws<InvalidOperationException>(() =>
            service.TryUseVirtual("pin", inventory, "silk", 4, () => throw new InvalidOperationException("boom")));

        Assert.Equal(1, inventory.Get("pin"));
        Assert.Equal(10, ledger.Get("silk"));
    }

    [Fact]
    public void TryUseVirtual_NoToolStock_FailsWithoutResourceSpend()
    {
        var ledger = new ResourceLedger();
        ledger.Set("silk", 10);
        var inventory = new VirtualToolInventory();
        var service = new VirtualToolService(ledger);

        Assert.False(service.TryUseVirtual("pin", inventory, "silk", 4, () => true));

        Assert.Equal(10, ledger.Get("silk"));
    }
}
