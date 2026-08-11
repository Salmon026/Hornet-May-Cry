using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Tools;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class DiceToolStateTests
{
    private static (StatusIconLedger Ledger, string Key, DiceToolState Dice) Create(
        bool whiteMode,
        bool diceEquipped,
        bool ioniaEquipped,
        bool wandererCrest,
        float blockChance = 0f,
        float critChance = 0f,
        float effectiveCritChance = 0f)
    {
        var ledger = new StatusIconLedger();
        var key = ToolCatalog.IconKey(DiceToolState.ToolName);
        ledger.Register(new StatusIconDefinition(key, "tool-equip", 12));
        var dice = new DiceToolState(
            ledger,
            () => whiteMode,
            () => diceEquipped,
            () => ioniaEquipped,
            () => wandererCrest,
            () => blockChance,
            () => critChance,
            () => effectiveCritChance);
        return (ledger, key, dice);
    }

    [Fact]
    public void YellowMode_ShowsBlockChanceAsTicksOutOfEight()
    {
        var (ledger, key, dice) = Create(false, true, false, false, blockChance: 25f);

        dice.Tick();

        var icon = ledger.Snapshot().Icons.Single(i => i.Key == key);
        Assert.Equal(8, icon.Max);
        Assert.Equal(5, icon.Current);
        Assert.True(icon.Visible);
        Assert.Null(icon.ColorOverride);
    }

    [Fact]
    public void WhiteMode_ShowsCritChanceAsTicksOutOfTwelve()
    {
        var (ledger, key, dice) = Create(true, true, false, false, critChance: 9f);

        dice.Tick();

        var icon = ledger.Snapshot().Icons.Single(i => i.Key == key);
        Assert.Equal(12, icon.Max);
        Assert.Equal(9, icon.Current);
        Assert.Equal(ToolCatalog.WhiteColor, icon.ColorOverride);
    }

    [Fact]
    public void Ionia_AlwaysVisibleWhite_WithEffectiveCritChance()
    {
        var (ledger, key, dice) = Create(false, false, true, true, effectiveCritChance: 0.05f);

        dice.Tick();

        var icon = ledger.Snapshot().Icons.Single(i => i.Key == key);
        Assert.True(icon.Visible);
        Assert.Equal(12, icon.Max);
        Assert.Equal(5, icon.Current);
        Assert.Equal(ToolCatalog.WhiteColor, icon.ColorOverride);
    }

    [Fact]
    public void Ionia_NonWanderer_ShowsZero()
    {
        var (ledger, key, dice) = Create(false, false, true, false, effectiveCritChance: 0.5f);

        dice.Tick();

        var icon = ledger.Snapshot().Icons.Single(i => i.Key == key);
        Assert.True(icon.Visible);
        Assert.Equal(0, icon.Current);
    }

    [Fact]
    public void IoniaOff_NotEquipped_Hidden()
    {
        var (ledger, key, dice) = Create(false, false, false, false, blockChance: 50f);

        dice.Tick();

        var icon = ledger.Snapshot().Icons.Single(i => i.Key == key);
        Assert.False(icon.Visible);
        Assert.Equal(0, icon.Current);
        Assert.Null(icon.ColorOverride);
    }

    [Fact]
    public void EffectiveCritChance_ClampedToTwelveTicks()
    {
        var (ledger, key, dice) = Create(false, false, true, true, effectiveCritChance: 1f);

        dice.Tick();

        var icon = ledger.Snapshot().Icons.Single(i => i.Key == key);
        Assert.Equal(12, icon.Current);
    }
}
