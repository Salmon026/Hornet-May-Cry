using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 野兽黑暗收割：强化剩余时间 -> 格数（向上取整，上限随强化持续时间实时变化）；
/// 图标只在计时进行时显示；击杀延长强化 4 秒。
/// 数据源为游戏 `HeroController.WarriorState.RageEffectTimeLeft`（E1 反编译）。
/// </summary>
public sealed class BeastEnhancementDriver : IDisposable
{
    public const string IconKey = "beast.enhancement";
    public const string IconOwner = "beast";

    private readonly StatusIconLedger _ledger;
    private readonly PassiveGate _gate;
    private readonly Func<float> _remainingSeconds;
    private readonly Action<float> _addDuration;
    private readonly int _max;
    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private bool _started;
    private bool _active;
    private int _displayMax;

    public BeastEnhancementDriver(
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        Func<float> remainingSeconds,
        Action<float> addDuration,
        PassiveGate gate,
        int max = 24)
    {
        _log = log;
        _events = events;
        _ledger = ledger;
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _remainingSeconds = remainingSeconds;
        _addDuration = addDuration;
        _max = max;
        _gate.ActiveChanged += OnGateChanged;
    }

    public void Start()
    {
        if (_started) return;
        _started = true;
        _events.EnemyKilled += OnEnemyKilled;
        OnGateChanged(_gate.IsActive);
    }

    public void Dispose()
    {
        _started = false;
        _events.EnemyKilled -= OnEnemyKilled;
        _gate.ActiveChanged -= OnGateChanged;
    }

    public void Tick()
    {
        if (!_active)
        {
            _displayMax = 0;
            _ledger.Set(IconKey, IconOwner, 0);
            _ledger.SetVisible(IconKey, IconOwner, false);
            return;
        }

        float remaining;
        try
        {
            remaining = Math.Max(0f, _remainingSeconds());
        }
        catch (Exception)
        {
            remaining = 0f;
        }

        var ticks = (int)Math.Ceiling(remaining);
        if (ticks > _displayMax) _displayMax = ticks;
        var max = Math.Max(1, Math.Min(_max, _displayMax));
        _ledger.SetMax(IconKey, IconOwner, max);
        _ledger.Set(IconKey, IconOwner, Math.Min(max, ticks));
        _ledger.SetVisible(IconKey, IconOwner, remaining > 0f);
    }

    private void OnEnemyKilled(EnemyKilledEvent e)
    {
        if (!_started || !_active) return;
        float remaining;
        try
        {
            remaining = Math.Max(0f, _remainingSeconds());
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[BeastEnhancement] duration query failed: {ex.Message}");
            return;
        }
        if (remaining <= 0f) return;

        try
        {
            _addDuration(4f);
            _log.LogDebug("[BeastEnhancement] enemy killed; enhancement duration +4s.");
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[BeastEnhancement] add duration failed: {ex.Message}");
        }
    }

    private void OnGateChanged(bool active)
    {
        _active = active;
        if (!active)
        {
            _displayMax = 0;
            _ledger.Set(IconKey, IconOwner, 0);
            _ledger.SetVisible(IconKey, IconOwner, false);
        }
    }
}
