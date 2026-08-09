using System;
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
    bool ManualSuperRageRequested);

/// <summary>
/// 通用亡怒规则（docs/03 全局术语）：一格面具自动进入；超级亡怒 = 1 血 + 无碎面甲 + 无蓝血。
/// 各纹章差异由 IRageBehavior 覆盖。
/// </summary>
public static class RageRules
{
    public static bool IsOneMask(RageContext context) =>
        context.Health > 0 && context.Health <= 1;

    public static bool CanAutoSuperRage(RageContext context) =>
        IsOneMask(context) && !context.HasFracturedMask && !context.HasBlueHealth;
}

/// <summary>
/// 纹章亡怒差异策略钩子（纯横向框架，不接任何纹章）。
/// </summary>
public interface IRageBehavior
{
    string CrestId { get; }
    bool CanEnterRage(RageContext context);
    bool CanEnterSuperRage(RageContext context);
    bool ShouldExit(RageContext context);
    void OnEnterRage(RageContext context);
    void OnEnterSuperRage(RageContext context);
    void OnExit(RageMode previous, RageContext context);
    void Tick(double deltaSeconds, RageContext context);
}

/// <summary>
/// 默认亡怒行为：只实现通用规则，供框架测试与未定纹章使用。
/// </summary>
public sealed class DefaultRageBehavior : IRageBehavior
{
    public string CrestId => "default";
    public bool CanEnterRage(RageContext context) => RageRules.IsOneMask(context);
    public bool CanEnterSuperRage(RageContext context) => RageRules.CanAutoSuperRage(context);
    public bool ShouldExit(RageContext context) => !RageRules.IsOneMask(context);
    public void OnEnterRage(RageContext context) { }
    public void OnEnterSuperRage(RageContext context) { }
    public void OnExit(RageMode previous, RageContext context) { }
    public void Tick(double deltaSeconds, RageContext context) { }
}

/// <summary>
/// 亡怒状态机（框架）：通用进入/退出/升级规则 + 策略钩子。
/// 生命周期退出统一走 Reset(ResetReason)。
/// </summary>
public sealed class RageStateMachine
{
    private readonly IRageBehavior _behavior;
    private readonly Action<RageMode>? _onModeChanged;

    public RageStateMachine(IRageBehavior behavior, Action<RageMode>? onModeChanged = null)
    {
        _behavior = behavior ?? throw new ArgumentNullException(nameof(behavior));
        _onModeChanged = onModeChanged;
    }

    public RageMode Current { get; private set; } = RageMode.None;
    public bool IsActive => Current != RageMode.None;

    public void Update(RageContext context, double deltaSeconds)
    {
        switch (Current)
        {
            case RageMode.None:
                if (_behavior.CanEnterRage(context)) EnterRage(context);
                break;

            case RageMode.Rage:
                if (_behavior.ShouldExit(context)) Exit(context);
                else if (context.ManualSuperRageRequested || _behavior.CanEnterSuperRage(context))
                    EnterSuperRage(context);
                else
                    _behavior.Tick(deltaSeconds, context);
                break;

            case RageMode.SuperRage:
                if (_behavior.ShouldExit(context)) Exit(context);
                else _behavior.Tick(deltaSeconds, context);
                break;
        }
    }

    public void Reset(ResetReason reason)
    {
        if (Current == RageMode.None) return;
        var previous = Current;
        Current = RageMode.None;
        _behavior.OnExit(previous, default!);
        _onModeChanged?.Invoke(Current);
    }

    private void EnterRage(RageContext context)
    {
        Current = RageMode.Rage;
        _behavior.OnEnterRage(context);
        _onModeChanged?.Invoke(Current);
    }

    private void EnterSuperRage(RageContext context)
    {
        Current = RageMode.SuperRage;
        _behavior.OnEnterSuperRage(context);
        _onModeChanged?.Invoke(Current);
    }

    private void Exit(RageContext context)
    {
        var previous = Current;
        Current = RageMode.None;
        _behavior.OnExit(previous, context);
        _onModeChanged?.Invoke(Current);
    }
}
