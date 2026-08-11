using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Health;
using CrestsEvolve.GameInterop;

namespace CrestsEvolve.Features.Health;

/// <summary>
/// 标记血运行接线：把游戏治疗/伤害/生命周期事件转成 MarkedHealthService 的调用。
/// 生质液瓶佩戴与治疗来源分类通过注入的函数/桥接提供，不在本层猜游戏 Key。
/// </summary>
public sealed class MarkedHealthFeature : IDisposable
{
    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly MarkedHealthService _service;
    private readonly IGameApi _game;
    private readonly Func<string, HealSourceKind> _classify;
    private readonly Func<bool> _isSyringeEquipped;
    private readonly Func<bool> _isBeastEnhancementActive;
    private readonly Queue<PendingHeal> _pendingHeals = new();
    private readonly HashSet<long> _handledChargedAttacks = new();
    private bool _lastBeastEnhancementActive;

    public MarkedHealthFeature(
        ManualLogSource log,
        GameEventHub events,
        MarkedHealthService service,
        IGameApi game,
        Func<string, HealSourceKind> classify,
        Func<bool> isSyringeEquipped,
        Func<bool> isBeastEnhancementActive)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _game = game ?? throw new ArgumentNullException(nameof(game));
        _classify = classify ?? throw new ArgumentNullException(nameof(classify));
        _isSyringeEquipped = isSyringeEquipped ?? throw new ArgumentNullException(nameof(isSyringeEquipped));
        _isBeastEnhancementActive = isBeastEnhancementActive ?? throw new ArgumentNullException(nameof(isBeastEnhancementActive));
    }

    public MarkedHealthSnapshot Snapshot => _service.Snapshot;

    public void Start()
    {
        _events.HealRequested += OnHealRequested;
        _events.HealResolved += OnHealResolved;
        _events.EnemyDamageResolved += OnEnemyDamageResolved;
        _events.CrestChanged += OnCrestChanged;
        _events.BenchRested += OnBenchRested;
        _events.PlayerDied += OnPlayerDied;
        _events.SceneChanged += OnSceneChanged;
    }

    public void Dispose()
    {
        _events.HealRequested -= OnHealRequested;
        _events.HealResolved -= OnHealResolved;
        _events.EnemyDamageResolved -= OnEnemyDamageResolved;
        _events.CrestChanged -= OnCrestChanged;
        _events.BenchRested -= OnBenchRested;
        _events.PlayerDied -= OnPlayerDied;
        _events.SceneChanged -= OnSceneChanged;
        _pendingHeals.Clear();
        _handledChargedAttacks.Clear();
    }

    private void OnHealRequested(HealEvent e)
    {
        if (e.Requested <= 0) return;
        var beastEnhanced = UpdateBeastEnhancementState();
        _pendingHeals.Enqueue(new PendingHeal(
            e.Requested,
            Math.Max(0, _game.MaxHealth - _game.CurrentHealth),
            e.SourceTag,
            _classify(e.SourceTag),
            IsBeastCrest(_game.CurrentCrestId),
            IsWitchCrest(_game.CurrentCrestId),
            _isSyringeEquipped(),
            beastEnhanced));
        while (_pendingHeals.Count > 16) _pendingHeals.Dequeue();
    }

    private void OnHealResolved(HealEvent e)
    {
        if (_pendingHeals.Count == 0) return;
        var pending = _pendingHeals.Dequeue();
        var applied = e.Applied > 0 ? e.Applied : e.Requested;
        var result = _service.HandleHeal(new HealContext(
            applied,
            pending.MissingWhiteHealth,
            pending.SourceTag,
            pending.SourceKind,
            pending.BeastCrest,
            pending.WitchCrest,
            pending.SyringeEquipped,
            pending.BeastEnhancement));
        if (result.ConvertedUnits > 0)
        {
            _log.LogDebug(
                $"[MarkedHealth] overflow converted: source={pending.SourceKind} " +
                $"overflow={result.Overflow} converted={result.ConvertedUnits} kind={result.ConvertedTo}");
        }
    }

    private void OnEnemyDamageResolved(AttackEvent e)
    {
        if (!e.IsHeroDamage || e.Kind != AttackKind.Charge) return;
        if (e.HitIndex != 0) return; // 一次蓄力攻击只按首段判定一次（待探针确认）
        if (!UpdateBeastEnhancementState()) return;
        if (!_service.IsBeastChargedAttackAllowedAtQuota()) return;
        if (!_handledChargedAttacks.Add(e.AttackId)) return;
        TrimChargedSet();

        if (_game.TryHeal(1, "beast.charged-attack-quota-heal"))
        {
            _log.LogInfo("[MarkedHealth] beast charged attack healed 1 mask at enhancement heal quota (BEA-003).");
        }
    }

    private void TrimChargedSet()
    {
        if (_handledChargedAttacks.Count <= 64) return;
        var oldest = _handledChargedAttacks.First();
        _handledChargedAttacks.Remove(oldest);
    }

    private bool UpdateBeastEnhancementState()
    {
        var active = _isBeastEnhancementActive();
        if (active && !_lastBeastEnhancementActive)
        {
            _service.BeastTracker.Reset();
            _log.LogDebug("[MarkedHealth] beast enhancement entered; heal quota reset.");
        }
        _lastBeastEnhancementActive = active;
        return active;
    }

    private void OnCrestChanged(CrestChangedEvent e)
    {
        _service.OnCrestSwitch();
        var wasCustom = IsBeastCrest(e.Previous) || IsWitchCrest(e.Previous);
        var nowCustom = IsBeastCrest(e.Current) || IsWitchCrest(e.Current);
        var previousBlue = _service.Snapshot.Blue;

        if (wasCustom && !nowCustom)
        {
            _game.ClearBlueHealth("marked.leave");
            _game.AddBlueHealth(8, "marked.leave");
            _log.LogDebug("[MarkedHealth] left Beast/Witch; blue health set to 8.");
        }
        else if (!wasCustom && nowCustom)
        {
            _game.ClearBlueHealth("marked.enter");
            _service.SetHealthBlueForEntry(previousBlue);
            _log.LogDebug($"[MarkedHealth] entered Beast/Witch; converted {previousBlue} blue health to marked.");
        }
        else if (wasCustom && nowCustom)
        {
            _service.SetHealthBlueForEntry(previousBlue);
            _log.LogDebug("[MarkedHealth] Beast<->Witch switch; recolored same marked count.");
        }

        _log.LogDebug($"[MarkedHealth] crest switch {e.Previous} -> {e.Current}; beast quota reset.");
    }

    private void OnBenchRested()
    {
        _service.OnBenchRested();
        _log.LogDebug("[MarkedHealth] bench rest; beast quota reset (vanilla blue health handled by game).");
    }

    private void OnPlayerDied()
    {
        _service.OnPlayerDied();
        _log.LogDebug("[MarkedHealth] player died; beast quota reset (vanilla blue health cleared by game).");
    }

    private void OnSceneChanged(string scene) => _service.OnSceneChanged();

    public static bool IsBeastCrest(string crestId) =>
        string.Equals(crestId, "Warrior", StringComparison.OrdinalIgnoreCase);

    public static bool IsWitchCrest(string crestId) =>
        string.Equals(crestId, "Witch", StringComparison.OrdinalIgnoreCase);

    private sealed record PendingHeal(
        int Requested,
        int MissingWhiteHealth,
        string SourceTag,
        HealSourceKind SourceKind,
        bool BeastCrest,
        bool WitchCrest,
        bool SyringeEquipped,
        bool BeastEnhancement);
}
