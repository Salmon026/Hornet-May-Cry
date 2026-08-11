using System;
using System.Collections.Generic;
using System.Linq;

namespace CrestsEvolve.Features.Passives;

/// <summary>
/// 被动门控：功能由被动提供，纹章在这里作为门控条件。
/// 每个被动声明一组可接受的游戏纹章 ID（含升级变体），
/// 由 <see cref="PassiveEffects"/> 在换纹章、工具佩戴变化、场景变化时统一刷新。
/// </summary>
public sealed class PassiveGate
{
    private readonly IReadOnlyList<string> _crestIds;
    private string _currentCrestId = "";
    private bool _toolGateActive;
    private bool _enabled;
    private bool? _lastActive;

    public PassiveGate(string passiveKey, IEnumerable<string> crestIds, bool enabled = true)
    {
        if (string.IsNullOrWhiteSpace(passiveKey)) throw new ArgumentNullException(nameof(passiveKey));
        if (crestIds == null) throw new ArgumentNullException(nameof(crestIds));
        PassiveKey = passiveKey;
        _crestIds = crestIds.Select(x => x).ToArray();
        if (_crestIds.Count == 0) throw new ArgumentException("At least one crest id is required.", nameof(crestIds));
        _enabled = enabled;
    }

    public string PassiveKey { get; }

    public IReadOnlyList<string> CrestIds => _crestIds;

    public bool Enabled => _enabled;

    /// <summary>当前是否放行：主开关 + 工具门控（Ionia）+ 当前纹章匹配。</summary>
    public bool IsActive => _enabled && _toolGateActive && Matches(_currentCrestId);

    /// <summary>门控翻转时发布（false = 被动应清空临时状态；true = 被动重新可用）。</summary>
    public event Action<bool>? ActiveChanged;

    public void Update(string currentCrestId, bool toolGateActive)
    {
        _currentCrestId = currentCrestId ?? "";
        _toolGateActive = toolGateActive;
        Refresh();
    }

    public void SetEnabled(bool enabled)
    {
        if (_enabled == enabled) return;
        _enabled = enabled;
        Refresh();
    }

    private bool Matches(string crestId) =>
        _crestIds.Any(id => string.Equals(id, crestId, StringComparison.OrdinalIgnoreCase));

    private void Refresh()
    {
        var active = IsActive;
        if (_lastActive == active) return;
        _lastActive = active;
        ActiveChanged?.Invoke(active);
    }
}
