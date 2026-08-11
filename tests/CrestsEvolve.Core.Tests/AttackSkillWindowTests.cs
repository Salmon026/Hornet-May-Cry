using CrestsEvolve.Core.Input;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class AttackSkillWindowTests
{
    [Fact]
    public void SkillWithinWindow_ReturnsTrueOnce()
    {
        var clock = new FakeClock();
        var window = new AttackSkillWindow(clock, 0.2);

        window.OnAttack();
        clock.Advance(0.1);

        Assert.True(window.TryConsumeSkill());
        Assert.False(window.TryConsumeSkill());
    }

    [Fact]
    public void SkillAfterWindow_ReturnsFalse()
    {
        var clock = new FakeClock();
        var window = new AttackSkillWindow(clock, 0.2);

        window.OnAttack();
        clock.Advance(0.21);

        Assert.False(window.TryConsumeSkill());
    }

    [Fact]
    public void SkillWithoutAttack_ReturnsFalse()
    {
        var window = new AttackSkillWindow(new FakeClock(), 0.2);
        Assert.False(window.TryConsumeSkill());
    }

    [Fact]
    public void NewAttack_ResetsWindow()
    {
        var clock = new FakeClock();
        var window = new AttackSkillWindow(clock, 0.2);

        window.OnAttack();
        clock.Advance(0.5);
        Assert.False(window.TryConsumeSkill());

        window.OnAttack();
        clock.Advance(0.1);
        Assert.True(window.TryConsumeSkill());
    }

    [Fact]
    public void TryConsumeIn_WithinRange_ConsumesOnce()
    {
        var clock = new FakeClock();
        var window = new AttackSkillWindow(clock, 0.3);

        window.OnAttack();
        clock.Advance(0.25);

        Assert.True(window.TryConsumeIn(0.2, 0.3));
        Assert.False(window.TryConsumeIn(0.2, 0.3));
    }

    [Fact]
    public void TryConsumeIn_BeforeMin_ReturnsFalseAndKeepsWindow()
    {
        var clock = new FakeClock();
        var window = new AttackSkillWindow(clock, 0.3);

        window.OnAttack();
        clock.Advance(0.1);

        Assert.False(window.TryConsumeIn(0.2, 0.3));
        clock.Advance(0.15);
        Assert.True(window.TryConsumeIn(0.2, 0.3));
    }

    [Fact]
    public void TryConsumeIn_AfterMax_ReturnsFalse()
    {
        var clock = new FakeClock();
        var window = new AttackSkillWindow(clock, 0.3);

        window.OnAttack();
        clock.Advance(0.35);

        Assert.False(window.TryConsumeIn(0.2, 0.3));
    }

    [Fact]
    public void TieredPreciseThenBroad_FallsThrough()
    {
        var clock = new FakeClock();
        var window = new AttackSkillWindow(clock, 0.3);

        window.OnAttack();
        clock.Advance(0.22);

        Assert.False(window.TryConsumeIn(0.27, 0.30));
        Assert.True(window.TryConsumeIn(0.20, 0.30));
    }
}
