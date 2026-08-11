using System;
using System.Collections.Generic;
using CrestsEvolve.Core.State;

namespace CrestsEvolve.Core.Rage;

/// <summary>
/// 亡怒系统的输入快照（纯数据）。
/// </summary>
public sealed record RageContext(
    int Health,
    int MaxHealth,
    bool HasFracturedMask,
    bool HasBlueHealth,
    int CurrentStacks,
    bool IsEnhancing,
    bool ManualSuperRageRequested,
    bool MaxHealthChanged = false,
    bool RageToolGateActive = true);

/// <summary>
/// 亡怒系统对外投影（纯数据），供 Feature/UI 消费。
/// </summary>
public sealed record RageSnapshot(
    RageMode Mode,
    string BehaviorCrestId,
    double RemainingSeconds,
    int AttackCount,
    int BonusCount,
    long Revision);

/// <summary>
/// 治疗键在超级亡怒下的处理决定。
/// </summary>
public enum RageHealDecision
{
    Allow,
    RefreshSuperRage,
    ExitSuperRage,
    /// <summary>消耗本次治疗（不刷新/不退出）；由消费方把治疗转换为其他资源（如野兽修复次数、女巫蓝血）。</summary>
    Consume,
}

/// <summary>
/// 受伤时超级亡怒的处理决定。
/// </summary>
public enum RageDamageResponse
{
    Keep,
    ResetProgress,
    Exit,
}

public sealed record RageHealRequest(int Amount, string SourceTag);
public sealed record RageDamageEvent(int MaskDamage, string SourceTag);

/// <summary>
/// 通用亡怒规则（docs/03 全局术语）：一格面具自动进入；超级亡怒 = 1 血 + 无碎面甲 + 无蓝血。
/// 各纹章差异由 IRageBehavior 覆盖。
/// </summary>
public static class RageRules
{
    public static bool IsOneMask(RageContext context) =>
        context.Health > 0 && context.Health <= 1;

    public static bool IsMaxHealthOne(RageContext context) =>
        context.MaxHealth <= 1;

    public static bool CanAutoSuperRage(RageContext context) =>
        IsOneMask(context) &&
        IsMaxHealthOne(context) &&
        !context.HasFracturedMask &&
        !context.HasBlueHealth;
}

/// <summary>
/// 纹章亡怒差异策略钩子。Core 层保持纯逻辑，副作用由 Feature 依据 RageSnapshot 执行。
/// </summary>
public interface IRageBehavior
{
    string CrestId { get; }
    bool CanEnterRage(RageContext context);
    bool CanEnterSuperRage(RageContext context);

    /// <summary>手动“上 + 治疗”请求是否允许进入超级亡怒（默认 true；野兽/女巫有额外条件）。</summary>
    bool CanManualSuperRage(RageContext context);

    bool ShouldExit(RageContext context);

    /// <summary>生命周期重置策略：false = 该原因下保留亡怒（如“切换纹章不退出”）。</summary>
    bool ShouldResetOn(ResetReason reason);

    double SuperRageDurationSeconds { get; }
    int AttacksPerBonus { get; }

    /// <summary>仅在超级亡怒期间被状态机询问。</summary>
    RageHealDecision HandleHealRequest(RageContext context, RageHealRequest heal);

    RageDamageResponse OnPlayerDamaged(RageContext context, RageDamageEvent damage);
    void OnEnterRage(RageContext context);
    void OnEnterSuperRage(RageContext context);
    void OnExit(RageMode previous, RageContext context);
    void Tick(double deltaSeconds, RageContext context);
}

/// <summary>
/// 默认亡怒行为：只实现通用规则，供未接纹章的默认状态与框架测试使用。
/// </summary>
public sealed class DefaultRageBehavior : IRageBehavior
{
    private readonly bool _autoSuperRageEnabled;
    private readonly bool _resetBonusOnDamage;
    private readonly double _superRageDurationSeconds;
    private readonly int _attacksPerBonus;
    private readonly Func<bool> _gateActive;

    public DefaultRageBehavior(
        bool autoSuperRageEnabled = true,
        bool resetBonusOnDamage = false,
        double superRageDurationSeconds = 10.0,
        int attacksPerBonus = 6,
        Func<bool>? gateActive = null)
    {
        if (superRageDurationSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(superRageDurationSeconds));
        if (attacksPerBonus <= 0) throw new ArgumentOutOfRangeException(nameof(attacksPerBonus));
        _autoSuperRageEnabled = autoSuperRageEnabled;
        _resetBonusOnDamage = resetBonusOnDamage;
        _superRageDurationSeconds = superRageDurationSeconds;
        _attacksPerBonus = attacksPerBonus;
        _gateActive = gateActive ?? (() => true);
    }

    public DefaultRageBehavior(Core.Balance.RageBalanceOptions options, Func<bool>? gateActive = null)
        : this(options.AutoSuperRageEnabled, options.ResetBonusOnDamage,
            options.SuperRageDurationSeconds, options.AttacksPerBonus, gateActive)
    {
    }

    public string CrestId => "default";
    public bool CanEnterRage(RageContext context) => RageRules.IsOneMask(context) && _gateActive();
    public bool CanEnterSuperRage(RageContext context) =>
        _gateActive() && _autoSuperRageEnabled && RageRules.CanAutoSuperRage(context);
    public bool CanManualSuperRage(RageContext context) => _gateActive();
    public bool ShouldExit(RageContext context) => !RageRules.IsOneMask(context) || !_gateActive();
    public bool ShouldResetOn(ResetReason reason) => true;
    public double SuperRageDurationSeconds => _superRageDurationSeconds;
    public int AttacksPerBonus => _attacksPerBonus;

    public RageHealDecision HandleHealRequest(RageContext context, RageHealRequest heal) =>
        RageHealDecision.Allow;

    public RageDamageResponse OnPlayerDamaged(RageContext context, RageDamageEvent damage) =>
        _resetBonusOnDamage ? RageDamageResponse.ResetProgress : RageDamageResponse.Keep;

    public void OnEnterRage(RageContext context) { }
    public void OnEnterSuperRage(RageContext context) { }
    public void OnExit(RageMode previous, RageContext context) { }
    public void Tick(double deltaSeconds, RageContext context) { }
}

/// <summary>
/// 纹章 ID -> 亡怒策略注册表。支持精确匹配与“基础 ID_后缀”匹配（Hunter_v2/Hunter_v3）。
/// </summary>
public sealed class RageBehaviorRegistry
{
    private readonly Dictionary<string, IRageBehavior> _behaviors = new(StringComparer.OrdinalIgnoreCase);

    public void Register(IRageBehavior behavior)
    {
        if (behavior is null) throw new ArgumentNullException(nameof(behavior));
        if (string.IsNullOrWhiteSpace(behavior.CrestId))
            throw new ArgumentException("Rage behavior CrestId must not be empty.", nameof(behavior));
        if (!_behaviors.TryAdd(behavior.CrestId, behavior))
            throw new InvalidOperationException($"Rage behavior already registered: {behavior.CrestId}");
    }

    public IRageBehavior? Get(string crestId)
    {
        if (string.IsNullOrWhiteSpace(crestId)) return null;
        if (_behaviors.TryGetValue(crestId, out var exact)) return exact;

        foreach (var pair in _behaviors)
        {
            if (crestId.StartsWith(pair.Key + "_", StringComparison.OrdinalIgnoreCase))
                return pair.Value;
        }
        return null;
    }
}

/// <summary>
/// 亡怒状态机（共享系统）：通用进入/退出/升级规则 + 策略钩子 + 超级亡怒计时与攻击叠层计数。
/// 生命周期退出统一走 Reset(ResetReason)，是否保留由行为策略决定。
/// </summary>
public sealed class RageStateMachine
{
    private readonly IRageBehavior _behavior;
    private readonly Action<RageMode>? _onModeChanged;
    private RageContext _lastContext = new(0, 1, false, false, 0, false, false);
    private double _superRageRemaining;
    private int _attackCount;
    private int _bonusCount;
    private long _revision;
    private bool _manualRequestConsumed;
    private bool _suppressAutoReentry;

    public RageStateMachine(IRageBehavior behavior, Action<RageMode>? onModeChanged = null)
    {
        _behavior = behavior ?? throw new ArgumentNullException(nameof(behavior));
        _onModeChanged = onModeChanged;
    }

    public RageMode Current { get; private set; } = RageMode.None;
    public bool IsActive => Current != RageMode.None;
    public string BehaviorCrestId => _behavior.CrestId;

    public bool CanManualSuperRage(RageContext context) =>
        _behavior.CanManualSuperRage(context);
    public double RemainingSeconds =>
        Current == RageMode.SuperRage ? Math.Max(0, _superRageRemaining) : 0;
    public int AttackCount => _attackCount;
    public int BonusCount => _bonusCount;

    /// <summary>每达到 AttacksPerBonus 次攻击触发一次（携带累计 BonusCount）。</summary>
    public event Action<int>? BonusReached;

    public RageSnapshot Snapshot =>
        new(Current, BehaviorCrestId, RemainingSeconds, AttackCount, BonusCount, _revision);

    /// <summary>
    /// 每帧一次玩法更新。首调用带真实 delta，后续收敛调用以 0 推进，避免同一帧重复扣时。
    /// </summary>
    public void Update(RageContext context, double deltaSeconds)
    {
        if (deltaSeconds < 0) throw new ArgumentOutOfRangeException(nameof(deltaSeconds));

        bool maxHealthChanged = context.MaxHealthChanged ||
                                context.MaxHealth != _lastContext.MaxHealth;

        if (_suppressAutoReentry &&
            (context.Health != _lastContext.Health ||
             maxHealthChanged ||
             context.ManualSuperRageRequested))
        {
            _suppressAutoReentry = false;
        }
        _lastContext = context;

        switch (Current)
        {
            case RageMode.None:
                if (context.RageToolGateActive && _behavior.CanEnterRage(context)) EnterRage(context);
                break;

            case RageMode.Rage:
                if (!context.RageToolGateActive)
                {
                    Exit(context);
                    break;
                }
                if (_behavior.ShouldExit(context))
                {
                    Exit(context);
                    break;
                }

                bool manual = context.ManualSuperRageRequested && !_manualRequestConsumed;
                bool auto = maxHealthChanged &&
                            _behavior.CanEnterSuperRage(context) &&
                            !_suppressAutoReentry;
                if (manual)
                {
                    _manualRequestConsumed = true;
                    EnterSuperRage(context);
                }
                else if (auto)
                {
                    EnterSuperRage(context);
                }
                else
                {
                    _behavior.Tick(deltaSeconds, context);
                }
                break;

            case RageMode.SuperRage:
                if (!context.RageToolGateActive)
                {
                    Exit(context);
                    break;
                }
                if (_behavior.ShouldExit(context))
                {
                    Exit(context);
                    break;
                }

                _superRageRemaining = Math.Max(0, _superRageRemaining - deltaSeconds);
                _behavior.Tick(deltaSeconds, context);
                if (_superRageRemaining <= 0) Exit(context, expired: true);
                break;
        }
    }

    /// <summary>超级亡怒期间每命中一次计数；达到阈值时 BonusCount +1 并发布 BonusReached。</summary>
    public void OnAttackResolved(RageContext? context = null)
    {
        if (Current != RageMode.SuperRage) return;
        if (context != null) _lastContext = context;

        _attackCount++;
        if (_behavior.AttacksPerBonus > 0 && _attackCount % _behavior.AttacksPerBonus == 0)
        {
            _bonusCount++;
            _revision++;
            BonusReached?.Invoke(_bonusCount);
        }
    }

    /// <summary>治疗请求在超级亡怒期间交由行为策略决定（刷新 / 退出 / 放行）。</summary>
    public RageHealDecision HandleHealRequest(RageContext context, RageHealRequest heal)
    {
        _lastContext = context;
        if (Current != RageMode.SuperRage) return RageHealDecision.Allow;

        var decision = _behavior.HandleHealRequest(context, heal);
        if (decision == RageHealDecision.RefreshSuperRage)
        {
            _superRageRemaining = _behavior.SuperRageDurationSeconds;
            _revision++;
        }
        else if (decision == RageHealDecision.ExitSuperRage)
        {
            Exit(context);
        }
        return decision;
    }

    /// <summary>受伤处理：行为策略决定保留 / 清零叠层 / 退出。</summary>
    public void HandlePlayerDamaged(RageContext context, RageDamageEvent damage)
    {
        if (Current == RageMode.None) return;

        var response = _behavior.OnPlayerDamaged(context, damage);
        if (response == RageDamageResponse.ResetProgress)
        {
            ResetProgress();
        }
        else if (response == RageDamageResponse.Exit)
        {
            Exit(context);
        }
    }

    public void Reset(ResetReason reason)
    {
        if (Current == RageMode.None) return;
        if (!_behavior.ShouldResetOn(reason)) return;
        _suppressAutoReentry = false;
        Exit(_lastContext);
    }

    public void ResetProgress()
    {
        if (_attackCount == 0 && _bonusCount == 0) return;
        _attackCount = 0;
        _bonusCount = 0;
        _revision++;
    }

    private void EnterRage(RageContext context)
    {
        Current = RageMode.Rage;
        _revision++;
        _behavior.OnEnterRage(context);
        _onModeChanged?.Invoke(Current);
    }

    private void EnterSuperRage(RageContext context)
    {
        Current = RageMode.SuperRage;
        _superRageRemaining = _behavior.SuperRageDurationSeconds;
        _attackCount = 0;
        _bonusCount = 0;
        _suppressAutoReentry = false;
        _revision++;
        _behavior.OnEnterSuperRage(context);
        _onModeChanged?.Invoke(Current);
    }

    private void Exit(RageContext context, bool expired = false)
    {
        var previous = Current;
        Current = RageMode.None;
        _superRageRemaining = 0;
        _attackCount = 0;
        _bonusCount = 0;
        _manualRequestConsumed = false;
        if (expired) _suppressAutoReentry = true;
        _revision++;
        _behavior.OnExit(previous, context);
        _onModeChanged?.Invoke(Current);
    }
}
