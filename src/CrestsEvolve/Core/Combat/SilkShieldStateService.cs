using System;

namespace CrestsEvolve.Core.Combat;

/// <summary>
/// 丝线护盾激活状态（MOT 模块在未来填充阶段调用 SetActive）。
/// 纯横向阶段默认关闭，游戏内行为保持原版。
/// </summary>
public sealed class SilkShieldStateService
{
    private string? _source;

    public bool IsActive { get; private set; }
    public string? Source => _source;

    public void SetActive(bool active, string source)
    {
        if (active && string.IsNullOrWhiteSpace(source))
            throw new ArgumentException("Source is required when activating.", nameof(source));
        IsActive = active;
        _source = active ? source : null;
    }
}
