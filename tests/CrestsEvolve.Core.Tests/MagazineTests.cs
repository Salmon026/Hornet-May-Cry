using CrestsEvolve.Core.Resources;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class MagazineTests
{
    [Fact]
    public void Load_ConsumesBeadsFromLedger()
    {
        var ledger = new ResourceLedger();
        ledger.Set("beads", 100);
        var magazine = new Magazine(ledger, "beads", 80);

        Assert.True(magazine.TryLoad());

        Assert.Equal(80, magazine.Loaded);
        Assert.Equal(20, ledger.Get("beads"));
    }

    [Fact]
    public void Unload_ReturnsBeads_Conservation()
    {
        var ledger = new ResourceLedger();
        ledger.Set("beads", 100);
        var magazine = new Magazine(ledger, "beads", 80);
        magazine.TryLoad();
        magazine.TryConsume(30);

        magazine.Unload();

        Assert.Equal(0, magazine.Loaded);
        // 100 初始 - 30 已消耗 = 70；未消耗的 50 全额归还。
        Assert.Equal(70, ledger.Get("beads"));
    }

    [Fact]
    public void TryConsume_SpendsFromLoaded()
    {
        var ledger = new ResourceLedger();
        ledger.Set("beads", 100);
        var magazine = new Magazine(ledger, "beads", 80);
        magazine.TryLoad();

        Assert.True(magazine.TryConsume(20));
        Assert.Equal(60, magazine.Loaded);
    }

    [Fact]
    public void TryConsume_MoreThanLoaded_Fails()
    {
        var ledger = new ResourceLedger();
        ledger.Set("beads", 100);
        var magazine = new Magazine(ledger, "beads", 80);
        magazine.TryLoad();

        Assert.False(magazine.TryConsume(81));
        Assert.Equal(80, magazine.Loaded);
    }

    [Fact]
    public void TryLoad_InsufficientBeads_Fails()
    {
        var ledger = new ResourceLedger();
        ledger.Set("beads", 10);
        var magazine = new Magazine(ledger, "beads", 80);

        Assert.False(magazine.TryLoad());
        Assert.Equal(0, magazine.Loaded);
        Assert.Equal(10, ledger.Get("beads"));
    }

    [Fact]
    public void Constructor_InvalidCapacity_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Magazine(new ResourceLedger(), "beads", 0));
    }
}
