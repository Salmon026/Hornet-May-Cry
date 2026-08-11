using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;

namespace CrestsEvolve.Core.Events;

public sealed class GameEventHub
{
    private readonly ManualLogSource _log;
    private readonly bool _trace;

    public GameEventHub(ManualLogSource log, bool trace)
    {
        _log = log;
        _trace = trace;
    }

    public event Action<AttackEvent>? AttackResolved;
    public event Action<AttackEvent>? EnemyDamageResolved;
    public event Action<PlayerDamageEvent>? PlayerDamageBefore;
    public event Action<PlayerDamageEvent>? PlayerDamageAfter;
    public event Action<HealEvent>? HealRequested;
    public event Action<HealEvent>? HealResolved;
    public event Action<ResourceEvent>? SilkChanged;
    public event Action<CrestChangedEvent>? CrestChanged;
    public event Action<EnemyKilledEvent>? EnemyKilled;
    public event Action? SpellKilled;
    public event Action<SkillUseEvent>? SkillUsed;
    public event Action? AttackStarted;
    public event Action? Parried;
    public event Action? DashStarted;
    public event Action? BindCompleted;
    public event Action? ToolEquipsChanged;
    public event Action<ToolUsedEvent>? ToolUsed;
    public event Action? BenchRested;
    public event Action? PlayerDied;
    public event Action<string>? SceneChanged;

    /// <summary>
    /// 治疗拦截通道（单一所有者，供亡怒等系统在治疗生效前消费本次治疗）。
    /// 返回 true 表示本次 AddHealth 被消费，游戏原版治疗不再执行。
    /// </summary>
    public Func<HealEvent, bool>? HealInterceptor { get; set; }

    public void Publish(AttackEvent e) { Trace(nameof(AttackResolved), e); AttackResolved?.Invoke(e); }
    public void PublishEnemyDamageResolved(AttackEvent e) { Trace(nameof(EnemyDamageResolved), e); EnemyDamageResolved?.Invoke(e); }
    public void PublishBefore(PlayerDamageEvent e) { Trace(nameof(PlayerDamageBefore), e); PlayerDamageBefore?.Invoke(e); }
    public void PublishAfter(PlayerDamageEvent e) { Trace(nameof(PlayerDamageAfter), e); PlayerDamageAfter?.Invoke(e); }
    public void PublishRequested(HealEvent e) { Trace(nameof(HealRequested), e); HealRequested?.Invoke(e); }
    public void PublishResolved(HealEvent e) { Trace(nameof(HealResolved), e); HealResolved?.Invoke(e); }
    public void Publish(ResourceEvent e) { Trace(nameof(SilkChanged), e); SilkChanged?.Invoke(e); }
    public void Publish(CrestChangedEvent e) { Trace(nameof(CrestChanged), e); CrestChanged?.Invoke(e); }
    public void Publish(EnemyKilledEvent e) { Trace(nameof(EnemyKilled), e); EnemyKilled?.Invoke(e); }
    public void PublishSpellKilled() { Trace(nameof(SpellKilled), ""); SpellKilled?.Invoke(); }
    public void Publish(SkillUseEvent e) { Trace(nameof(SkillUsed), e); SkillUsed?.Invoke(e); }
    public void PublishAttackStarted() { Trace(nameof(AttackStarted), ""); AttackStarted?.Invoke(); }
    public void PublishParried() { Trace(nameof(Parried), ""); Parried?.Invoke(); }
    public void PublishDashStarted() { Trace(nameof(DashStarted), ""); DashStarted?.Invoke(); }
    public void PublishBindCompleted() { Trace(nameof(BindCompleted), ""); BindCompleted?.Invoke(); }
    public void PublishToolEquipsChanged() { Trace(nameof(ToolEquipsChanged), ""); ToolEquipsChanged?.Invoke(); }
    public void PublishToolUsed(ToolUsedEvent e) { Trace(nameof(ToolUsed), e); ToolUsed?.Invoke(e); }
    public void PublishBenchRested() { Trace(nameof(BenchRested), ""); BenchRested?.Invoke(); }
    public void PublishPlayerDied() { Trace(nameof(PlayerDied), ""); PlayerDied?.Invoke(); }
    public void PublishSceneChanged(string scene) { Trace(nameof(SceneChanged), scene); SceneChanged?.Invoke(scene); }

    public bool InterceptHeal(HealEvent heal) => HealInterceptor?.Invoke(heal) ?? false;

    private void Trace(string name, object value)
    {
        if (_trace) _log.LogDebug($"[Event] {name}: {value}");
    }
}

public sealed record PlayerDamageEvent(int MaskDamage, string SourceTag, bool Cancelled = false);
public sealed record HealEvent(int Requested, int Applied, string SourceTag, int MissingWhiteHealth = 0);
public sealed record ResourceEvent(int Previous, int Current, int Delta, string Reason);
public sealed record CrestChangedEvent(string Previous, string Current);
public sealed record EnemyKilledEvent(int EnemyInstanceId, string EnemyName);
public sealed record SkillUseEvent(string SourceTag, string? ToolId = null);
public sealed record ToolUsedEvent(string ToolName, string Binding);
