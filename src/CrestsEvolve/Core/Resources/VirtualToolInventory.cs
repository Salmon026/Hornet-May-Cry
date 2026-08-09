using System;
using System.Collections.Generic;

namespace CrestsEvolve.Core.Resources;

/// <summary>
/// 虚拟工具库存：不修改原版 ToolItemManager 库存。
/// 消耗不足触发 ToolShortage，补给触发 ToolReplenishRequested（外部可监听记账/日志）。
/// </summary>
public sealed class VirtualToolInventory
{
    private readonly Dictionary<string, int> _stock = new(StringComparer.Ordinal);

    public event Action<string, int>? ToolReplenishRequested;
    public event Action<string, int>? ToolShortage;

    public int Get(string toolId) => _stock.TryGetValue(toolId, out var value) ? value : 0;

    public void Add(string toolId, int amount)
    {
        if (string.IsNullOrWhiteSpace(toolId)) throw new ArgumentException("Tool id is required.", nameof(toolId));
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (amount == 0) return;
        _stock[toolId] = Get(toolId) + amount;
    }

    public bool TryConsume(string toolId, int amount = 1)
    {
        if (string.IsNullOrWhiteSpace(toolId)) throw new ArgumentException("Tool id is required.", nameof(toolId));
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (amount == 0) return true;

        var current = Get(toolId);
        if (current < amount)
        {
            ToolShortage?.Invoke(toolId, amount - current);
            return false;
        }

        _stock[toolId] = current - amount;
        return true;
    }

    /// <summary>
    /// 补给到目标数量（虚拟补给），并发出补给请求事件。
    /// </summary>
    public bool Replenish(string toolId, int targetAmount)
    {
        if (string.IsNullOrWhiteSpace(toolId)) throw new ArgumentException("Tool id is required.", nameof(toolId));
        if (targetAmount < 0) throw new ArgumentOutOfRangeException(nameof(targetAmount));

        var current = Get(toolId);
        if (current >= targetAmount) return true;

        _stock[toolId] = targetAmount;
        ToolReplenishRequested?.Invoke(toolId, targetAmount - current);
        return true;
    }
}
