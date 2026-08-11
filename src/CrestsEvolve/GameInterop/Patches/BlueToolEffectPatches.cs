using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Logging;
using CrestsEvolve.Features.Tools;
using GlobalEnums;
using GlobalSettings;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.FsmUtil;
using UnityEngine;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 蓝黄工具前 5 个蓝工具的等级 2/3 与白槽特殊功能接线：
/// 德鲁伊之眼/双瞳（绿丝球）、熔岩钟（火免/冷却/寒冷免疫）、
/// 护佑钟（护盾伤害倍率/治疗不可打断）、花芯囊（中毒伤害倍率/叠加）。
/// 薄补丁：等级与效果数据在 Features/Tools 各工具文件；白槽门控走 WhiteToolSystem。
/// 反编译证据见 工具/反编译-2026-08-11_工具升级系统/。
/// </summary>
public static class BlueToolEffectPatches
{
    public static Func<string, int>? GetLevel;
    public static Func<string, bool>? IsEquippedInWhiteSlot;

    private static ManualLogSource? _log;
    private static bool _warned;
    private static FieldInfo? _moss1Hits;
    private static FieldInfo? _moss2Hits;
    private static FieldInfo? _lavaCooldown;
    private static FieldInfo? _taggedDamage;
    private static FieldInfo? _wispCooldownField;
    private static FieldInfo? _minMaxStartField;
    private static FieldInfo? _minMaxEndField;
    private static FieldInfo? _queuedAutoThrowTool;
    private static FieldInfo? _willThrowTool;
    private static MethodInfo? _resetMaggotCharm;
    private static FieldInfo? _heroCState;
    private static FieldInfo? _whipLashing;
    private static FieldInfo? _luckyDiceShieldedHits;
    private static object? _zeroMinMaxFloat;
    private static object? _invulnSource;
    private static float _invulnEndTime;
    private static bool _invulnCoroutineRunning;
    private static bool _lastWallClinging;
    private static double _pendingPoisonMultiplier = 1.0;
    private static double _pendingSilkMultiplier = 1.0;
    private static int _quickSlingRemaining;
    private static readonly ConditionalWeakTable<HeroWispLantern, WispCooldownCache> _wispCooldownCache = new();
    private static readonly ConditionalWeakTable<NailAttackBase, SlashScaleCache> _slashScales = new();

    public static bool IsDiceCritWindow { get; private set; }

    private sealed class WispCooldownCache
    {
        public float Min;
        public float Max;
    }

    private sealed class SlashScaleCache
    {
        public Vector3 Original;
    }

    private sealed class InvulnerabilityRunner : MonoBehaviour
    {
    }

    public static void Configure(ManualLogSource log)
    {
        _log = log;
        _moss1Hits = AccessTools.Field(typeof(HeroController), "mossCreep1Hits");
        _moss2Hits = AccessTools.Field(typeof(HeroController), "mossCreep2Hits");
        _lavaCooldown = AccessTools.Field(typeof(HeroController), "lavaBellCooldownTimeLeft");
        _taggedDamage = AccessTools.Field(typeof(TagDamageTaker), "taggedDamage");
        _wispCooldownField = AccessTools.Field(typeof(HeroWispLantern), "wispSpawnCooldown");
        var minMaxType = Type.GetType("TeamCherry.SharedUtils.MinMaxFloat, TeamCherry.SharedUtils");
        if (minMaxType != null)
        {
            _minMaxStartField = AccessTools.Field(minMaxType, "Start");
            _minMaxEndField = AccessTools.Field(minMaxType, "End");
            try
            {
                _zeroMinMaxFloat = Activator.CreateInstance(minMaxType);
                if (_zeroMinMaxFloat != null && _minMaxStartField != null && _minMaxEndField != null)
                {
                    _minMaxStartField.SetValue(_zeroMinMaxFloat, 0f);
                    _minMaxEndField.SetValue(_zeroMinMaxFloat, 0f);
                }
            }
            catch (Exception ex)
            {
                _log.LogWarning($"[BlueToolEffects] MinMaxFloat zero instance creation failed: {ex.Message}");
            }
        }
        _queuedAutoThrowTool = AccessTools.Field(typeof(HeroController), "queuedAutoThrowTool");
        _willThrowTool = AccessTools.Field(typeof(HeroController), "willThrowTool");
        _resetMaggotCharm = AccessTools.Method(typeof(HeroController), "ResetMaggotCharm");
        _heroCState = AccessTools.Field(typeof(HeroController), "cState");
        _whipLashing = _heroCState == null ? null : AccessTools.Field(_heroCState.FieldType, "whipLashing");
        _luckyDiceShieldedHits = AccessTools.Field(typeof(HeroController), "luckyDiceShieldedHits");
        _lastWallClinging = false;
        _invulnEndTime = 0f;
        _invulnCoroutineRunning = false;
    }

    /// <summary>工具等级效果自带的伤害倍率（护佑钟/花芯囊 2/3 级），供 ToolUpgradePatches 与中毒管线复用。</summary>
    public static double GetDamageMultiplier(string toolName)
    {
        var fx = EffectsFor(toolName);
        return fx.DamageMultiplier;
    }

    public static bool ShouldApplyEffectDamagePrefix(bool hasRepresentingTool) => !hasRepresentingTool;

    public static bool IsShellSatchelWhiteFixedCostActive() =>
        ShouldApplyShellSatchelWhiteFixedCost(
            IsEquippedInWhiteSlot?.Invoke("Shell Satchel") == true,
            EffectsFor("Shell Satchel").ShellSatchelWhiteFixedShardCost);

    public static bool IsShellSatchelAbsoluteStorageActive(ToolItem tool) =>
        tool != null
        && ShouldApplyShellSatchelAbsoluteStorage(
            Gameplay.ShellSatchelTool.Status.IsEquipped,
            GetLevel?.Invoke("Shell Satchel") ?? 0,
            tool.name);

    public static bool IsCogworkStorageTool(string toolName) =>
        string.Equals(toolName, "Cogwork Flier", StringComparison.Ordinal)
        || string.Equals(toolName, "Cogfly", StringComparison.Ordinal);

    public static bool ShouldApplyShellSatchelWhiteFixedCost(bool inWhiteSlot, bool effectEnabled) =>
        inWhiteSlot && effectEnabled;

    public static bool ShouldApplyShellSatchelAbsoluteStorage(
        bool shellSatchelEquipped,
        int level,
        string toolName) =>
        shellSatchelEquipped && level >= 2 && IsCogworkStorageTool(toolName);

    public static bool ShouldForceDiceLucky(bool diceEquipped, int level, bool inCritWindow) =>
        diceEquipped && level >= 2 && inCritWindow;

    public static void LongneedleSlashPrefix(NailAttackBase __instance)
    {
        if (!Gameplay.LongNeedleTool.IsEquipped) return;
        var fx = EffectsFor("Longneedle");
        if (fx.NailLengthMultiplier <= 1.0 && fx.NailWidthMultiplier <= 1.0 && fx.NailWhiteLengthMultiplier <= 1.0) return;
        _slashScales.Remove(__instance);
        _slashScales.Add(__instance, new SlashScaleCache { Original = __instance.transform.localScale });
    }

    public static void LongneedleSlashPostfix(NailAttackBase __instance)
    {
        if (!Gameplay.LongNeedleTool.IsEquipped) return;
        var fx = EffectsFor("Longneedle");
        if (fx.NailLengthMultiplier <= 1.0 && fx.NailWidthMultiplier <= 1.0 && fx.NailWhiteLengthMultiplier <= 1.0) return;
        if (!_slashScales.TryGetValue(__instance, out var cache)) return;
        _slashScales.Remove(__instance);
        var length = fx.NailLengthMultiplier;
        var width = fx.NailWidthMultiplier;
        if (IsWitchCrest())
        {
            length += fx.WitchNailLengthBonus;
            width += fx.WitchNailWidthBonus;
        }
        length *= fx.NailWhiteLengthMultiplier;
        __instance.transform.localScale = new Vector3(
            cache.Original.x * (float)length,
            cache.Original.y * (float)width,
            cache.Original.z);
    }

    public static void WispLanternEquipsChangedPostfix(HeroWispLantern __instance)
    {
        var fx = EffectsFor("Wisp Lantern");
        if (!Gameplay.WispLanternTool.Status.IsEquipped || fx.WispSpawnIntervalSeconds <= 0f)
        {
            RestoreWispCooldown(__instance);
            return;
        }
        SetWispCooldown(__instance, fx.WispSpawnIntervalSeconds);
    }

    public static bool TakeSilkWispPrefix(int amount, SilkSpool.SilkTakeSource source)
    {
        // 白槽灵火提灯：召唤 Wisp 不消耗丝线。
        return source != SilkSpool.SilkTakeSource.Wisp || !EffectsFor("Wisp Lantern").WispNoSilkCost;
    }

    public static void SilkSkillCostPostfix(PlayerData __instance, ref int __result)
    {
        if (!Gameplay.FleaCharmTool.IsEquippedHud) return;
        var fx = EffectsFor("Flea Charm");
        if (fx.SilkSkillCost <= 0) return;
        if (fx.SilkSkillCostNoHealthGate || __instance.health >= __instance.CurrentMaxHealth)
        {
            __result = fx.SilkSkillCost;
        }
    }

    public static void NailChargeTimePostfix(HeroController __instance, ref float __result) =>
        ApplyNailChargeFactor(__instance, ref __result, __instance.NAIL_CHARGE_TIME);

    public static void NailChargeBeginTimePostfix(HeroController __instance, ref float __result) =>
        ApplyNailChargeFactor(__instance, ref __result, __instance.NAIL_CHARGE_BEGIN_TIME);

    public static void SilkGainPrefix(HeroController __instance, HitInstance hitInstance)
    {
        if (!ToolItemManager.IsToolEquipped("Pinstress Tool")) return;
        var fx = EffectsFor("Pinstress Tool");
        if (fx.ChargeSilkMultiplier > 1.0 && hitInstance.AttackType == AttackTypes.Heavy)
        {
            _pendingSilkMultiplier = fx.ChargeSilkMultiplier;
        }
    }

    public static void AddSilkPrefix(ref int amount)
    {
        if (_pendingSilkMultiplier <= 1.0) return;
        amount = (int)Math.Round(amount * _pendingSilkMultiplier);
        _pendingSilkMultiplier = 1.0;
    }

    public static void WandererCritMultiplierPostfix(ref float __result)
    {
        if (!Gameplay.CompassTool.Status.IsEquipped) return;
        var fx = EffectsFor("Compass");
        if (fx.CritMultiplierBonus > 0.0)
        {
            __result += (float)fx.CritMultiplierBonus;
        }
    }

    public static void ZapDamageMultPostfix(ref float __result)
    {
        if (!Gameplay.ZapImbuementTool.Status.IsEquipped) return;
        var fx = EffectsFor("Zap Imbuement");
        var bonus = fx.SilkSkillDamageBonus;
        if (fx.SilkSkillDamageWhiteBonus)
        {
            bonus += 0.25;
        }
        if (bonus > 0.0)
        {
            __result += (float)bonus;
        }
    }

    public static void SilkRegenMaxPostfix(PlayerData __instance, ref int __result)
    {
        if (!Gameplay.WhiteRingTool.Status.IsEquipped) return;
        var fx = EffectsFor("White Ring");
        var target = fx.SilkRegenCapBonus > 0 ? fx.SilkRegenCapBonus : 1;
        __result += target - 1;
    }

    public static void WhiteRingSpeedMultiplierPostfix(ref float __result)
    {
        if (!Gameplay.WhiteRingTool.Status.IsEquipped) return;
        var fx = EffectsFor("White Ring");
        var speed = fx.SilkRegenSpeedFactor > 0.0 ? fx.SilkRegenSpeedFactor : 1.35;
        __result *= (float)(1.35 / speed);
    }

    public static bool SilkSpoolSetRegenPrefix(SilkSpool __instance, int amount, bool isUpgraded)
    {
        if (amount != 0) return true;
        if (IsEquippedInWhiteSlot?.Invoke("White Ring") != true) return true;
        return !EffectsFor("White Ring").SilkRegenNoResetOnChange;
    }

    public static void SilkMaxPostfix(PlayerData __instance, ref int __result)
    {
        if (!Gameplay.SpoolExtenderTool.Status.IsEquipped) return;
        var fx = EffectsFor("Spool Extender");
        var bonus = fx.SilkCapBonus > 0 ? fx.SilkCapBonus : 3;
        if (fx.SilkCapWhiteDouble)
        {
            bonus *= 2;
        }
        __result = __instance.CurrentSilkMaxBasic + bonus;
    }

    public static void BrollyHitPrefix(ref HitInstance hitInstance)
    {
        if (!IsBrollyHit(hitInstance) || !Gameplay.BrollySpikeTool.Status.IsEquipped) return;
        if (!ShouldApplyEffectDamagePrefix(hitInstance.RepresentingTool != null)) return;
        var fx = EffectsFor("Brolly Spike");
        if (fx.DamageMultiplier <= 1.0) return;
        hitInstance.DamageDealt = (int)Math.Round(hitInstance.DamageDealt * fx.DamageMultiplier);
    }

    public static void BrollyHitPostfix(HitInstance hitInstance)
    {
        if (!IsBrollyHit(hitInstance)) return;
        if (IsEquippedInWhiteSlot?.Invoke("Brolly Spike") != true) return;
        if (!EffectsFor("Brolly Spike").BrollyWhiteSilk) return;
        var hero = HeroController.instance;
        if (hero != null)
        {
            hero.AddSilk(1, false, SilkSpool.SilkAddSource.Normal);
        }
    }

    public static void DazzleHitPrefix(ref HitInstance hitInstance)
    {
        if (!IsDazzleHit(hitInstance)) return;
        var def = FindDazzleDefinition();
        if (def == null) return;
        if (!ShouldApplyEffectDamagePrefix(hitInstance.RepresentingTool != null)) return;
        var fx = EffectsFor(def.Name);
        if (fx.DamageMultiplier <= 1.0) return;
        hitInstance.DamageDealt = (int)Math.Round(hitInstance.DamageDealt * fx.DamageMultiplier);
    }

    public static void DazzleWhiteTakeDamagePostfix(HeroController __instance)
    {
        if (__instance == null) return;
        var def = FindDazzleDefinition();
        if (def == null) return;
        if (IsEquippedInWhiteSlot?.Invoke(def.Name) != true) return;
        if (!EffectsFor(def.Name).DazzleWhiteOnHit) return;
        try
        {
            var bindFsm = __instance.spellControl != null
                ? __instance.spellControl
                : __instance.GetComponents<PlayMakerFSM>()
                    .FirstOrDefault(f => f != null && (f.FsmName == "Bind" || f.FsmName == "Spell Control"));
            var flash = ReadDazzleFlashPrefab(bindFsm, isUpgraded: def.Name == "Dazzle Bind Upgraded");
            if (flash == null) return;
            var position = __instance.transform.position + new Vector3(0f, 0f, -0.21f);
            UnityEngine.Object.Instantiate(flash, position, Quaternion.identity);
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    public static void ShardsAddPrefix(PlayerData __instance, ref int amount)
    {
        if (amount <= 0 || !ToolItemManager.IsToolEquipped("Bone Necklace")) return;
        var fx = EffectsFor("Bone Necklace");
        if (fx.ShardValueMultiplier <= 1.0) return;
        amount = (int)Math.Round(amount * fx.ShardValueMultiplier);
    }

    public static void ShardInstantPickupPrefix(HealthManager __instance, ref int shellShardCount)
    {
        if (shellShardCount <= 0) return;
        if (IsEquippedInWhiteSlot?.Invoke("Bone Necklace") != true) return;
        if (!EffectsFor("Bone Necklace").ShardInstantPickup) return;
        var playerData = PlayerData.instance;
        if (playerData == null) return;
        playerData.AddShards(shellShardCount);
        shellShardCount = 0;
    }

    public static void GeoAddPrefix(HeroController __instance, ref int amount)
    {
        if (amount <= 0 || !ToolItemManager.IsToolEquipped("Rosary Magnet")) return;
        var fx = EffectsFor("Rosary Magnet");
        if (fx.GeoValueMultiplier <= 1.0) return;
        amount = (int)Math.Round(amount * fx.GeoValueMultiplier);
    }

    public static void MaxFallVelocityPostfix(HeroController __instance, ref float __result)
    {
        if (!Gameplay.WeightedAnkletTool.Status.IsEquipped) return;
        var fx = EffectsFor("Weighted Anklet");
        if (fx.FallSpeedBonusPercent <= 0.0) return;
        __result = __instance.MAX_FALL_VELOCITY * (float)(1.0 + fx.FallSpeedBonusPercent);
    }

    public static void WeightedKnockbackMultPostfix(ref float __result)
    {
        if (!Gameplay.WeightedAnkletTool.Status.IsEquipped) return;
        var level = GetLevel?.Invoke("Weighted Anklet") ?? 0;
        if (level < 2) return;
        __result = (float)EffectsFor("Weighted Anklet").KnockbackMultiplier;
    }

    public static void WeightedInvulnMultPostfix(ref float __result)
    {
        if (!Gameplay.WeightedAnkletTool.Status.IsEquipped) return;
        var level = GetLevel?.Invoke("Weighted Anklet") ?? 0;
        if (level < 2) return;
        __result = (float)EffectsFor("Weighted Anklet").InvulnMultiplier;
    }

    public static void BarbedWireDealtMultPostfix(ref float __result)
    {
        if (!Gameplay.BarbedWireTool.Status.IsEquipped) return;
        var level = GetLevel?.Invoke("Barbed Wire") ?? 0;
        if (level < 2) return;
        __result = (float)EffectsFor("Barbed Wire").BarbedWireDamageDealtMultiplier;
    }

    public static void BarbedWireTakenMultPostfix(ref float __result)
    {
        if (!Gameplay.BarbedWireTool.Status.IsEquipped) return;
        if (IsEquippedInWhiteSlot?.Invoke("Barbed Wire") == true
            && EffectsFor("Barbed Wire").BarbedWireWhiteNoDamageTakenMultiplier)
        {
            // 白槽：受到伤害不翻倍（覆盖等级 2/3 的受击惩罚）。
            __result = 1f;
            return;
        }
        var level = GetLevel?.Invoke("Barbed Wire") ?? 0;
        if (level < 2) return;
        __result = (float)EffectsFor("Barbed Wire").BarbedWireDamageTakenMultiplier;
    }

    public static void DeadPurseHoldPercentPostfix(ref float __result)
    {
        if (!Gameplay.DeadPurseTool.Status.IsEquipped) return;
        var level = GetLevel?.Invoke("Dead Mans Purse") ?? 0;
        if (level < 2) return;
        __result = (float)EffectsFor("Dead Mans Purse").DeadPurseHoldPercent;
    }

    public static void CocoonBrokenMinOneCocoonPrefix(HeroController __instance)
    {
        try
        {
            if (!Gameplay.DeadPurseTool.Status.IsEquipped) return;
            if ((GetLevel?.Invoke("Dead Mans Purse") ?? 0) < 3) return;
            if (!EffectsFor("Dead Mans Purse").DeadPurseMinOneCocoon) return;
            var playerData = __instance.playerData ?? PlayerData.instance;
            if (playerData == null || playerData.HeroCorpseMoneyPool != 0 || playerData.geo <= 0) return;
            // 等级3：茧内最少留 1 颗；在取回茧时从持有念珠扣 1 补入茧池，总额守恒。
            playerData.geo -= 1;
            playerData.HeroCorpseMoneyPool = 1;
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    public static void ShellSatchelStoragePostfix(ToolItem __instance, ref int __result)
    {
        if (__instance == null) return;
        if (!Gameplay.ShellSatchelTool.Status.IsEquipped) return;
        var level = GetLevel?.Invoke("Shell Satchel") ?? 0;
        if (level < 2) return;
        if (!IsCogworkStorageTool(__instance.name)) return;
        __result = level >= 3 ? 12 : 8;
    }

    public static void ToolReplenishCostPostfix(ref int __result)
    {
        if (IsEquippedInWhiteSlot?.Invoke("Shell Satchel") != true) return;
        if (!EffectsFor("Shell Satchel").ShellSatchelWhiteFixedShardCost) return;
        __result = 1;
    }

    public static void ReplenishUsageMultiplierPostfix(ref float __result)
    {
        if (IsEquippedInWhiteSlot?.Invoke("Shell Satchel") != true) return;
        if (!EffectsFor("Shell Satchel").ShellSatchelWhiteFixedShardCost) return;
        __result = 1f;
    }

    public static void LuckyDiceThresholdPostfix(int hits, ref int __result)
    {
        if (!Gameplay.LuckyDiceTool.Status.IsEquipped) return;
        var level = GetLevel?.Invoke("Magnetite Dice") ?? 0;
        if (level < 2) return;
        var perHit = level >= 3 ? 8 : 4;
        __result = Math.Min(hits * perHit, perHit * 5);
    }

    public static void LuckyDiceTakeDamagePrefix(HeroController __instance, ref int __state)
    {
        __state = _luckyDiceShieldedHits != null && __instance != null
            ? (int)(_luckyDiceShieldedHits.GetValue(__instance) ?? 0)
            : 0;
    }

    public static void LuckyDiceTakeDamagePostfix(
        HeroController __instance,
        HazardType hazardType,
        int __state)
    {
        if (__instance == null || __state <= 0 || hazardType != HazardType.ENEMY) return;
        if (IsEquippedInWhiteSlot?.Invoke("Magnetite Dice") != true) return;
        if (!EffectsFor("Magnetite Dice").LuckyDiceWhiteNoReset) return;
        if (_luckyDiceShieldedHits == null) return;
        try
        {
            // 白槽：成功格挡后不重置格挡率（ENEMY 命中且计数被清零时恢复原计数）。
            if ((int)(_luckyDiceShieldedHits.GetValue(__instance) ?? 0) == 0)
            {
                _luckyDiceShieldedHits.SetValue(__instance, __state);
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    public static void IsWandererLuckyDicePostfix(HeroController __instance, ref bool __result)
    {
        if (__result) return;
        if (__instance == null || __instance.cState.isMaggoted) return;
        if (!ShouldForceDiceLucky(
                Gameplay.LuckyDiceTool.Status.IsEquipped,
                GetLevel?.Invoke("Magnetite Dice") ?? 0,
                IsDiceCritWindow))
        {
            return;
        }
        // 磁石骰 L2/L3：佩戴任意纹章即可暴击（漫游者+9丝线的额外加成在 WandererCritChance 补丁中处理）。
        __result = true;
    }

    public static void DoDamagePrefix(GameObject target, bool isFirstHit)
    {
        if (!ShouldForceDiceLucky(
                Gameplay.LuckyDiceTool.Status.IsEquipped,
                GetLevel?.Invoke("Magnetite Dice") ?? 0,
                inCritWindow: true))
        {
            return;
        }
        IsDiceCritWindow = true;
    }

    public static void DoDamagePostfix(GameObject target, bool isFirstHit) => IsDiceCritWindow = false;

    public static void DoDamageFinalizer(GameObject target, bool isFirstHit, Exception __exception) =>
        IsDiceCritWindow = false;

    public static void WandererCritChanceDicePostfix(ref float __result)
    {
        if (!Gameplay.LuckyDiceTool.Status.IsEquipped) return;
        var level = GetLevel?.Invoke("Magnetite Dice") ?? 0;
        if (level < 2) return;
        var fx = EffectsFor("Magnetite Dice");
        var chance = fx.LuckyDiceCritChance;
        var hero = HeroController.instance;
        if (hero != null
            && Gameplay.WandererCrest.IsEquipped
            && hero.playerData != null
            && hero.playerData.silk >= 9)
        {
            chance += fx.LuckyDiceWandererCritBonus;
        }
        __result = (float)chance;
    }

    public static void GetLuckModifierDicePostfix(ref float __result)
    {
        if (!Gameplay.LuckyDiceTool.Status.IsEquipped) return;
        if ((GetLevel?.Invoke("Magnetite Dice") ?? 0) < 2) return;
        // 中和原版骰子 +0.1 幸运倍率，使 WandererCritChance 的 4/6/8/10% 精确生效。
        __result = 1f;
    }

    public static void ScuttleHeroDashPressedPrefix(HeroController __instance)
    {
        try
        {
            if (__instance == null) return;
            if (!Gameplay.ScuttleCharmTool.Status.IsEquipped) return;
            var fx = EffectsFor("Scuttlebrace");
            if (fx.ScuttleInvulnSeconds <= 0f) return;
            var handler = InputHandler.Instance;
            if (handler == null || handler.inputActions == null) return;
            var actions = handler.inputActions;
            if (!actions.Down.IsPressed || actions.Left.IsPressed || actions.Right.IsPressed) return;
            GrantInvincibility(__instance, fx.ScuttleInvulnSeconds);
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    public static void WallclingUpdatePostfix(HeroController __instance)
    {
        if (__instance == null || !Gameplay.WallClingTool.Status.IsEquipped) return;
        var clinging = __instance.cState.wallClinging;
        if (!clinging)
        {
            _lastWallClinging = false;
            return;
        }
        if (_lastWallClinging) return;
        _lastWallClinging = true;
        var fx = EffectsFor("Wallcling");
        if (fx.WallclingInvulnSeconds > 0f)
        {
            GrantInvincibility(__instance, fx.WallclingInvulnSeconds);
        }
    }

    public static void MusicianRangeMultPostfix(ref float __result)
    {
        if (!Gameplay.MusicianCharmTool.Status.IsEquipped) return;
        var level = GetLevel?.Invoke("Musician Charm") ?? 0;
        if (level < 2) return;
        __result = (float)EffectsFor("Musician Charm").MusicianRangeMultiplier;
    }

    public static void MusicianDrainTimeMultPostfix(ref float __result)
    {
        if (!Gameplay.MusicianCharmTool.Status.IsEquipped) return;
        var level = GetLevel?.Invoke("Musician Charm") ?? 0;
        if (level < 2) return;
        __result = (float)EffectsFor("Musician Charm").MusicianSongTimeMultiplier;
    }

    public static void SilkDrainDisabledPostfix(ref bool __result)
    {
        if (IsEquippedInWhiteSlot?.Invoke("Sprintmaster") != true) return;
        if (!EffectsFor("Sprintmaster").SprintmasterWhiteNoSilkCost) return;
        __result = true;
    }

    public static void ThiefSmallGeoIncreasePostfix(ref float __result) =>
        ApplyThiefGeoIncrease(ref __result, fx => fx.ThiefSmallGeoIncrease);

    public static void ThiefMedGeoIncreasePostfix(ref float __result) =>
        ApplyThiefGeoIncrease(ref __result, fx => fx.ThiefMedGeoIncrease);

    public static void ThiefLargeGeoIncreasePostfix(ref float __result) =>
        ApplyThiefGeoIncrease(ref __result, fx => fx.ThiefLargeGeoIncrease);

    public static void ThiefGeoLossPostfix(ref object __result)
    {
        if (IsEquippedInWhiteSlot?.Invoke("Thief Charm") != true) return;
        if (!EffectsFor("Thief Charm").ThiefWhiteNoLoss) return;
        if (_zeroMinMaxFloat != null)
        {
            __result = _zeroMinMaxFloat;
        }
    }

    public static void ThiefGeoLossLooseChancePostfix(ref float __result)
    {
        if (IsEquippedInWhiteSlot?.Invoke("Thief Charm") != true) return;
        if (!EffectsFor("Thief Charm").ThiefWhiteNoLoss) return;
        __result = 0f;
    }

    public static bool TakeSilkClawlinePrefix(HeroController __instance, int amount, SilkSpool.SilkTakeSource source)
    {
        if (IsEquippedInWhiteSlot?.Invoke("Thief Claw") != true) return true;
        var fx = EffectsFor("Thief Claw");
        if (!fx.ClawlineNoSilkCost) return true;
        try
        {
            var state = _heroCState?.GetValue(__instance);
            if (state != null && _whipLashing != null && (bool)(_whipLashing.GetValue(state) ?? false))
            {
                // 白槽撬赃钩：Clawline（丝线爪击）不消耗丝线。
                return false;
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
        return true;
    }

    public static void ThrowToolPrefix(HeroController __instance, bool isAutoThrow)
    {
        try
        {
            if (!Gameplay.QuickSlingTool.Status.IsEquipped || ToolItemManager.IsCustomToolOverride)
            {
                _quickSlingRemaining = 0;
                return;
            }
            var tool = _willThrowTool?.GetValue(__instance) as ToolItem;
            if (tool == null)
            {
                _quickSlingRemaining = 0;
                return;
            }
            var fx = EffectsFor("Quick Sling");
            var count = fx.QuickSlingThrowCount > 0 ? fx.QuickSlingThrowCount : 2;
            var whiteExtra = fx.QuickSlingWhiteExtras && IsWhiteExtraTool(tool.name);
            if (count <= 2 && !whiteExtra)
            {
                _quickSlingRemaining = 0;
                return;
            }
            if (!isAutoThrow)
            {
                _quickSlingRemaining = count - 1;
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    public static void ThrowToolPostfix(HeroController __instance, bool isAutoThrow)
    {
        try
        {
            if (_quickSlingRemaining <= 0) return;
            if (!Gameplay.QuickSlingTool.Status.IsEquipped || ToolItemManager.IsCustomToolOverride)
            {
                _quickSlingRemaining = 0;
                return;
            }
            if (!isAutoThrow)
            {
                // 手动投掷：维持自动链（原版常规工具已设置；白槽例外工具需要补设）。
                if (_quickSlingRemaining >= 1)
                {
                    _queuedAutoThrowTool?.SetValue(__instance, true);
                }
                return;
            }
            var toolAfter = _willThrowTool?.GetValue(__instance) as ToolItem;
            if (toolAfter != null)
            {
                // 自动投掷未走完（FSM 路径或失败）：停止链，避免无限重试。
                _quickSlingRemaining = 0;
                _queuedAutoThrowTool?.SetValue(__instance, false);
                return;
            }
            if (_quickSlingRemaining > 1)
            {
                _quickSlingRemaining--;
                _queuedAutoThrowTool?.SetValue(__instance, true);
            }
            else
            {
                _quickSlingRemaining = 0;
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    public static bool AddToMaggotCharmTimerPrefix() => !MaggotImmuneActive();
    public static bool DidMaggotCharmHitPrefix() => !MaggotImmuneActive();

    public static bool IsMaggotRepairOnHealActive() =>
        ToolItemManager.IsToolEquipped("Maggot Charm") && EffectsFor("Maggot Charm").MaggotRepairOnHeal;

    public static bool IsMaggotRepairOnKillActive() =>
        IsEquippedInWhiteSlot?.Invoke("Maggot Charm") == true && EffectsFor("Maggot Charm").MaggotRepairOnKill;

    /// <summary>卸载时清理 Scuttle/Wallcling 授予的无敌来源，避免角色永久无敌。</summary>
    public static void ResetInvincibility()
    {
        if (_invulnSource != null)
        {
            HeroInvincibilitySource.Remove(_invulnSource);
            _invulnSource = null;
        }
        _invulnEndTime = 0f;
        _invulnCoroutineRunning = false;
        _lastWallClinging = false;
    }

    public static void ResetMaggotCharmNow()
    {
        var hero = HeroController.instance;
        if (hero == null || _resetMaggotCharm == null) return;
        try
        {
            _resetMaggotCharm.Invoke(hero, null);
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    public static bool DoMossToolHitPrefix(HeroController __instance)
    {
        try
        {
            var playerData = PlayerData.instance;
            if (playerData == null || playerData.health <= 0 || playerData.silk >= playerData.CurrentSilkMax)
            {
                return true;
            }
            if (HandleMossTool(__instance, Gameplay.MossCreep1Tool, _moss1Hits, 1))
            {
                return false;
            }
            if (HandleMossTool(__instance, Gameplay.MossCreep2Tool, _moss2Hits, 2))
            {
                return false;
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
        return true;
    }

    public static bool HeroTakeDamagePrefix(
        HeroController __instance,
        ref int damageAmount,
        HazardType hazardType,
        DamagePropertyFlags damagePropertyFlags)
    {
        try
        {
            var lavaDef = ToolCatalog.Find("Lava Charm");
            if (lavaDef != null
                && (hazardType == HazardType.LAVA
                    || (damagePropertyFlags & DamagePropertyFlags.Flame) != DamagePropertyFlags.None))
            {
                var level = GetLevel?.Invoke("Lava Charm") ?? 0;
                var white = IsEquippedInWhiteSlot?.Invoke("Lava Charm") ?? false;
                if (lavaDef.ResolveEffects(level, white).LavaDamageImmune)
                {
                    damageAmount = 0;
                }
            }

            var bellDef = ToolCatalog.Find("Bell Bind");
            if (bellDef != null)
            {
                var level = GetLevel?.Invoke("Bell Bind") ?? 0;
                var white = IsEquippedInWhiteSlot?.Invoke("Bell Bind") ?? false;
                if (bellDef.ResolveEffects(level, white).HealUninterruptible && __instance.WillDoBellBindHit())
                {
                    // 白槽护佑钟：治疗期间完全跳过受伤流程（不扣血、不打断治疗、不触发护佑钟 HIT）。
                    return false;
                }
            }

            var ankletDef = ToolCatalog.Find("Weighted Anklet");
            if (ankletDef != null)
            {
                var level = GetLevel?.Invoke("Weighted Anklet") ?? 0;
                var white = IsEquippedInWhiteSlot?.Invoke("Weighted Anklet") ?? false;
                if (ankletDef.ResolveEffects(level, white).TwoDamageToOne && damageAmount == 2)
                {
                    damageAmount = 1;
                }
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
        return true;
    }

    public static void UseLavaBellPostfix(HeroController __instance)
    {
        try
        {
            var def = ToolCatalog.Find("Lava Charm");
            if (def == null) return;
            var level = GetLevel?.Invoke("Lava Charm") ?? 0;
            var white = IsEquippedInWhiteSlot?.Invoke("Lava Charm") ?? false;
            var seconds = def.ResolveEffects(level, white).LavaCooldownSeconds;
            if (seconds > 0)
            {
                _lavaCooldown?.SetValue(__instance, (float)seconds);
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    public static bool TakeFrostDamagePrefix() => !ColdDebuffImmune();
    public static bool AddFrostPrefix() => !ColdDebuffImmune();
    public static bool SetFrostAmountPrefix() => !ColdDebuffImmune();

    public static void DamageTagOnHitPrefix(DamageTag __instance)
    {
        if (__instance == Gameplay.PoisonPouchDamageTag)
        {
            var level = GetLevel?.Invoke("Poison Pouch") ?? 0;
            _pendingPoisonMultiplier = level switch
            {
                2 => 2.0,
                3 => 3.0,
                _ => 1.0,
            };
        }
    }

    public static void HealthManagerApplyTagDamagePrefix(ref DamageTag.DamageTagInstance damageTagInstance)
    {
        if (_pendingPoisonMultiplier > 1.0)
        {
            damageTagInstance.amount = (int)Math.Round(damageTagInstance.amount * _pendingPoisonMultiplier);
            _pendingPoisonMultiplier = 1.0;
        }
    }

    public static void TagDamageTakerAddDamageTagToStackPostfix(
        TagDamageTaker __instance,
        DamageTag damageTag,
        int hitAmountOverride)
    {
        if (hitAmountOverride <= 0 || damageTag != Gameplay.PoisonPouchDamageTag) return;
        var def = ToolCatalog.Find("Poison Pouch");
        if (def == null) return;
        var level = GetLevel?.Invoke("Poison Pouch") ?? 0;
        var white = IsEquippedInWhiteSlot?.Invoke("Poison Pouch") ?? false;
        if (!def.ResolveEffects(level, white).PoisonStacking) return;
        try
        {
            var dict = _taggedDamage?.GetValue(__instance) as Dictionary<DamageTag, DamageTagInfo>;
            if (dict != null && dict.TryGetValue(damageTag, out var info))
            {
                info.HitsLeft += hitAmountOverride;
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    private static bool HandleMossTool(HeroController hero, ToolItem tool, FieldInfo? hitsField, int silk)
    {
        if (tool == null || !tool.Status.IsEquipped) return false;
        var name = tool.name;
        var level = GetLevel?.Invoke(name) ?? 0;
        var white = IsEquippedInWhiteSlot?.Invoke(name) ?? false;
        var def = ToolCatalog.Find(name);
        var effects = def?.ResolveEffects(level, white) ?? ToolEffectSpec.None;
        if (level == 0 && !white) return false; // 未启用升级时交给原版

        if (effects.MossSilkPerWhiteHit > 0)
        {
            // 白槽特殊功能：受击直接产生丝线而不是绿色丝球。
            hero.AddSilk(effects.MossSilkPerWhiteHit, false, SilkSpool.SilkAddSource.Moss);
            return true;
        }

        var tracker = (int)(hitsField?.GetValue(hero) ?? 0) + 1;
        if (tracker >= 2)
        {
            hitsField?.SetValue(hero, 0);
            hero.AddSilk(silk, false, SilkSpool.SilkAddSource.Moss);
        }
        else
        {
            hitsField?.SetValue(hero, tracker);
            var count = effects.MossSpoolsPerHit > 0 ? effects.MossSpoolsPerHit : silk;
            GameCameras.instance.silkSpool.SetMossState(1, count);
        }
        return true;
    }

    private static bool ColdDebuffImmune()
    {
        var def = ToolCatalog.Find("Lava Charm");
        if (def == null) return false;
        var level = GetLevel?.Invoke("Lava Charm") ?? 0;
        var white = IsEquippedInWhiteSlot?.Invoke("Lava Charm") ?? false;
        return def.ResolveEffects(level, white).ColdDebuffImmune;
    }

    private static ToolEffectSpec EffectsFor(string toolName)
    {
        var def = ToolCatalog.Find(toolName);
        if (def == null) return ToolEffectSpec.None;
        var level = GetLevel?.Invoke(toolName) ?? 0;
        var white = IsEquippedInWhiteSlot?.Invoke(toolName) ?? false;
        return def.ResolveEffects(level, white);
    }

    private static bool IsWitchCrest() =>
        string.Equals(
            HeroController.instance?.playerData?.CurrentCrestID,
            "Witch",
            StringComparison.OrdinalIgnoreCase);

    private static bool IsWhiteExtraTool(string toolName) =>
        string.Equals(toolName, "Flintstone", StringComparison.Ordinal)
        || string.Equals(toolName, "Flea Brew", StringComparison.Ordinal)
        || string.Equals(toolName, "Lifeblood Syringe", StringComparison.Ordinal);

    /// <summary>
    /// 锯齿环命中识别：优先 RepresentingTool，兜底按 Source 对象名含 Brolly（U 启发式，待本机验证）。
    /// </summary>
    private static bool IsBrollyHit(HitInstance hit)
    {
        if (hit.RepresentingTool != null
            && string.Equals(hit.RepresentingTool.name, "Brolly Spike", StringComparison.Ordinal))
        {
            return true;
        }
        return hit.Source != null
            && hit.Source.name.IndexOf("Brolly", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>
    /// 爪镜命中识别：优先 RepresentingTool，兜底按 Source 名含 dazzle（U 启发式，待本机验证）。
    /// </summary>
    private static bool IsDazzleHit(HitInstance hit)
    {
        if (hit.RepresentingTool != null
            && (string.Equals(hit.RepresentingTool.name, "Dazzle Bind", StringComparison.Ordinal)
                || string.Equals(hit.RepresentingTool.name, "Dazzle Bind Upgraded", StringComparison.Ordinal)))
        {
            return true;
        }
        return hit.Source != null
            && hit.Source.name.IndexOf("dazzle", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public static bool IsBellBindSource(string? toolName, string? sourceName)
    {
        if (!string.IsNullOrEmpty(toolName)
            && string.Equals(toolName, "Bell Bind", StringComparison.Ordinal))
        {
            return true;
        }
        return !string.IsNullOrEmpty(sourceName)
            && (sourceName.IndexOf("bell", StringComparison.OrdinalIgnoreCase) >= 0
                || sourceName.IndexOf("shield", StringComparison.OrdinalIgnoreCase) >= 0);
    }

    private static bool IsBellBindHit(HitInstance hit) =>
        IsBellBindSource(hit.RepresentingTool?.name, hit.Source?.name);

    public static void BellBindHitPrefix(ref HitInstance hitInstance)
    {
        if (!IsBellBindHit(hitInstance)) return;
        if (!ToolItemManager.IsToolEquipped("Bell Bind")) return;
        if (!ShouldApplyEffectDamagePrefix(hitInstance.RepresentingTool != null)) return;
        var fx = EffectsFor("Bell Bind");
        if (fx.DamageMultiplier <= 1.0) return;
        hitInstance.DamageDealt = (int)Math.Round(hitInstance.DamageDealt * fx.DamageMultiplier);
    }

    private static ToolDefinition? FindDazzleDefinition()
    {
        if (ToolItemManager.IsToolEquipped("Dazzle Bind Upgraded"))
        {
            return ToolCatalog.Find("Dazzle Bind Upgraded");
        }
        if (ToolItemManager.IsToolEquipped("Dazzle Bind"))
        {
            return ToolCatalog.Find("Dazzle Bind");
        }
        return null;
    }

    private static GameObject? ReadDazzleFlashPrefab(PlayMakerFSM? bindFsm, bool isUpgraded)
    {
        if (bindFsm == null) return null;
        var dazzle = bindFsm.GetState("Dazzle?");
        if (dazzle == null) return null;
        var targetVariable = isUpgraded ? "Dazzle Flash Upgraded" : "Dazzle Flash";
        foreach (var action in dazzle.Actions)
        {
            if (action is SetGameObject set
                && set.variable != null
                && set.variable.Name == targetVariable
                && set.gameObject != null)
            {
                return set.gameObject.Value;
            }
        }
        return null;
    }

    private static bool MaggotImmuneActive() =>
        ToolItemManager.IsToolEquipped("Maggot Charm") && EffectsFor("Maggot Charm").MaggotImmune;

    private static void ApplyNailChargeFactor(HeroController hero, ref float result, float baseValue)
    {
        if (!ToolItemManager.IsToolEquipped("Pinstress Tool")) return;
        var fx = EffectsFor("Pinstress Tool");
        if (fx.NailChargeTimeFactor <= 0.0 || fx.NailChargeTimeFactor >= 1.0) return;
        result = (float)(baseValue * fx.NailChargeTimeFactor);
    }

    private static void SetWispCooldown(HeroWispLantern instance, float seconds)
    {
        if (_wispCooldownField == null || _minMaxStartField == null || _minMaxEndField == null) return;
        try
        {
            if (!_wispCooldownCache.TryGetValue(instance, out var cache))
            {
                var original = _wispCooldownField.GetValue(instance);
                cache = new WispCooldownCache
                {
                    Min = (float)_minMaxStartField.GetValue(original),
                    Max = (float)_minMaxEndField.GetValue(original),
                };
                _wispCooldownCache.Add(instance, cache);
            }
            var boxed = _wispCooldownField.GetValue(instance);
            _minMaxStartField.SetValue(boxed, seconds);
            _minMaxEndField.SetValue(boxed, seconds);
            _wispCooldownField.SetValue(instance, boxed);
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    private static void RestoreWispCooldown(HeroWispLantern instance)
    {
        if (_wispCooldownField == null || _minMaxStartField == null || _minMaxEndField == null) return;
        if (!_wispCooldownCache.TryGetValue(instance, out var cache)) return;
        try
        {
            var boxed = _wispCooldownField.GetValue(instance);
            _minMaxStartField.SetValue(boxed, cache.Min);
            _minMaxEndField.SetValue(boxed, cache.Max);
            _wispCooldownField.SetValue(instance, boxed);
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    private static void ApplyThiefGeoIncrease(ref float result, Func<ToolEffectSpec, double> selector)
    {
        if (!Gameplay.ThiefCharmTool.Status.IsEquipped) return;
        var level = GetLevel?.Invoke("Thief Charm") ?? 0;
        if (level < 2) return;
        var value = selector(EffectsFor("Thief Charm"));
        if (value > 0.0)
        {
            result = (float)value;
        }
    }

    /// <summary>
    /// 使用游戏原生 HeroInvincibilitySource 授予短暂无敌（E1：TakeDamage 的免疫检查包含
    /// HeroInvincibilitySource.IsActive）。用静态来源对象 + 英雄身上的协程计时器自动移除。
    /// </summary>
    private static void GrantInvincibility(HeroController hero, float seconds)
    {
        if (hero == null || seconds <= 0f) return;
        _invulnSource ??= new object();
        HeroInvincibilitySource.Add(_invulnSource);
        _invulnEndTime = Mathf.Max(_invulnEndTime, Time.time + seconds);
        if (_invulnCoroutineRunning) return;
        var runner = hero.GetComponent<InvulnerabilityRunner>();
        if (runner == null)
        {
            runner = hero.gameObject.AddComponent<InvulnerabilityRunner>();
        }
        _invulnCoroutineRunning = true;
        runner.StartCoroutine(ReleaseInvincibility());
    }

    private static System.Collections.IEnumerator ReleaseInvincibility()
    {
        while (Time.time < _invulnEndTime)
        {
            yield return null;
        }
        if (_invulnSource != null)
        {
            HeroInvincibilitySource.Remove(_invulnSource);
        }
        _invulnCoroutineRunning = false;
    }

    private static void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        _log?.LogWarning($"[BlueToolEffects] patch failed: {ex.Message}");
    }
}
