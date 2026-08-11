using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using GlobalEnums;
using HarmonyLib;
using UnityEngine;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.GameInterop.Binding;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// Phase 2A：核心事件闭环的薄补丁层。
/// 只采集并发布事件，不消费/不取消原版行为；所有目标经 DynamicPatchResolver
/// 从 game-bindings.json 解析（本机 E1 反编译签名），解析失败仅禁用对应事件。
/// 卸载由插件 GUID 的 UnpatchSelf() 统一完成。
/// </summary>
public sealed class GameEventPatches : IDisposable
{
    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly DynamicPatchResolver _resolver;
    private readonly Harmony _harmony;
    private readonly DamageNegotiationService _negotiation;
    private readonly IGameApi _game;
    private readonly List<string> _installed = new();
    private static GameEventPatches? _active;
    private static readonly FieldInfo LastHitInstanceField =
        AccessTools.Field(typeof(HealthManager), "lastHitInstance");
    private static bool _spellKillWarned;

    public GameEventPatches(
        ManualLogSource log,
        GameEventHub events,
        DynamicPatchResolver resolver,
        Harmony harmony,
        DamageNegotiationService negotiation,
        IGameApi game)
    {
        _log = log;
        _events = events;
        _resolver = resolver;
        _harmony = harmony;
        _negotiation = negotiation;
        _game = game;
    }

    public void Install()
    {
        _active = this;
        _benchWasOnBench = false;
        foreach (var binding in EventBindings)
        {
            if (binding.Prefix != null && binding.Postfix != null)
                PatchBoth(binding.BindingId, binding.Prefix, binding.Postfix);
            else if (binding.Prefix != null)
                PatchPrefix(binding.BindingId, binding.Prefix);
            else
                PatchPostfix(binding.BindingId, binding.Postfix!);
        }

        _log.LogInfo($"Game event patches installed: {string.Join(", ", _installed)}");
    }

    private static readonly (string BindingId, string? Prefix, string? Postfix)[] EventBindings =
    {
        ("player.attack.resolved", null, nameof(NailHitEnemyPostfix)),
        ("enemy.damage.resolved", null, nameof(ApplyDamageScalingPostfix)),
        ("player.damage.before", nameof(TakeDamagePrefix), null),
        ("player.damage.after", null, nameof(TakeDamagePostfix)),
        ("player.heal.request", nameof(AddHealthPrefix), null),
        ("player.heal.resolved", null, nameof(AddHealthPostfix)),
        ("player.silk.get", nameof(AddSilkPrefix), nameof(AddSilkPostfix)),
        ("player.silk.spend", nameof(TakeSilkPrefix), nameof(TakeSilkPostfix)),
        ("player.crest.changed", null, nameof(SendEquippedChangedEventPostfix)),
        ("enemy.killed", null, nameof(SendDeathEventPostfix)),
        ("player.bench.rested", null, nameof(SetOnBenchPostfix)),
        ("player.died", nameof(DiePrefix), null),
        ("scene.changed", null, nameof(SceneInitPostfix)),
        ("player.reaper.bind.completed", null, nameof(BindCompletedPostfix)),
    };

    public void Dispose()
    {
        _active = null;
        _benchWasOnBench = false;
        _installed.Clear();
    }

    private void PatchPrefix(string bindingId, string patchMethod) =>
        PatchWith(bindingId, method => _harmony.Patch(method, prefix: HarmonyMethod(patchMethod)));

    private void PatchPostfix(string bindingId, string patchMethod) =>
        PatchWith(bindingId, method => _harmony.Patch(method, postfix: HarmonyMethod(patchMethod)));

    private void PatchBoth(string bindingId, string prefixMethod, string postfixMethod) =>
        PatchWith(bindingId, method => _harmony.Patch(
            method,
            prefix: HarmonyMethod(prefixMethod),
            postfix: HarmonyMethod(postfixMethod)));

    private void PatchWith(string bindingId, Action<MethodBase> apply)
    {
        var method = _resolver.Resolve(bindingId);
        if (method is null)
        {
            _log.LogWarning($"Event patch disabled (binding unresolved): {bindingId}");
            return;
        }

        apply(method);
        _installed.Add(bindingId);
        _log.LogInfo($"Event patch installed: {bindingId} -> {method.FullDescription()}");
    }

    private static HarmonyMethod HarmonyMethod(string name) =>
        new(AccessTools.DeclaredMethod(typeof(GameEventPatches), name)
            ?? throw new MissingMethodException(typeof(GameEventPatches).FullName, name));

    // ---- 攻击命中/结算 ----
    private static void NailHitEnemyPostfix(HeroController __instance, HealthManager enemyHealth, HitInstance hitInstance)
    {
        var active = _active;
        if (active is null) return;

        active._events.Publish(new AttackEvent(
            AttackId: unchecked(((long)Time.frameCount << 16) ^ enemyHealth.GetInstanceID()),
            AttackerInstanceId: __instance.GetInstanceID(),
            TargetInstanceId: enemyHealth.GetInstanceID(),
            Kind: AttackKindMapping.FromAttackType(hitInstance.AttackType),
            SourceTag: "attack." + hitInstance.AttackType,
            BaseDamage: hitInstance.DamageDealt,
            HitIndex: hitInstance.IsFirstHit ? 0 : 1,
            IsAdditionalDamage: false));
    }

    // ---- 敌人生效伤害（任意 AttackType，含工具/投射物/暗影冲刺/爆炸/法术）----
    // ApplyDamageScaling 只在 HealthManager.TakeDamage/ApplyExtraDamage 的实际伤害分支调用，
    // 因此挡格、免疫和 0 伤害命中不会产生事件。
    private static void ApplyDamageScalingPostfix(HealthManager __instance, HitInstance hitInstance, HitInstance __result)
    {
        var active = _active;
        if (active is null) return;

        active._events.PublishEnemyDamageResolved(new AttackEvent(
            AttackId: unchecked(((long)Time.frameCount << 16) ^ __instance.GetInstanceID()),
            AttackerInstanceId: hitInstance.Source != null ? hitInstance.Source.GetInstanceID() : 0,
            TargetInstanceId: __instance.GetInstanceID(),
            Kind: AttackKindMapping.FromAttackType(hitInstance.AttackType),
            SourceTag: "enemy.damage." + hitInstance.AttackType,
            BaseDamage: __result.DamageDealt,
            HitIndex: __result.IsFirstHit ? 0 : 1,
            IsAdditionalDamage: false,
            IsHeroDamage: hitInstance.IsHeroDamage));
    }

    // ---- 玩家受伤（入口 damageAmount 为近似值，精确扣血由后续伤害管线接管）----
    private static bool TakeDamagePrefix(ref int damageAmount, HazardType hazardType)
    {
        var active = _active;
        if (active is null || damageAmount <= 0) return true;
        active._events.PublishBefore(new PlayerDamageEvent(damageAmount, "hazard." + hazardType));

        int incoming = damageAmount;
        var decision = active._negotiation.Negotiate(incoming, "hazard." + hazardType);
        if (decision.SilkToSpend > 0)
        {
            active._game.TrySpendSilk(decision.SilkToSpend, decision.Reason ?? "damage-negotiation");
        }

        damageAmount = decision.RemainingMaskDamage;
        if (decision.Verdict != DamageVerdict.Allow || damageAmount <= 0)
        {
            active._log.LogInfo(
                $"Damage cancelled by negotiation: {decision.Reason ?? "unknown"} " +
                $"(incoming={incoming}, remaining={decision.RemainingMaskDamage}, silk={decision.SilkToSpend})");
            return false;
        }
        return true;
    }

    private static void TakeDamagePostfix(int damageAmount, HazardType hazardType)
    {
        var active = _active;
        if (active is null || damageAmount <= 0) return;
        active._events.PublishAfter(new PlayerDamageEvent(damageAmount, "hazard." + hazardType));
    }

    // ---- 治疗（Prefix 记录治疗前血量缺口，Postfix 用前后差值算实际治疗量）----
    private static bool AddHealthPrefix(HeroController __instance, int amount, ref int __state)
    {
        var active = _active;
        if (active is null || amount <= 0) return true;

        var playerData = __instance?.playerData;
        var before = playerData?.health ?? 0;
        var missing = Math.Max(0, Math.Max(1, playerData?.maxHealth ?? 0) - before);
        __state = before;
        var heal = new HealEvent(amount, 0, "heal.addhealth", missing);

        active._events.PublishRequested(heal);
        if (active._events.InterceptHeal(heal))
        {
            active._log.LogInfo($"[Heal] consumed by interceptor (amount={amount})");
            return false;
        }
        return true;
    }

    private static void AddHealthPostfix(HeroController __instance, int amount, ref int __state)
    {
        var active = _active;
        if (active is null || amount <= 0) return;

        var playerData = __instance?.playerData;
        var before = __state;
        var after = playerData?.health ?? before;
        var applied = Math.Max(0, after - before);
        var missing = Math.Max(0, Math.Max(1, playerData?.maxHealth ?? 0) - before);
        active._events.PublishResolved(new HealEvent(amount, applied, "heal.addhealth", missing));
    }

    // ---- 丝线获得 ----
    private static void AddSilkPrefix(HeroController __instance, ref int __state) =>
        __state = __instance.playerData?.silk ?? 0;

    private static void AddSilkPostfix(HeroController __instance, SilkSpool.SilkAddSource source, int __state)
    {
        var active = _active;
        var silk = __instance.playerData?.silk ?? 0;
        if (active is null || silk == __state) return;
        active._events.Publish(new ResourceEvent(__state, silk, silk - __state, "silk.add." + source));
    }

    // ---- 丝线消耗 ----
    private static void TakeSilkPrefix(HeroController __instance, ref int __state) =>
        __state = __instance.playerData?.silk ?? 0;

    private static void TakeSilkPostfix(HeroController __instance, SilkSpool.SilkTakeSource source, int __state)
    {
        var active = _active;
        var silk = __instance.playerData?.silk ?? 0;
        if (active is null || silk == __state) return;
        active._events.Publish(new ResourceEvent(__state, silk, silk - __state, "silk.take." + source));
    }

    // ---- 当前纹章变化（只观察，切换行为仍由 CrestSwitchService 负责）----
    private static string? _lastCrestId;

    private static void SendEquippedChangedEventPostfix()
    {
        var active = _active;
        if (active is null) return;

        active._events.PublishToolEquipsChanged();

        string? current = HeroController.instance?.playerData?.CurrentCrestID;
        if (string.IsNullOrEmpty(current)) return;

        string? previous = _lastCrestId;
        _lastCrestId = current;
        if (previous is null)
        {
            // 首次装备变化：发布初始纹章，让依赖 CrestChanged 的驱动拿到读档后的真实纹章。
            active._events.Publish(new CrestChangedEvent("", current));
            return;
        }
        if (previous == current) return;

        active._events.Publish(new CrestChangedEvent(previous, current));
    }

    // ---- 敌人死亡 ----
    private static void SendDeathEventPostfix(HealthManager __instance)
    {
        var active = _active;
        if (active is null) return;

        string enemyName;
        try { enemyName = __instance.gameObject != null ? __instance.gameObject.name : "unknown"; }
        catch { /* object may already be destroyed */ enemyName = "unknown"; }

        active._events.Publish(new EnemyKilledEvent(__instance.GetInstanceID(), enemyName));

        if (LastHitInstanceField != null)
        {
            try
            {
                if (LastHitInstanceField.GetValue(__instance) is HitInstance last &&
                    last.IsHeroDamage &&
                    last.AttackType == AttackTypes.Spell)
                {
                    active._events.PublishSpellKilled();
                }
            }
            catch (Exception ex)
            {
                if (!_spellKillWarned)
                {
                    _spellKillWarned = true;
                    active._log.LogWarning($"[SpellKill] lastHitInstance read failed: {ex.Message}");
                }
            }
        }
    }

    // ---- 坐椅子 ----
    private static bool _benchWasOnBench;

    private static void SetOnBenchPostfix(bool onBench)
    {
        var active = _active;
        if (active is null)
        {
            _benchWasOnBench = onBench;
            return;
        }
        if (onBench && !_benchWasOnBench)
        {
            active._events.PublishBenchRested();
        }
        _benchWasOnBench = onBench;
    }

    // ---- 玩家死亡 ----
    private static void DiePrefix(bool nonLethal)
    {
        var active = _active;
        if (active is null) return;
        active._events.PublishPlayerDied();
    }

    // ---- 场景变化 ----
    private static void SceneInitPostfix()
    {
        var active = _active;
        if (active is null) return;
        active._events.PublishSceneChanged(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    // ---- 收割者缚丝完成（原版强化进入/刷新入口，E3 候选待探针）----
    private static void BindCompletedPostfix()
    {
        var active = _active;
        if (active is null) return;
        active._events.PublishBindCompleted();
    }
}
