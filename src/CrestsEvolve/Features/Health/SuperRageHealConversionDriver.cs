using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Health;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;
using CrestsEvolve.Features.Rage;

namespace CrestsEvolve.Features.Health;

/// <summary>
/// 亡怒plus 治疗转换唯一接线：
/// - 野兽超级亡怒：回血按 3:1 累计为碎面甲修复次数，缚丝完成 +1；
/// - 女巫超级亡怒：回血按 2:1 累计为蓝血（上限 99）；
/// 退出超级亡怒时清空累计。治疗本身由 RageFeature 拦截（RageHealDecision.Consume）吞掉。
/// </summary>
public sealed class SuperRageHealConversionDriver : IDisposable
{
    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly MarkedHealthService _service;
    private readonly RageFeature _rage;
    private bool _started;

    public SuperRageHealConversionDriver(
        ManualLogSource log,
        GameEventHub events,
        MarkedHealthService service,
        RageFeature rage)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _rage = rage ?? throw new ArgumentNullException(nameof(rage));
    }

    public void Start()
    {
        if (_started) return;
        _started = true;
        _events.HealRequested += OnHealRequested;
        _events.BindCompleted += OnBindCompleted;
        _rage.Changed += OnRageChanged;
        OnRageChanged(_rage.Snapshot);
    }

    public void Dispose()
    {
        if (!_started) return;
        _started = false;
        _events.HealRequested -= OnHealRequested;
        _events.BindCompleted -= OnBindCompleted;
        _rage.Changed -= OnRageChanged;
        _service.ResetSuperRageConversion();
    }

    private void OnHealRequested(HealEvent e)
    {
        if (e.Requested <= 0) return;
        var snapshot = _rage.Snapshot;
        if (snapshot.Mode != RageMode.SuperRage) return;

        if (IsCrest(snapshot, "warrior"))
        {
            _service.HandleBeastSuperRageHeal(e.Requested);
            _log.LogDebug($"[SuperRageHeal] beast converted {e.Requested} heal to shard repairs.");
        }
        if (IsCrest(snapshot, "witch"))
        {
            _service.HandleWitchSuperRageHeal(e.Requested);
            _log.LogDebug($"[SuperRageHeal] witch converted {e.Requested} heal to blue health.");
        }
    }

    private void OnBindCompleted()
    {
        var snapshot = _rage.Snapshot;
        if (snapshot.Mode != RageMode.SuperRage) return;
        if (!IsCrest(snapshot, "warrior")) return;
        _service.GrantBeastSuperRageRepair(1);
        _log.LogDebug("[SuperRageHeal] beast bind completed; +1 shard repair.");
    }

    private void OnRageChanged(RageSnapshot snapshot)
    {
        if (snapshot.Mode != RageMode.SuperRage)
        {
            _service.ResetSuperRageConversion();
        }
    }

    private static bool IsCrest(RageSnapshot snapshot, string crestId) =>
        string.Equals(snapshot.BehaviorCrestId, crestId, StringComparison.OrdinalIgnoreCase);
}
