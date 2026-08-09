using CrestsEvolve.Core.Charms;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class CharmEnhancementRegistryTests
{
    private sealed class FakeEnhancement : ICharmEnhancement
    {
        public FakeEnhancement(string charmId) => CharmId = charmId;
        public string CharmId { get; }
        public int ApplyCount { get; private set; }
        public int RevertCount { get; private set; }
        public void Apply(ICharmEnhancementContext context) => ApplyCount++;
        public void Revert(ICharmEnhancementContext context) => RevertCount++;
    }

    [Fact]
    public void Register_TryGet_RoundTrip()
    {
        var registry = new CharmEnhancementRegistry();
        var dice = new FakeEnhancement("dice");
        registry.Register(dice);

        Assert.True(registry.IsRegistered("dice"));
        Assert.True(registry.TryGet("dice", out var found));
        Assert.Same(dice, found);
    }

    [Fact]
    public void Register_DuplicateId_Throws()
    {
        var registry = new CharmEnhancementRegistry();
        registry.Register(new FakeEnhancement("dice"));

        Assert.Throws<InvalidOperationException>(() => registry.Register(new FakeEnhancement("dice")));
    }

    [Fact]
    public void Activate_CallsApply_Once()
    {
        var registry = new CharmEnhancementRegistry();
        var dice = new FakeEnhancement("dice");
        registry.Register(dice);
        var context = new CharmEnhancementContext();

        registry.Activate("dice", context);
        registry.Activate("dice", context);

        Assert.Equal(1, dice.ApplyCount);
        Assert.Equal(new[] { "dice" }, registry.ActiveCharmIds);
    }

    [Fact]
    public void DeactivateAll_CallsRevertForAllActive()
    {
        var registry = new CharmEnhancementRegistry();
        var a = new FakeEnhancement("a");
        var b = new FakeEnhancement("b");
        registry.Register(new[] { a, b });
        var context = new CharmEnhancementContext();
        registry.Activate("a", context);
        registry.Activate("b", context);

        registry.DeactivateAll(context);

        Assert.Equal(1, a.RevertCount);
        Assert.Equal(1, b.RevertCount);
        Assert.Empty(registry.ActiveCharmIds);
    }

    [Fact]
    public void Activate_UnknownCharm_Throws()
    {
        var registry = new CharmEnhancementRegistry();

        Assert.Throws<KeyNotFoundException>(() => registry.Activate("missing", new CharmEnhancementContext()));
    }

    [Fact]
    public void SpecialCharmSlots_SetAndClear()
    {
        var slots = new SpecialCharmSlots();
        slots.Set("hunter", "dice", "claw-mirror");

        Assert.Equal("hunter", slots.Current.CrestId);
        Assert.Equal("dice", slots.Current.SlotA);
        Assert.Equal("claw-mirror", slots.Current.SlotB);

        slots.Clear();
        Assert.True(slots.Current.IsEmpty);
    }

    [Fact]
    public void InMemoryProjection_ClampsOffset_AndTracksSource()
    {
        var projection = new InMemoryCharmLevelProjection();

        projection.SetOffset(2, "HUN-002");

        Assert.Equal(2, projection.CurrentOffset);
        Assert.Equal("HUN-002", projection.Source);

        projection.SetOffset(-3, "reset");
        Assert.Equal(0, projection.CurrentOffset);
    }
}
