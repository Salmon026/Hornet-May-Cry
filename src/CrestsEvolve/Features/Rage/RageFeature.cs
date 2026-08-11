using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;
using CrestsEvolve.GameInterop;

namespace CrestsEvolve.Features.Rage;

/// <summary>
/// 亡怒系统唯一所有者：订阅统一事件、驱动 RageStateMachine、向 UI/纹章模块发布 RageSnapshot。
/// 不直接访问游戏类型；血量/标记血/层数来源由外部注入。
/// </summary>
public sealed class RageFeature : IDisposable
{
    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly IGameApi _game;
    private readonly RageBehaviorRegistry _behaviors;
    private readonly RageBalanceOptions _options;
    private readonly Func<bool> _hasFracturedMask;
    private readonly Func<bool> _hasBlueHealth;
    private readonly Func<int> _currentStacks;
    private readonly Func<bool> _isEnhancing;
    private readonly Func<bool> _isRageToolEquipped;
    private readonly Func<HealEvent, bool> _healInterceptor;
    private RageStateMachine _machine;
    private RageSnapshot _lastSnapshot;
    private bool _manualRequested;
    private bool _started;
    private readonly bool _enabled;
    private int _lastMaxHealth = -1;
    private RageMode _lastMode = RageMode.None;
    private bool _maxHealthProjected;
    private bool _rageToolGateActive = true;

    public RageFeature(
        ManualLogSource log,
        GameEventHub events,
        IGameApi game,
        RageBehaviorRegistry behaviors,
        RageBalanceOptions options,
        Func<bool>? hasFracturedMask = null,
        Func<bool>? hasBlueHealth = null,
        Func<int>? currentStacks = null,
        Func<bool>? isEnhancing = null,
        Func<bool>? isRageToolEquipped = null)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        _game = game ?? throw new ArgumentNullException(nameof(game));
        _behaviors = behaviors ?? throw new ArgumentNullException(nameof(behaviors));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _enabled = options.Enabled;
        _hasFracturedMask = hasFracturedMask ?? (() => false);
        _hasBlueHealth = hasBlueHealth ?? (() => false);
        _currentStacks = currentStacks ?? (() => 0);
        _isEnhancing = isEnhancing ?? (() => false);
        _isRageToolEquipped = isRageToolEquipped ?? (() => true);
        _healInterceptor = OnHealIntercept;

        var behavior = behaviors.Get(game.CurrentCrestId) ?? new DefaultRageBehavior(options);
        _machine = new RageStateMachine(behavior, OnModeChanged);
        _lastSnapshot = _machine.Snapshot;
    }

    public event Action<RageSnapshot>? Changed;

    public RageMode CurrentMode => _machine.Current;
    public RageSnapshot Snapshot => _machine.Snapshot;

    public void Start()
    {
        if (_started) return;
        if (!_enabled)
        {
            _log.LogInfo("[Rage] disabled by configuration (Rage.Enabled=false).");
            return;
        }
        _started = true;
        _events.CrestChanged += OnCrestChanged;
        _events.PlayerDamageAfter += OnPlayerDamaged;
        _events.HealResolved += OnHealResolved;
        _events.EnemyDamageResolved += OnEnemyDamageResolved;
        _events.BenchRested += OnBenchRested;
        _events.PlayerDied += OnPlayerDied;
        _events.SceneChanged += OnSceneChanged;
        _events.ToolEquipsChanged += OnToolEquipsChanged;
        _events.HealInterceptor = _healInterceptor;
        _rageToolGateActive = SafeRageToolEquipped();
        Refresh();
    }

    /// <summary>由输入桥（RageInputSource）设置，仅当帧内被消费一次。</summary>
    public void SetManualSuperRageRequested(bool requested) => _manualRequested = requested;

    public void Tick(double deltaSeconds)
    {
        if (!_enabled) return;
        Refresh(deltaSeconds);
        _manualRequested = false;
    }

    public void Dispose()
    {
        if (!_started) return;
        _started = false;
        _events.CrestChanged -= OnCrestChanged;
        _events.PlayerDamageAfter -= OnPlayerDamaged;
        _events.HealResolved -= OnHealResolved;
        _events.EnemyDamageResolved -= OnEnemyDamageResolved;
        _events.BenchRested -= OnBenchRested;
        _events.PlayerDied -= OnPlayerDied;
        _events.SceneChanged -= OnSceneChanged;
        _events.ToolEquipsChanged -= OnToolEquipsChanged;
        if (ReferenceEquals(_events.HealInterceptor, _healInterceptor))
        {
            _events.HealInterceptor = null;
        }
        _machine.Reset(ResetReason.Died);
        RestoreMaxHealth();
        PublishIfChanged();
    }

    private bool OnHealIntercept(HealEvent heal)
    {
        var context = BuildContext();
        var decision = _machine.HandleHealRequest(
            context,
            new RageHealRequest(heal.Requested, heal.SourceTag));

        if (decision == RageHealDecision.RefreshSuperRage)
        {
            _log.LogDebug($"[Rage] heal consumed to refresh super rage duration (amount={heal.Requested}).");
        }
        else if (decision == RageHealDecision.ExitSuperRage)
        {
            _log.LogDebug($"[Rage] heal consumed to exit super rage (amount={heal.Requested}).");
        }

        Refresh();
        return decision != RageHealDecision.Allow;
    }

    private void OnCrestChanged(CrestChangedEvent e)
    {
        if (_machine.Current == RageMode.SuperRage)
        {
            // 0.45.0：亡怒plus 只在死亡或脱下亡者之怒时退出，换纹章不重置。
            Refresh();
            return;
        }
        var behavior = _behaviors.Get(e.Current) ?? new DefaultRageBehavior(_options);
        if (!string.Equals(behavior.CrestId, _machine.BehaviorCrestId, StringComparison.OrdinalIgnoreCase))
        {
            // 默认生命周期在换纹章时清空；未来“切换纹章不退出”的纹章需要在此迁移状态而非重建。
            _machine.Reset(ResetReason.CrestSwitch);
            RestoreMaxHealth();
            _machine = new RageStateMachine(behavior, OnModeChanged);
            _log.LogInfo($"[Rage] behavior switched to '{behavior.CrestId}' for crest '{e.Current}'.");
        }
        Refresh();
    }

    private void OnPlayerDamaged(PlayerDamageEvent e)
    {
        if (e.Cancelled) return;
        _machine.HandlePlayerDamaged(
            BuildContext(),
            new RageDamageEvent(e.MaskDamage, e.SourceTag));
        Refresh();
    }

    private void OnHealResolved(HealEvent e) => Refresh();

    private void OnEnemyDamageResolved(AttackEvent e)
    {
        if (!e.IsHeroDamage || e.IsAdditionalDamage) return;
        if (_machine.Current != RageMode.SuperRage) return;
        _machine.OnAttackResolved(BuildContext());
        Refresh();
    }

    private void OnBenchRested()
    {
        if (_machine.Current == RageMode.SuperRage) return;
        Reset(ResetReason.BenchRested);
    }
    private void OnPlayerDied() => Reset(ResetReason.Died);
    private void OnSceneChanged(string scene)
    {
        if (_machine.Current == RageMode.SuperRage) return;
        Reset(ResetReason.SceneChanged);
    }

    private void OnToolEquipsChanged()
    {
        _rageToolGateActive = SafeRageToolEquipped();
        if (_rageToolGateActive)
        {
            Refresh();
        }
        else
        {
            Reset(ResetReason.ToolGate);
        }
    }

    private bool SafeRageToolEquipped()
    {
        try
        {
            return _isRageToolEquipped();
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[Rage] rage-tool gate query failed: {ex.Message}");
            return false;
        }
    }

    private void Reset(ResetReason reason)
    {
        _machine.Reset(reason);
        RestoreMaxHealth();
        Refresh();
    }

    private void Refresh(double deltaSeconds = 0)
    {
        // HUN-022：手动 上 + 治疗 且当前血量为 1 时，先把血量上限投影为 1 再进入超级亡怒。
        if (_manualRequested)
        {
            var manualContext = BuildContext();
            if (_machine.Current != RageMode.Rage || !RageRules.IsOneMask(manualContext))
            {
                // 0.45.0：进入条件放宽为“亡怒状态下（1 滴血）按上+治疗”。
                _manualRequested = false;
            }
        }
        if (_manualRequested && _game.CurrentHealth <= 1)
        {
            _game.SetTemporaryMaxHealth(1);
            _maxHealthProjected = true;
        }

        var context = BuildContext();
        var before = _machine.Current;
        _machine.Update(context, deltaSeconds);
        _lastMaxHealth = context.MaxHealth;

        // 一帧内收敛（None -> Rage -> SuperRage / 退出），后续调用不重复扣时。
        for (var i = 0; i < 3 && _machine.Current != before; i++)
        {
            before = _machine.Current;
            _machine.Update(context, 0);
        }
        PublishIfChanged();
    }

    private RageContext BuildContext()
    {
        var maxHealth = Math.Max(1, _game.MaxHealth);
        var maxHealthChanged = maxHealth != _lastMaxHealth;
        return new RageContext(
            Health: _game.CurrentHealth,
            MaxHealth: maxHealth,
            HasFracturedMask: _hasFracturedMask(),
            HasBlueHealth: _hasBlueHealth(),
            CurrentStacks: _currentStacks(),
            IsEnhancing: _isEnhancing(),
            ManualSuperRageRequested: _manualRequested,
            MaxHealthChanged: maxHealthChanged,
            RageToolGateActive: _rageToolGateActive);
    }

    private void OnModeChanged(RageMode mode)
    {
        if (_lastMode == RageMode.SuperRage && mode != RageMode.SuperRage)
        {
            RestoreMaxHealth();
        }
        _lastMode = mode;
        _log.LogInfo($"[Rage] mode changed: {mode} (crest={_machine.BehaviorCrestId})");
    }

    private void RestoreMaxHealth()
    {
        if (!_maxHealthProjected) return;
        _game.SetTemporaryMaxHealth(null);
        _maxHealthProjected = false;
    }

    private void PublishIfChanged()
    {
        var snapshot = _machine.Snapshot;
        if (snapshot == _lastSnapshot) return;
        _lastSnapshot = snapshot;
        Changed?.Invoke(snapshot);
    }
}
