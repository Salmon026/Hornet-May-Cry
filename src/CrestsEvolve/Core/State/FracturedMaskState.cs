using System;

namespace CrestsEvolve.Core.State;

/// <summary>
/// 碎面甲 6/6 充能：初始 = 有效工具等级（1/2/3）；破碎时充能 >0 则 -1 并请求修复；
/// 白槽击败敌人 +1（上限 6）；坐椅/佩戴恢复初始值。
/// </summary>
public sealed class FracturedMaskState
{
    public const int Initial = 3;

    private readonly int _max;

    public FracturedMaskState(int max = 6)
    {
        if (max <= 0) throw new ArgumentOutOfRangeException(nameof(max));
        _max = max;
    }

    public int Charges { get; private set; }
    public int Max => _max;

    public void SetInitial(int level) =>
        Charges = Math.Min(Initial, _max);

    public bool OnBreak()
    {
        if (Charges <= 1)
        {
            Charges = 0;
            return false;
        }
        Charges--;
        return true;
    }

    public void OnEnemyKilledInWhiteSlot() =>
        Charges = Math.Min(_max, Charges + 1);

    public void Reset() => Charges = 0;
}
