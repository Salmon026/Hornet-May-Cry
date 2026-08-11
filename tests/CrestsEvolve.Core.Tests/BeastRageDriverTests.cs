using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Features.Rage;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class BeastRageDriverTests
{
    private sealed class Harness
    {
        public bool RageActive;
        public bool VanillaActive;
        public bool SuperRageActive;
        public bool LastBlocked;
        public int ActivateCount;
        public int BlockCalls;
        public int UnblockCalls;
        public BeastRageDriver Driver;
        public GameEventHub Events;

        public Harness()
        {
            var log = new ManualLogSource("test");
            Events = new GameEventHub(log, trace: false);
            Driver = new BeastRageDriver(
                log,
                Events,
                () => RageActive,
                () => VanillaActive,
                () => SuperRageActive,
                () =>
                {
                    ActivateCount++;
                    VanillaActive = true;
                },
                blocked =>
                {
                    if (blocked)
                    {
                        BlockCalls++;
                        LastBlocked = true;
                    }
                    else
                    {
                        UnblockCalls++;
                        LastBlocked = false;
                    }
                });
            Driver.Start();
        }
    }

    [Fact]
    public void RageActive_LocksHealAndActivatesVanilla()
    {
        var h = new Harness { RageActive = true };

        h.Driver.Tick();

        Assert.True(h.Driver.IsHealBlocked);
        Assert.True(h.LastBlocked);
        Assert.Equal(1, h.BlockCalls);
        Assert.Equal(1, h.ActivateCount);
    }

    [Fact]
    public void HealBlocked_VanillaExpired_Reactivates()
    {
        var h = new Harness { RageActive = true, VanillaActive = true };
        h.Driver.Tick();
        Assert.Equal(1, h.ActivateCount);

        h.VanillaActive = false;
        h.Driver.Tick();

        Assert.Equal(2, h.ActivateCount);
    }

    [Fact]
    public void HealRequest_UnlocksHeal()
    {
        var h = new Harness { RageActive = true, VanillaActive = true };
        h.Driver.Tick();
        Assert.True(h.Driver.IsHealBlocked);

        h.Events.PublishRequested(new HealEvent(1, 0, "heal.test"));

        Assert.False(h.Driver.IsHealBlocked);
        Assert.Equal(1, h.UnblockCalls);
    }

    [Fact]
    public void BindCompleted_UnlocksHeal()
    {
        var h = new Harness { RageActive = true, VanillaActive = true };
        h.Driver.Tick();

        h.Events.PublishBindCompleted();

        Assert.False(h.Driver.IsHealBlocked);
    }

    [Fact]
    public void SuperRage_HealAndBind_DoNotUnlock()
    {
        var h = new Harness { RageActive = true, VanillaActive = true, SuperRageActive = true };
        h.Driver.Tick();
        Assert.True(h.Driver.IsHealBlocked);

        h.Events.PublishRequested(new HealEvent(1, 0, "heal.test"));
        h.Events.PublishBindCompleted();

        Assert.True(h.Driver.IsHealBlocked);
        Assert.Equal(0, h.UnblockCalls);
    }

    [Fact]
    public void RageExited_UnlocksHeal()
    {
        var h = new Harness { RageActive = true, VanillaActive = true };
        h.Driver.Tick();

        h.RageActive = false;
        h.Driver.Tick();

        Assert.False(h.Driver.IsHealBlocked);
        Assert.Equal(1, h.UnblockCalls);
    }
}
