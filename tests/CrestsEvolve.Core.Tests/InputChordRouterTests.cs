using CrestsEvolve.Core.Input;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class InputChordRouterTests
{
    private static InputSnapshot Snapshot(
        bool up = false,
        bool down = false,
        bool healPressed = false,
        bool attackPressed = false,
        bool attackHeld = false,
        int chargeStage = 0,
        bool hasControl = true,
        bool inMenuOrCutscene = false) =>
        new(up, down, healPressed, attackPressed, attackHeld, chargeStage, false, hasControl, inMenuOrCutscene);

    [Fact]
    public void Resolve_HigherPriorityWins()
    {
        var router = new InputChordRouter();
        router.Register("low", priority: 5, s => s.Down && s.HealPressed, () => true);
        router.Register("high", priority: 20, s => s.Down && s.HealPressed, () => true);

        var result = router.Resolve(Snapshot(down: true, healPressed: true));

        Assert.NotNull(result);
        Assert.Equal("high", result.ActionId);
    }

    [Fact]
    public void Resolve_MenuOrCutscene_ReturnsNull()
    {
        var router = new InputChordRouter();
        router.Register("heal", priority: 10, s => s.HealPressed, () => true);

        var result = router.Resolve(Snapshot(healPressed: true, inMenuOrCutscene: true));

        Assert.Null(result);
    }

    [Fact]
    public void Resolve_NoControl_ReturnsNull()
    {
        var router = new InputChordRouter();
        router.Register("heal", priority: 10, s => s.HealPressed, () => true);

        var result = router.Resolve(Snapshot(healPressed: true, hasControl: false));

        Assert.Null(result);
    }

    [Fact]
    public void Resolve_SameFrame_ReturnsSingleExclusiveAction()
    {
        var router = new InputChordRouter();
        router.Register("a", priority: 10, s => s.AttackPressed && s.HealPressed, () => true);
        router.Register("b", priority: 5, s => s.AttackPressed && s.HealPressed, () => true);

        var result = router.Resolve(Snapshot(attackPressed: true, healPressed: true));

        Assert.NotNull(result);
        Assert.Equal("a", result.ActionId);
    }

    [Fact]
    public void Resolve_LongPress_TakesPriorityOverShortPress()
    {
        var router = new InputChordRouter();
        router.Register("short", priority: 5, s => s.AttackPressed, () => true, consumeAttack: true);
        router.Register("long", priority: 10, s => s.AttackHeld && s.ChargeStage >= 2, () => true, consumeAttack: true);

        var shortResult = router.Resolve(Snapshot(attackPressed: true, attackHeld: true, chargeStage: 1));
        var longResult = router.Resolve(Snapshot(attackPressed: true, attackHeld: true, chargeStage: 2));

        Assert.Equal("short", shortResult!.ActionId);
        Assert.Equal("long", longResult!.ActionId);
    }

    [Fact]
    public void Resolve_ReturnsConsumeFlags()
    {
        var router = new InputChordRouter();
        router.Register("heal-chord", priority: 10, s => s.Up && s.HealPressed, () => true, consumeHeal: true);

        var result = router.Resolve(Snapshot(up: true, healPressed: true))!;

        Assert.True(result.ConsumeHeal);
        Assert.False(result.ConsumeAttack);
    }

    [Fact]
    public void Resolve_StatePredicateFalse_SkipsRegistration()
    {
        var router = new InputChordRouter();
        var enabled = false;
        router.Register("disabled", priority: 10, s => s.HealPressed, () => enabled);

        Assert.Null(router.Resolve(Snapshot(healPressed: true)));

        enabled = true;
        Assert.NotNull(router.Resolve(Snapshot(healPressed: true)));
    }

    [Fact]
    public void ChordHelpers_RegisterAndResolve()
    {
        var router = new InputChordRouter();
        router.Register("hunter.super-rage", priority: 100, InputChordRouter.UpPlusHeal(), () => true);
        router.Register("hunter.special-state", priority: 90, InputChordRouter.DownPlusHeal(), () => true);
        router.Register("hunter.charge-skill", priority: 80, InputChordRouter.ChargePlusHeal(), () => true);

        Assert.Equal("hunter.super-rage", router.Resolve(Snapshot(up: true, healPressed: true))!.ActionId);
        Assert.Equal("hunter.special-state", router.Resolve(Snapshot(down: true, healPressed: true))!.ActionId);
        Assert.Equal(
            "hunter.charge-skill",
            router.Resolve(Snapshot(attackHeld: true, chargeStage: 2, healPressed: true))!.ActionId);
    }
}
