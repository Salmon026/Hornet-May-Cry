using System;

namespace CrestsEvolve.Core.Charms;

/// <summary>
/// SYS-CHARM-001/002：两个特殊护符槽（仅指定纹章拥有）。纯数据，不写存档。
/// </summary>
public sealed record CharmSlotState(string CrestId, string SlotA, string SlotB)
{
    public bool IsEmpty => string.IsNullOrWhiteSpace(SlotA) && string.IsNullOrWhiteSpace(SlotB);
}

public sealed class SpecialCharmSlots
{
    private string? _slotA;
    private string? _slotB;

    public CharmSlotState Current { get; private set; } = new("none", "", "");

    public void Set(string crestId, string? slotA, string? slotB)
    {
        if (string.IsNullOrWhiteSpace(crestId)) throw new ArgumentException("CrestId is required.", nameof(crestId));
        _slotA = string.IsNullOrWhiteSpace(slotA) ? null : slotA;
        _slotB = string.IsNullOrWhiteSpace(slotB) ? null : slotB;
        Current = new CharmSlotState(crestId, _slotA ?? "", _slotB ?? "");
    }

    public void Clear() => Set("none", null, null);
}

/// <summary>
/// 临时护符等级投影（SYS-CHARM-004）：只投影，不永久修改存档。
/// </summary>
public interface ITemporaryCharmLevelProjection
{
    int CurrentOffset { get; }
    void SetOffset(int offset, string source);
}

public sealed class InMemoryCharmLevelProjection : ITemporaryCharmLevelProjection
{
    public int CurrentOffset { get; private set; }
    public string? Source { get; private set; }

    public void SetOffset(int offset, string source)
    {
        CurrentOffset = Math.Max(0, offset);
        Source = source;
    }
}
