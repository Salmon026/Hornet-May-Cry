using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.State;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;

namespace CrestsEvolve.Features.Passives;

/// <summary>
/// 猎手连击（征服者）：平A击中 +1，每 5 秒无平A伤害 -1、之后每 5 秒 -1，平A刷新衰减 CD；
/// 仅换纹章、卸载 Ionia、死亡清零。满 12 层奖励由 HunterToolLevelProjection 消费。
/// 原版专注状态由 HunterVanillaComboPreserver 保护，层数归 0 后才放行清空。
/// </summary>
public sealed class HunterComboDriver : IDisposable
{
    public const string IconKey = "hunter.conqueror";
    public const string IconOwner = "hunter";

    private readonly GameEventHub _events;
    private readonly StatusIconLedger _ledger;
    private readonly PassiveGate _gate;
    private readonly DecayingStackCounter _combo;
    private bool _active;

    public HunterComboDriver(
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        PassiveGate gate,
        int max = 12)
    {
        _events = events;
        _ledger = ledger;
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _combo = new DecayingStackCounter(clock, max, 5.0, 5.0);
        _combo.Changed += count =>
        {
            if (_active && _ledger.IsRegistered(IconKey)) _ledger.Set(IconKey, IconOwner, count);
            LayerCountChanged?.Invoke(count);
        };
        _gate.ActiveChanged += OnGateChanged;
    }

    public event Action<int>? LayerCountChanged;
    public int LayerCount => _combo.Count;

    public void Start(string currentCrestId)
    {
        _events.AttackResolved += OnAttack;
        _events.PlayerDied += OnLifecycleReset;
        OnGateChanged(_gate.IsActive);
    }

    public void Tick() => _combo.Tick();

    public void Dispose()
    {
        _events.AttackResolved -= OnAttack;
        _events.PlayerDied -= OnLifecycleReset;
        _gate.ActiveChanged -= OnGateChanged;
        _combo.Clear();
    }

    public void Reset()
    {
        _combo.Clear();
        _combo.SetFloor(0);
        if (_ledger.IsRegistered(IconKey)) _ledger.Set(IconKey, IconOwner, 0);
    }

    /// <summary>亡怒最低层数（HUN-021）：低于下限时立即抬升，递减不会低于下限。</summary>
    public void ForceMinimum(int minimum) => _combo.SetFloor(minimum);

    private void OnAttack(AttackEvent e)
    {
        if (!_active || e.IsAdditionalDamage || e.Kind != AttackKind.Normal) return;
        _combo.Add(1);
    }

    private void OnGateChanged(bool active)
    {
        _active = active;
        if (!active) Reset();
    }

    private void OnLifecycleReset() => Reset();
}
