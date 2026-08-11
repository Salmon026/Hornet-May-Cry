using CrestsEvolve.Core.UI;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class StatusIconLedgerTests
{
    [Fact]
    public void Register_Set_ClampsAndBumpsRevision()
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("a", "owner-a", 6));
        var revisionAfterRegister = ledger.Revision;

        ledger.Set("a", "owner-a", 99);
        var snapshot = ledger.Snapshot();

        Assert.Equal(6, snapshot.Icons.Single(i => i.Key == "a").Current);
        Assert.True(ledger.Revision > revisionAfterRegister);
    }

    [Fact]
    public void AddAndConsume_ChangeValue()
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("a", "owner-a", 3));

        Assert.Equal(2, ledger.Add("a", "owner-a", 2));
        Assert.Equal(1, ledger.Consume("a", "owner-a"));
        Assert.Equal(0, ledger.Consume("a", "owner-a", 5));
    }

    [Fact]
    public void WrongOwner_Throws()
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("a", "owner-a", 3));

        Assert.Throws<InvalidOperationException>(() => ledger.Set("a", "owner-b", 1));
    }

    [Fact]
    public void Unregistered_Throws()
    {
        var ledger = new StatusIconLedger();
        Assert.Throws<InvalidOperationException>(() => ledger.Set("missing", "owner", 1));
    }

    [Fact]
    public void ResetAll_ClearsAllValues()
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("a", "owner-a", 3));
        ledger.Register(new StatusIconDefinition("b", "owner-b", 5));
        ledger.Set("a", "owner-a", 2);
        ledger.Set("b", "owner-b", 5);

        ledger.ResetAll();

        Assert.All(ledger.Snapshot().Icons, icon => Assert.Equal(0, icon.Current));
    }

    [Fact]
    public void SetVisible_TogglesAndAppearsInSnapshot()
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("a", "owner-a", 3));

        ledger.SetVisible("a", "owner-a", false);
        Assert.False(ledger.Snapshot().Icons.Single(i => i.Key == "a").Visible);

        ledger.SetVisible("a", "owner-a", true);
        Assert.True(ledger.Snapshot().Icons.Single(i => i.Key == "a").Visible);
    }

    [Fact]
    public void SetColorOverride_AppearsInSnapshot()
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("a", "owner-a", 3));

        ledger.SetColorOverride("a", "owner-a", "#FFFFFF");
        Assert.Equal("#FFFFFF", ledger.Snapshot().Icons.Single(i => i.Key == "a").ColorOverride);

        ledger.SetColorOverride("a", "owner-a", null);
        Assert.Null(ledger.Snapshot().Icons.Single(i => i.Key == "a").ColorOverride);
    }

    [Fact]
    public void SetText_AppearsInSnapshotAndBumpsRevision()
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("a", "owner-a", 3));
        var revision = ledger.Revision;

        ledger.SetText("a", "owner-a", "105");
        var icon = ledger.Snapshot().Icons.Single(i => i.Key == "a");
        Assert.Equal("105", icon.Text);
        Assert.True(ledger.Revision > revision);

        var after = ledger.Revision;
        ledger.SetText("a", "owner-a", "105");
        Assert.Equal(after, ledger.Revision);
    }

    [Fact]
    public void SetMax_ChangesMaxAndClampsCurrent()
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("a", "owner-a", 6));
        ledger.Set("a", "owner-a", 5);

        ledger.SetMax("a", "owner-a", 3);

        var icon = ledger.Snapshot().Icons.Single(i => i.Key == "a");
        Assert.Equal(3, icon.Max);
        Assert.Equal(3, icon.Current);
    }

    [Fact]
    public void SetMax_WrongOwner_Throws()
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("a", "owner-a", 6));

        Assert.Throws<InvalidOperationException>(() => ledger.SetMax("a", "owner-b", 3));
    }

    [Fact]
    public void SetMax_InvalidMax_Throws()
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("a", "owner-a", 6));

        Assert.Throws<ArgumentOutOfRangeException>(() => ledger.SetMax("a", "owner-a", 0));
    }

    [Fact]
    public void SetMax_SameMax_DoesNotBumpRevision()
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("a", "owner-a", 6));
        var before = ledger.Revision;

        ledger.SetMax("a", "owner-a", 6);

        Assert.Equal(before, ledger.Revision);
    }

    [Fact]
    public void RegisterRange_RegistersAll()
    {
        var ledger = new StatusIconLedger();
        ledger.RegisterRange(new[]
        {
            new StatusIconDefinition("a", "owner-a", 3),
            new StatusIconDefinition("b", "owner-b", 5),
        });

        var keys = ledger.Snapshot().Icons.Select(i => i.Key).ToArray();
        Assert.Equal(new[] { "a", "b" }, keys);
    }

    [Fact]
    public void RegisterRange_IsIdempotent()
    {
        var ledger = new StatusIconLedger();
        var defs = new[] { new StatusIconDefinition("a", "owner-a", 3) };
        ledger.RegisterRange(defs);
        var revision = ledger.Revision;

        ledger.RegisterRange(defs);

        Assert.Equal(revision, ledger.Revision);
    }

    [Fact]
    public void RegisterRange_ConflictThrows()
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("a", "owner-a", 3));

        Assert.Throws<InvalidOperationException>(
            () => ledger.RegisterRange(new[] { new StatusIconDefinition("a", "owner-b", 3) }));
    }

    [Fact]
    public void Snapshot_PreservesRegistrationOrder()
    {
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("b", "owner-b", 1));
        ledger.Register(new StatusIconDefinition("a", "owner-a", 1));

        var keys = ledger.Snapshot().Icons.Select(i => i.Key).ToArray();
        Assert.Equal(new[] { "b", "a" }, keys);
    }
}
