using CrestsEvolve.GameInterop;
using CrestsEvolve.GameInterop.Patches;
using GlobalEnums;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class WandererSuperRageCritPatchTests
{
    private static HitInstance NailHit(bool critical = false) => new()
    {
        IsHeroDamage = true,
        AttackType = AttackTypes.Nail,
        DamageDealt = 10,
        CriticalHit = critical,
    };

    [Fact]
    public void ComputeExtraCritChance_ClampedToUnitInterval()
    {
        Assert.Equal(0.0, WandererSuperRageCritPatch.ComputeExtraCritChance(0, 0.02));
        Assert.Equal(0.02, WandererSuperRageCritPatch.ComputeExtraCritChance(1, 0.02));
        Assert.Equal(1.0, WandererSuperRageCritPatch.ComputeExtraCritChance(50, 0.02));
        Assert.Equal(0.0, WandererSuperRageCritPatch.ComputeExtraCritChance(3, -0.1));
    }

    [Fact]
    public void Prefix_ForcesCrit_WhenRollPasses()
    {
        WandererSuperRageBridge.IsActive = () => true;
        WandererSuperRageBridge.BonusCount = () => 1;
        WandererSuperRageBridge.CritPerBonus = () => 0.02;
        WandererSuperRageCritPatch.NextFloat = () => 0.0f;
        try
        {
            var hit = NailHit();
            WandererSuperRageCritPatch.Prefix(ref hit);
            Assert.True(hit.CriticalHit);
        }
        finally
        {
            ResetBridge();
        }
    }

    [Fact]
    public void Prefix_DoesNotOverrideExistingCrit()
    {
        WandererSuperRageBridge.IsActive = () => true;
        WandererSuperRageBridge.BonusCount = () => 100;
        WandererSuperRageBridge.CritPerBonus = () => 0.02;
        WandererSuperRageCritPatch.NextFloat = () => 1.0f;
        try
        {
            var hit = NailHit(critical: true);
            WandererSuperRageCritPatch.Prefix(ref hit);
            Assert.True(hit.CriticalHit);
        }
        finally
        {
            ResetBridge();
        }
    }

    [Fact]
    public void Prefix_SkipsNonMeleeAttacks()
    {
        WandererSuperRageBridge.IsActive = () => true;
        WandererSuperRageBridge.BonusCount = () => 100;
        WandererSuperRageBridge.CritPerBonus = () => 0.02;
        WandererSuperRageCritPatch.NextFloat = () => 0.0f;
        try
        {
            var hit = new HitInstance
            {
                IsHeroDamage = true,
                AttackType = AttackTypes.Spell,
                DamageDealt = 10,
                CriticalHit = false,
            };
            WandererSuperRageCritPatch.Prefix(ref hit);
            Assert.False(hit.CriticalHit);
        }
        finally
        {
            ResetBridge();
        }
    }

    [Fact]
    public void Prefix_Inactive_DoesNothing()
    {
        WandererSuperRageBridge.IsActive = () => false;
        WandererSuperRageCritPatch.NextFloat = () => 0.0f;
        try
        {
            var hit = NailHit();
            WandererSuperRageCritPatch.Prefix(ref hit);
            Assert.False(hit.CriticalHit);
        }
        finally
        {
            ResetBridge();
        }
    }

    private static void ResetBridge()
    {
        WandererSuperRageBridge.IsActive = () => false;
        WandererSuperRageBridge.BonusCount = () => 0;
        WandererSuperRageBridge.CritPerBonus = () => 0.02;
        WandererSuperRageCritPatch.NextFloat = () => UnityEngine.Random.Range(0f, 1f);
    }
}
