using System;
using System.Collections.Generic;
using System.Linq;

namespace CrestsEvolve.Core.Charms;

/// <summary>
/// 护符增强上下文：离开纹章时 Revert 用，临时等级投影不写永久存档（SYS-CHARM-004）。
/// </summary>
public interface ICharmEnhancementContext
{
    bool IsEnhanced { get; set; }
    int TemporaryLevelOffset { get; set; }
}

public sealed class CharmEnhancementContext : ICharmEnhancementContext
{
    public bool IsEnhanced { get; set; }
    public int TemporaryLevelOffset { get; set; }
}

/// <summary>
/// 单个护符的增强行为（按护符 ID 注册，框架只负责注册/激活/恢复）。
/// </summary>
public interface ICharmEnhancement
{
    string CharmId { get; }
    void Apply(ICharmEnhancementContext context);
    void Revert(ICharmEnhancementContext context);
}

/// <summary>
/// 护符增强注册表：护符 ID → 处理器；激活时 Apply，离开纹章时 Revert 全部。
/// </summary>
public sealed class CharmEnhancementRegistry
{
    private readonly Dictionary<string, ICharmEnhancement> _enhancements = new(StringComparer.Ordinal);
    private readonly List<string> _active = new();

    public IReadOnlyList<string> ActiveCharmIds => _active;

    public void Register(ICharmEnhancement enhancement)
    {
        if (enhancement is null) throw new ArgumentNullException(nameof(enhancement));
        if (!_enhancements.TryAdd(enhancement.CharmId, enhancement))
            throw new InvalidOperationException($"Charm enhancement already registered: {enhancement.CharmId}");
    }

    public void Register(IEnumerable<ICharmEnhancement> enhancements)
    {
        foreach (var enhancement in enhancements) Register(enhancement);
    }

    public bool IsRegistered(string charmId) => _enhancements.ContainsKey(charmId);

    public bool TryGet(string charmId, out ICharmEnhancement enhancement) =>
        _enhancements.TryGetValue(charmId, out enhancement!);

    public void Activate(string charmId, ICharmEnhancementContext context)
    {
        if (!_enhancements.TryGetValue(charmId, out var enhancement))
            throw new KeyNotFoundException($"Charm enhancement not registered: {charmId}");
        if (_active.Contains(charmId)) return;

        _active.Add(charmId);
        enhancement.Apply(context);
    }

    public void Deactivate(string charmId, ICharmEnhancementContext context)
    {
        if (!_enhancements.TryGetValue(charmId, out var enhancement)) return;
        if (!_active.Remove(charmId)) return;
        enhancement.Revert(context);
    }

    public void DeactivateAll(ICharmEnhancementContext context)
    {
        foreach (var charmId in _active.ToArray()) Deactivate(charmId, context);
    }
}
