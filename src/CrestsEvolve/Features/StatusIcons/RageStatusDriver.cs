using System;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Rage;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 亡怒图标驱动：消费 RageFeature 的 RageSnapshot，亡怒/超级亡怒时图标 1/1，其余 0/1。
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
    }

    private void OnChanged(RageSnapshot snapshot) =>
        _ledger.Set(IconKey, IconOwner, snapshot.Mode == RageMode.None ? 0 : 1);
}
