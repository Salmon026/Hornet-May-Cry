using System;

namespace CrestsEvolve.Core.Resources;

/// <summary>
/// 念珠弹夹事务（ARC-034）：装填从账本扣念珠，卸载全额归还，保证念珠守恒。
/// </summary>
public sealed class Magazine
{
    private readonly ResourceLedger _ledger;
    private readonly string _beadResource;
    private readonly int _capacity;

    public Magazine(ResourceLedger ledger, string beadResource, int capacity)
    {
        _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
        _beadResource = beadResource ?? throw new ArgumentNullException(nameof(beadResource));
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        _capacity = capacity;
    }

    public int Capacity => _capacity;
    public int Loaded { get; private set; }

    public bool TryLoad()
    {
        var needed = _capacity - Loaded;
        if (needed <= 0) return true;

        using var transaction = _ledger.Reserve(_beadResource, needed, "magazine:load");
        if (!transaction.Success) return false;
        Loaded = _capacity;
        transaction.Commit();
        return true;
    }

    public bool TryConsume(int amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (amount > Loaded) return false;
        Loaded -= amount;
        return true;
    }

    /// <summary>
    /// 卸载弹夹：剩余念珠全额归还账本（切换形态前调用，保证守恒）。
    /// </summary>
    public void Unload()
    {
        if (Loaded <= 0) return;
        _ledger.Set(_beadResource, _ledger.Get(_beadResource) + Loaded);
        Loaded = 0;
    }
}
