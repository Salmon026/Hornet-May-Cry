using System;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Rage;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 亡怒图标驱动：消费 RageFeature 的 RageSnapshot；
/// 普通亡怒（1 滴血生效）显示 0/1，超级亡怒/亡怒plus 显示 1/1，未进入亡怒隐藏。
/// </summary>
public sealed class RageStatusDriver : IDisposable
{
    public const string IconKey = "rage.fury";
    public const string IconOwner = "rage";

    private readonly RageFeature _rage;
    private readonly StatusIconLedger _ledger;
    private bool _started;

    public RageStatusDriver(RageFeature rage, StatusIconLedger ledger)
    {
        _rage = rage ?? throw new ArgumentNullException(nameof(rage));
        _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
    }

    public void Start()
    {
        if (_started) return;
        _started = true;
        _rage.Changed += OnChanged;
        OnChanged(_rage.Snapshot);
    }

    public void Dispose()
    {
        if (!_started) return;
        _started = false;
        _rage.Changed -= OnChanged;
        _ledger.Set(IconKey, IconOwner, 0);
        _ledger.SetVisible(IconKey, IconOwner, false);
    }

    private void OnChanged(RageSnapshot snapshot)
    {
        var active = snapshot.Mode != RageMode.None;
        _ledger.SetVisible(IconKey, IconOwner, active);
        _ledger.Set(IconKey, IconOwner, snapshot.Mode == RageMode.SuperRage ? 1 : 0);
    }
}
