using System;
using System.Collections.Generic;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 当前纹章被动图标显隐：切换纹章时只显示当前纹章对应的被动图标。
/// </summary>
public sealed class CrestPassiveIconDriver : IDisposable
{
    private readonly GameEventHub _events;
    private readonly StatusIconLedger _ledger;
    private readonly IReadOnlyDictionary<string, IReadOnlyList<(string Key, string Owner)>> _targets;
    private readonly Func<string> _currentCrestId;
    private readonly Func<bool> _isPassiveToolEquipped;

    public CrestPassiveIconDriver(
        GameEventHub events,
        StatusIconLedger ledger,
        IReadOnlyDictionary<string, IReadOnlyList<(string Key, string Owner)>> targets,
        Func<string> currentCrestId,
        Func<bool> isPassiveToolEquipped)
    {
        _events = events;
        _ledger = ledger;
        _targets = targets;
        _currentCrestId = currentCrestId;
        _isPassiveToolEquipped = isPassiveToolEquipped ?? throw new ArgumentNullException(nameof(isPassiveToolEquipped));
    }

    public void Start(string currentCrestId)
    {
        _events.CrestChanged += OnCrestChanged;
        _events.SceneChanged += OnSceneChanged;
        _events.ToolEquipsChanged += OnToolEquipsChanged;
        Apply(currentCrestId);
    }

    public void Dispose()
    {
        _events.CrestChanged -= OnCrestChanged;
        _events.SceneChanged -= OnSceneChanged;
        _events.ToolEquipsChanged -= OnToolEquipsChanged;
    }

    private void OnCrestChanged(CrestChangedEvent e) => Apply(e.Current);
    private void OnSceneChanged(string scene) => Apply(_currentCrestId());
    private void OnToolEquipsChanged() => Apply(_currentCrestId());

    private void Apply(string crestId)
    {
        if (!_isPassiveToolEquipped())
        {
            foreach (var pair in _targets)
            {
                foreach (var icon in pair.Value)
                {
                    if (_ledger.IsRegistered(icon.Key))
                        _ledger.SetVisible(icon.Key, icon.Owner, false);
                }
            }
            return;
        }

        foreach (var pair in _targets)
        {
            foreach (var icon in pair.Value)
            {
                if (!_ledger.IsRegistered(icon.Key)) continue;
                var visible = string.Equals(pair.Key, crestId, StringComparison.OrdinalIgnoreCase);
                _ledger.SetVisible(icon.Key, icon.Owner, visible);
            }
        }
    }
}
