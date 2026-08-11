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
/// 治疗缺口在 GameEventPatches 的 AddHealth Prefix 中捕获并随 HealEvent 携带，
/// 不再维护请求/结算配对队列，避免被拦截治疗导致错位。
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
        _handledChargedAttacks.Clear();
    }

    private void OnHealRequested(HealEvent e)
    {
        if (e.Requested <= 0) return;
        UpdateBeastEnhancementState();
    }

    private void OnHealResolved(HealEvent e)
    {
        if (e.Requested <= 0) return;
        var applied = e.Applied > 0 ? e.Applied : e.Requested;
        var beastEnhanced = UpdateBeastEnhancementState();
        var result = _service.HandleHeal(new HealContext(
            applied,
            Math.Max(0, e.MissingWhiteHealth),
            e.SourceTag,
            _classify(e.SourceTag),
            IsBeastCrest(_game.CurrentCrestId),
            IsWitchCrest(_game.CurrentCrestId),
            _isSyringeEquipped(),
            beastEnhanced));
        _log.LogInfo(
            $"[MarkedHealth][probe] heal resolved: requested={e.Requested} applied={applied} " +
            $"missingWhite={e.MissingWhiteHealth} white={result.WhiteHealthApplied} " +
            $"overflow={result.Overflow} converted={result.ConvertedUnits} kind={result.ConvertedTo ?? "none"} " +
            $"crest={_game.CurrentCrestId} source={_classify(e.SourceTag)}");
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

        if (nowCustom)
        {
            var previousBlue = _service.Snapshot.Blue;
            _service.SetHealthBlueForEntry(previousBlue);
            _log.LogInfo(
                $"[MarkedHealth][probe] entered Beast/Witch: crest={e.Current} " +
                $"blue={previousBlue} -> {_service.Snapshot.Blue} (tint applied).");
        }
        else if (wasCustom)
        {
            _log.LogInfo(
                $"[MarkedHealth][probe] left Beast/Witch: crest={e.Current} " +
                $"keeps blue={_service.Snapshot.Blue} (tint reverts to vanilla blue).");
        }

        _log.LogDebug($"[MarkedHealth] crest switch {e.Previous} -> {e.Current}; beast quota reset.");
    }

    private void OnBenchRested()
    {
        _service.OnBenchRested();
        _log.LogInfo("[MarkedHealth][probe] bench rest; beast quota reset (vanilla blue health handled by game).");
    }

    private void OnPlayerDied()
    {
        _service.OnPlayerDied();
        _log.LogInfo("[MarkedHealth][probe] player died; beast quota reset (vanilla blue health cleared by game).");
    }

    private void OnSceneChanged(string scene) => _service.OnSceneChanged();

    public static bool IsBeastCrest(string crestId) =>
        string.Equals(crestId, "Warrior", StringComparison.OrdinalIgnoreCase);

    public static bool IsWitchCrest(string crestId) =>
        string.Equals(crestId, "Witch", StringComparison.OrdinalIgnoreCase);
}
