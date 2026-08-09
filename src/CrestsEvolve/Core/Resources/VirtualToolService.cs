using System;

namespace CrestsEvolve.Core.Resources;

public sealed class VirtualToolService
{
    private readonly ResourceLedger _ledger;
    public VirtualToolService(ResourceLedger ledger) => _ledger = ledger;

    public bool TryUse(string toolId, string resource, int cost, Func<bool> invokeVanillaAction)
    {
        using var tx = _ledger.Reserve(resource, cost, $"virtual-tool:{toolId}");
        if (!tx.Success) return false;
        if (!invokeVanillaAction()) return false;
        tx.Commit();
        return true;
    }

    /// <summary>
    /// 虚拟库存路径：先扣虚拟工具，再预留资源、调用原版动作；
    /// 资源不足或动作失败/异常时归还虚拟工具，保证库存守恒。
    /// </summary>
    public bool TryUseVirtual(
        string toolId,
        VirtualToolInventory inventory,
        string resource,
        int cost,
        Func<bool> invokeVanillaAction)
    {
        if (inventory is null) throw new ArgumentNullException(nameof(inventory));
        if (!inventory.TryConsume(toolId, 1)) return false;

        try
        {
            using var tx = _ledger.Reserve(resource, cost, $"virtual-tool:{toolId}");
            if (!tx.Success)
            {
                inventory.Add(toolId, 1);
                return false;
            }

            if (!invokeVanillaAction())
            {
                inventory.Add(toolId, 1);
                return false;
            }

            tx.Commit();
            return true;
        }
        catch
        {
            inventory.Add(toolId, 1);
            throw;
        }
    }
}
