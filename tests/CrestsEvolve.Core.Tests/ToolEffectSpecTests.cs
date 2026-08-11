using CrestsEvolve.Features.Tools;
using Xunit;

namespace CrestsEvolve.Core.Tests;

/// <summary>
/// 蓝黄工具表前 5 个蓝工具的等级 2/3 与白槽特殊功能契约测试。
/// </summary>
public sealed class ToolEffectSpecTests
{
    private static ToolDefinition Def(string name)
    {
        var def = ToolCatalog.Find(name);
        Assert.NotNull(def);
        return def!;
    }

    [Fact]
    public void MosscreepTool1_LevelAndWhiteEffects()
    {
        var def = Def("Mosscreep Tool 1");
        Assert.Equal(2, def.ResolveEffects(2, false).MossSpoolsPerHit);
        Assert.Equal(4, def.ResolveEffects(3, false).MossSpoolsPerHit);
        Assert.Equal(1, def.ResolveEffects(0, true).MossSilkPerWhiteHit);
        Assert.Equal(0, def.ResolveEffects(1, false).MossSpoolsPerHit);
    }

    [Fact]
    public void MosscreepTool2_LevelAndWhiteEffects()
    {
        var def = Def("Mosscreep Tool 2");
        Assert.Equal(4, def.ResolveEffects(2, false).MossSpoolsPerHit);
        Assert.Equal(8, def.ResolveEffects(3, false).MossSpoolsPerHit);
        Assert.Equal(2, def.ResolveEffects(0, true).MossSilkPerWhiteHit);
    }

    [Fact]
    public void LavaCharm_LevelAndWhiteEffects()
    {
        var def = Def("Lava Charm");
        Assert.Equal(1, def.ResolveEffects(2, false).LavaCooldownSeconds);
        Assert.True(def.ResolveEffects(3, false).LavaDamageImmune);
        Assert.True(def.ResolveEffects(0, true).ColdDebuffImmune);
        Assert.True(def.ResolveEffects(3, true).LavaDamageImmune);
        Assert.True(def.ResolveEffects(3, true).ColdDebuffImmune);
    }

    [Fact]
    public void BellBind_LevelAndWhiteEffects()
    {
        var def = Def("Bell Bind");
        Assert.Equal(2.0, def.ResolveEffects(2, false).DamageMultiplier, 4);
        Assert.Equal(3.0, def.ResolveEffects(3, false).DamageMultiplier, 4);
        Assert.True(def.ResolveEffects(0, true).HealUninterruptible);
        Assert.Equal(3.0, def.ResolveEffects(3, true).DamageMultiplier, 4);
    }

    [Fact]
    public void PoisonPouch_LevelAndWhiteEffects()
    {
        var def = Def("Poison Pouch");
        Assert.Equal(2.0, def.ResolveEffects(2, false).DamageMultiplier, 4);
        Assert.Equal(3.0, def.ResolveEffects(3, false).DamageMultiplier, 4);
        Assert.True(def.ResolveEffects(0, true).PoisonStacking);
        Assert.True(def.ResolveEffects(3, true).PoisonStacking);
    }

    [Fact]
    public void Merge_DoesNotLoseLevelEffectsWhenWhite()
    {
        var def = Def("Bell Bind");
        var merged = def.ResolveEffects(3, true);
        Assert.Equal(3.0, merged.DamageMultiplier, 4);
        Assert.True(merged.HealUninterruptible);
    }

    [Fact]
    public void Longneedle_LevelAndWhiteEffects()
    {
        var def = Def("Longneedle");
        var lv2 = def.ResolveEffects(2, false);
        Assert.Equal(1.40, lv2.NailLengthMultiplier, 4);
        Assert.Equal(1.15, lv2.NailWidthMultiplier, 4);
        Assert.Equal(0.09, lv2.WitchNailLengthBonus, 4);
        Assert.Equal(0.43, lv2.WitchNailWidthBonus, 4);
        var lv3 = def.ResolveEffects(3, false);
        Assert.Equal(1.60, lv3.NailLengthMultiplier, 4);
        Assert.Equal(1.225, lv3.NailWidthMultiplier, 4);
        Assert.Equal(0.135, lv3.WitchNailLengthBonus, 4);
        Assert.Equal(0.695, lv3.WitchNailWidthBonus, 4);
        Assert.Equal(1.20, def.ResolveEffects(0, true).NailWhiteLengthMultiplier, 4);
    }

    [Fact]
    public void WispLantern_LevelAndWhiteEffects()
    {
        var def = Def("Wisp Lantern");
        Assert.Equal(2f, def.ResolveEffects(2, false).WispSpawnIntervalSeconds, 4);
        Assert.Equal(1f, def.ResolveEffects(3, false).WispSpawnIntervalSeconds, 4);
        Assert.True(def.ResolveEffects(0, true).WispNoSilkCost);
        Assert.True(def.ResolveEffects(3, true).WispNoSilkCost);
        Assert.Equal(1f, def.ResolveEffects(3, true).WispSpawnIntervalSeconds, 4);
    }

    [Fact]
    public void FleaCharm_LevelAndWhiteEffects()
    {
        var def = Def("Flea Charm");
        Assert.Equal(2, def.ResolveEffects(2, false).SilkSkillCost);
        Assert.Equal(1, def.ResolveEffects(3, false).SilkSkillCost);
        Assert.True(def.ResolveEffects(0, true).SilkSkillCostNoHealthGate);
        Assert.True(def.ResolveEffects(3, true).SilkSkillCostNoHealthGate);
        Assert.Equal(1, def.ResolveEffects(3, true).SilkSkillCost);
    }

    [Fact]
    public void PinstressTool_LevelAndWhiteEffects()
    {
        var def = Def("Pinstress Tool");
        Assert.Equal(0.4, def.ResolveEffects(2, false).NailChargeTimeFactor, 4);
        Assert.Equal(0.2, def.ResolveEffects(3, false).NailChargeTimeFactor, 4);
        Assert.Equal(3.0, def.ResolveEffects(0, true).ChargeSilkMultiplier, 4);
        Assert.Equal(0.2, def.ResolveEffects(3, true).NailChargeTimeFactor, 4);
    }

    [Fact]
    public void Compass_LevelAndWhiteEffects()
    {
        var def = Def("Compass");
        Assert.Equal(1.0, def.ResolveEffects(2, false).CritMultiplierBonus, 4);
        Assert.Equal(2.0, def.ResolveEffects(3, false).CritMultiplierBonus, 4);
        Assert.True(def.ResolveEffects(0, true).CrossColorSlots);
        Assert.True(def.ResolveEffects(3, true).CrossColorSlots);
        Assert.Equal(2.0, def.ResolveEffects(3, true).CritMultiplierBonus, 4);
    }

    [Fact]
    public void QuickSling_LevelAndWhiteEffects()
    {
        var def = Def("Quick Sling");
        Assert.Equal(3, def.ResolveEffects(2, false).QuickSlingThrowCount);
        Assert.Equal(4, def.ResolveEffects(3, false).QuickSlingThrowCount);
        Assert.Equal(3.0, def.ResolveEffects(2, false).QuickSlingDurationMultiplier, 4);
        Assert.Equal(4.0, def.ResolveEffects(3, false).QuickSlingDurationMultiplier, 4);
        Assert.True(def.ResolveEffects(0, true).QuickSlingWhiteSlotModifier);
        Assert.Equal(2.0, def.ResolveEffects(0, true).QuickSlingDurationMultiplier, 4);
        Assert.Equal(2, def.ResolveEffects(0, true).QuickSlingSyringeBlueHealth);
        Assert.Equal(3, def.ResolveEffects(2, true).QuickSlingSyringeBlueHealth);
        Assert.Equal(4, def.ResolveEffects(3, true).QuickSlingThrowCount);
        Assert.True(def.ResolveEffects(3, true).QuickSlingWhiteSlotModifier);
        Assert.Equal(4.0, def.ResolveEffects(3, true).QuickSlingDurationMultiplier, 4);
        Assert.Equal(4, def.ResolveEffects(3, true).QuickSlingSyringeBlueHealth);
    }

    [Fact]
    public void MaggotCharm_LevelAndWhiteEffects()
    {
        var def = Def("Maggot Charm");
        Assert.True(def.ResolveEffects(2, false).MaggotRepairOnHeal);
        Assert.True(def.ResolveEffects(3, false).MaggotImmune);
        Assert.True(def.ResolveEffects(0, true).MaggotRepairOnKill);
        Assert.True(def.ResolveEffects(3, true).MaggotImmune);
        Assert.True(def.ResolveEffects(3, true).MaggotRepairOnKill);
    }

    [Fact]
    public void ThiefClaw_LevelAndWhiteEffects()
    {
        var def = Def("Thief Claw");
        Assert.Equal(2.0, def.ResolveEffects(2, false).ClawlineDamageMultiplier, 4);
        Assert.Equal(4.0, def.ResolveEffects(3, false).ClawlineDamageMultiplier, 4);
        Assert.True(def.ResolveEffects(0, true).ClawlineNoSilkCost);
        Assert.Equal(4.0, def.ResolveEffects(3, true).ClawlineDamageMultiplier, 4);
        Assert.True(def.ResolveEffects(3, true).ClawlineNoSilkCost);
    }

    [Fact]
    public void ZapImbuement_LevelAndWhiteEffects()
    {
        var def = Def("Zap Imbuement");
        Assert.Equal(0.25, def.ResolveEffects(2, false).SilkSkillDamageBonus, 4);
        Assert.Equal(0.50, def.ResolveEffects(3, false).SilkSkillDamageBonus, 4);
        Assert.True(def.ResolveEffects(0, true).SilkSkillDamageWhiteBonus);
        Assert.Equal(0.50, def.ResolveEffects(3, true).SilkSkillDamageBonus, 4);
        Assert.True(def.ResolveEffects(3, true).SilkSkillDamageWhiteBonus);
    }

    [Fact]
    public void Multibind_LevelAndWhiteEffects()
    {
        var def = Def("Multibind");
        var lv2 = def.ResolveEffects(2, false);
        Assert.Equal(3, lv2.MultibindSegmentCount);
        Assert.Equal(0.6f, lv2.MultibindSegmentSeconds, 4);
        Assert.Equal(2, lv2.MultibindHealPerSegment);
        Assert.Equal(6, lv2.MultibindBeastWitchHealCap);
        var lv3 = def.ResolveEffects(3, false);
        Assert.Equal(4, lv3.MultibindSegmentCount);
        Assert.Equal(0.5f, lv3.MultibindSegmentSeconds, 4);
        Assert.Equal(2, lv3.MultibindHealPerSegment);
        Assert.Equal(8, lv3.MultibindBeastWitchHealCap);
        Assert.Equal(3, def.ResolveEffects(0, true).MultibindWhiteHealPerSegment);
        Assert.Equal(3, def.ResolveEffects(3, true).MultibindWhiteHealPerSegment);
    }

    [Fact]
    public void WhiteRing_LevelAndWhiteEffects()
    {
        var def = Def("White Ring");
        Assert.Equal(2, def.ResolveEffects(2, false).SilkRegenCapBonus);
        Assert.Equal(1.70, def.ResolveEffects(2, false).SilkRegenSpeedFactor, 4);
        Assert.Equal(3, def.ResolveEffects(3, false).SilkRegenCapBonus);
        Assert.Equal(2.05, def.ResolveEffects(3, false).SilkRegenSpeedFactor, 4);
        Assert.True(def.ResolveEffects(0, true).SilkRegenNoResetOnChange);
    }

    [Fact]
    public void BrollySpike_LevelAndWhiteEffects()
    {
        var def = Def("Brolly Spike");
        Assert.Equal(2.0, def.ResolveEffects(2, false).DamageMultiplier, 4);
        Assert.Equal(3.0, def.ResolveEffects(3, false).DamageMultiplier, 4);
        Assert.True(def.ResolveEffects(0, true).BrollyWhiteSilk);
    }

    [Fact]
    public void Quickbind_LevelAndWhiteEffects()
    {
        var def = Def("Quickbind");
        Assert.Equal(0.2, def.ResolveEffects(2, false).QuickBindDurationFactor, 4);
        Assert.Equal(0.1, def.ResolveEffects(3, false).QuickBindDurationFactor, 4);
        Assert.True(def.ResolveEffects(0, true).QuickBindWhiteExtra);
    }

    [Fact]
    public void SpoolExtender_LevelAndWhiteEffects()
    {
        var def = Def("Spool Extender");
        Assert.Equal(6, def.ResolveEffects(2, false).SilkCapBonus);
        Assert.Equal(9, def.ResolveEffects(3, false).SilkCapBonus);
        Assert.True(def.ResolveEffects(0, true).SilkCapWhiteDouble);
    }

    [Fact]
    public void DazzleBind_LevelAndWhiteEffects()
    {
        var def = Def("Dazzle Bind");
        Assert.Equal(2.0, def.ResolveEffects(2, false).DamageMultiplier, 4);
        Assert.Equal(3.0, def.ResolveEffects(3, false).DamageMultiplier, 4);
        Assert.True(def.ResolveEffects(0, true).DazzleWhiteOnHit);
    }

    [Fact]
    public void DazzleBindUpgraded_LevelAndWhiteEffects()
    {
        var def = Def("Dazzle Bind Upgraded");
        Assert.Equal(2.0, def.ResolveEffects(2, false).DamageMultiplier, 4);
        Assert.Equal(3.0, def.ResolveEffects(3, false).DamageMultiplier, 4);
        Assert.True(def.ResolveEffects(0, true).DazzleWhiteOnHit);
    }

    [Fact]
    public void RevengeCrystal_LevelAndWhiteEffects()
    {
        var def = Def("Revenge Crystal");
        Assert.Equal(2, def.ResolveEffects(2, false).RevengeCrystalCount);
        Assert.Equal(3, def.ResolveEffects(3, false).RevengeCrystalCount);
        Assert.True(def.ResolveEffects(0, true).RevengeWhiteOnHeal);
    }

    [Fact]
    public void ReserveBind_LevelAndWhiteEffects()
    {
        var def = Def("Reserve Bind");
        Assert.Equal(2, def.ResolveEffects(2, false).ReserveFreeBindCharges);
        Assert.Equal(3, def.ResolveEffects(3, false).ReserveFreeBindCharges);
        Assert.True(def.ResolveEffects(0, true).ReserveWhiteKillRepair);
    }

    [Fact]
    public void BoneNecklace_LevelAndWhiteEffects()
    {
        var def = Def("Bone Necklace");
        Assert.Equal(2.0, def.ResolveEffects(2, false).ShardValueMultiplier, 4);
        Assert.Equal(4.0, def.ResolveEffects(3, false).ShardValueMultiplier, 4);
        Assert.True(def.ResolveEffects(0, true).ShardInstantPickup);
    }

    [Fact]
    public void RosaryMagnet_LevelAndWhiteEffects()
    {
        var def = Def("Rosary Magnet");
        Assert.Equal(2.0, def.ResolveEffects(2, false).GeoValueMultiplier, 4);
        Assert.Equal(4.0, def.ResolveEffects(3, false).GeoValueMultiplier, 4);
        Assert.True(def.ResolveEffects(0, true).RosaryMagnetWhiteShards);
    }

    [Fact]
    public void WeightedAnklet_LevelAndWhiteEffects()
    {
        var def = Def("Weighted Anklet");
        var lv2 = def.ResolveEffects(2, false);
        Assert.Equal(0.52, lv2.FallSpeedBonusPercent, 4);
        Assert.Equal(0.25, lv2.KnockbackMultiplier, 4);
        Assert.Equal(1.6, lv2.InvulnMultiplier, 4);
        var lv3 = def.ResolveEffects(3, false);
        Assert.Equal(0.78, lv3.FallSpeedBonusPercent, 4);
        Assert.Equal(0.0, lv3.KnockbackMultiplier, 4);
        Assert.Equal(1.9, lv3.InvulnMultiplier, 4);
        Assert.True(def.ResolveEffects(0, true).TwoDamageToOne);
    }

    [Fact]
    public void BarbedWire_LevelAndWhiteEffects()
    {
        var def = Def("Barbed Wire");
        Assert.Equal(1.5, def.ResolveEffects(2, false).BarbedWireDamageDealtMultiplier, 4);
        Assert.Equal(3.0, def.ResolveEffects(2, false).BarbedWireDamageTakenMultiplier, 4);
        Assert.Equal(2.0, def.ResolveEffects(3, false).BarbedWireDamageDealtMultiplier, 4);
        Assert.Equal(5.0, def.ResolveEffects(3, false).BarbedWireDamageTakenMultiplier, 4);
        Assert.True(def.ResolveEffects(0, true).BarbedWireWhiteNoDamageTakenMultiplier);
        Assert.True(def.ResolveEffects(3, true).BarbedWireWhiteNoDamageTakenMultiplier);
        Assert.Equal(2.0, def.ResolveEffects(3, true).BarbedWireDamageDealtMultiplier, 4);
    }

    [Fact]
    public void DeadMansPurse_LevelAndWhiteEffects()
    {
        var def = Def("Dead Mans Purse");
        Assert.Equal(0.75, def.ResolveEffects(2, false).DeadPurseHoldPercent, 4);
        Assert.Equal(0.99, def.ResolveEffects(3, false).DeadPurseHoldPercent, 4);
        Assert.False(def.ResolveEffects(2, false).DeadPurseMinOneCocoon);
        Assert.True(def.ResolveEffects(3, false).DeadPurseMinOneCocoon);
        Assert.True(def.ResolveEffects(0, true).DeadPurseWhiteAutoRepair);
        Assert.True(def.ResolveEffects(3, true).DeadPurseMinOneCocoon);
        Assert.Equal(0.99, def.ResolveEffects(3, true).DeadPurseHoldPercent, 4);
    }

    [Fact]
    public void ShellSatchel_LevelAndWhiteEffects()
    {
        var def = Def("Shell Satchel");
        Assert.Equal(8, def.ResolveEffects(2, false).ShellSatchelCogworkFlierCap);
        Assert.Equal(12, def.ResolveEffects(3, false).ShellSatchelCogworkFlierCap);
        Assert.True(def.ResolveEffects(0, true).ShellSatchelWhiteFixedShardCost);
        Assert.True(def.ResolveEffects(3, true).ShellSatchelWhiteFixedShardCost);
        Assert.Equal(12, def.ResolveEffects(3, true).ShellSatchelCogworkFlierCap);
    }

    [Fact]
    public void MagnetiteDice_LevelAndWhiteEffects()
    {
        var def = Def("Magnetite Dice");
        var lv2 = def.ResolveEffects(2, false);
        Assert.Equal(4, lv2.LuckyDiceBlockPerHit);
        Assert.Equal(0.04, lv2.LuckyDiceCritChance, 4);
        Assert.Equal(0.02, lv2.LuckyDiceWandererCritBonus, 4);
        Assert.Equal(0.5, lv2.LuckyDiceMagnetDelayFactor, 4);
        Assert.False(lv2.LuckyDiceMagnetInstant);
        var lv3 = def.ResolveEffects(3, false);
        Assert.Equal(8, lv3.LuckyDiceBlockPerHit);
        Assert.Equal(0.08, lv3.LuckyDiceCritChance, 4);
        Assert.Equal(0.0, lv3.LuckyDiceMagnetDelayFactor, 4);
        Assert.True(lv3.LuckyDiceMagnetInstant);
        Assert.True(def.ResolveEffects(0, true).LuckyDiceWhiteNoReset);
        Assert.True(def.ResolveEffects(3, true).LuckyDiceMagnetInstant);
        Assert.Equal(8, def.ResolveEffects(3, true).LuckyDiceBlockPerHit);
    }

    [Fact]
    public void Scuttlebrace_LevelAndWhiteEffects()
    {
        var def = Def("Scuttlebrace");
        Assert.Equal(0.2f, def.ResolveEffects(2, false).ScuttleInvulnSeconds, 4);
        Assert.Equal(0.5f, def.ResolveEffects(3, false).ScuttleInvulnSeconds, 4);
        Assert.True(def.ResolveEffects(0, true).ScuttleWhiteMoveWhileBind);
        Assert.True(def.ResolveEffects(3, true).ScuttleWhiteMoveWhileBind);
        Assert.Equal(0.5f, def.ResolveEffects(3, true).ScuttleInvulnSeconds, 4);
    }

    [Fact]
    public void Wallcling_LevelAndWhiteEffects()
    {
        var def = Def("Wallcling");
        Assert.Equal(0.2f, def.ResolveEffects(2, false).WallclingInvulnSeconds, 4);
        Assert.Equal(0.5f, def.ResolveEffects(3, false).WallclingInvulnSeconds, 4);
        Assert.True(def.ResolveEffects(0, true).WallclingWhiteAngleThrow);
        Assert.True(def.ResolveEffects(3, true).WallclingWhiteAngleThrow);
        Assert.Equal(0.5f, def.ResolveEffects(3, true).WallclingInvulnSeconds, 4);
    }

    [Fact]
    public void MusicianCharm_LevelAndWhiteEffects()
    {
        var def = Def("Musician Charm");
        Assert.Equal(1.5, def.ResolveEffects(2, false).MusicianRangeMultiplier, 4);
        Assert.Equal(2.0, def.ResolveEffects(2, false).MusicianSongTimeMultiplier, 4);
        Assert.Equal(2.0, def.ResolveEffects(3, false).MusicianRangeMultiplier, 4);
        Assert.Equal(4.0, def.ResolveEffects(3, false).MusicianSongTimeMultiplier, 4);
        Assert.True(def.ResolveEffects(0, true).MusicianWhiteNoSilkCost);
        Assert.Equal(4.0, def.ResolveEffects(3, true).MusicianSongTimeMultiplier, 4);
    }

    [Fact]
    public void Sprintmaster_LevelAndWhiteEffects()
    {
        var def = Def("Sprintmaster");
        Assert.Equal(2.0, def.ResolveEffects(2, false).SprintmasterSpeedMultiplier, 4);
        Assert.Equal(1.54, def.ResolveEffects(2, false).SprintmasterScuttleSpeedMultiplier, 4);
        Assert.Equal(2.5, def.ResolveEffects(3, false).SprintmasterSpeedMultiplier, 4);
        Assert.Equal(1.81, def.ResolveEffects(3, false).SprintmasterScuttleSpeedMultiplier, 4);
        Assert.True(def.ResolveEffects(0, true).SprintmasterWhiteNoSilkCost);
        Assert.True(def.ResolveEffects(3, true).SprintmasterWhiteNoSilkCost);
        Assert.Equal(2.5, def.ResolveEffects(3, true).SprintmasterSpeedMultiplier, 4);
    }

    [Fact]
    public void ThiefCharm_LevelAndWhiteEffects()
    {
        var def = Def("Thief Charm");
        var lv2 = def.ResolveEffects(2, false);
        Assert.Equal(0.8, lv2.ThiefSmallGeoIncrease, 4);
        Assert.Equal(0.6, lv2.ThiefMedGeoIncrease, 4);
        Assert.Equal(0.4, lv2.ThiefLargeGeoIncrease, 4);
        var lv3 = def.ResolveEffects(3, false);
        Assert.Equal(1.6, lv3.ThiefSmallGeoIncrease, 4);
        Assert.Equal(1.2, lv3.ThiefMedGeoIncrease, 4);
        Assert.Equal(0.8, lv3.ThiefLargeGeoIncrease, 4);
        Assert.True(def.ResolveEffects(0, true).ThiefWhiteNoLoss);
        Assert.True(def.ResolveEffects(3, true).ThiefWhiteNoLoss);
        Assert.Equal(1.6, def.ResolveEffects(3, true).ThiefSmallGeoIncrease, 4);
    }
}
