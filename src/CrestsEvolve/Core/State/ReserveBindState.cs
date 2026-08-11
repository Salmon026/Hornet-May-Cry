using System;

namespace CrestsEvolve.Core.State;

/// <summary>
/// 储备缚丝充能：上限 = 有效工具等级（1/2/3），初始充能 = 等级；
/// 免费缚丝被使用后 -1 并请求恢复；白槽击败敌人 +1（不超过当前上限）。
/// </summary>
public sealed class ReserveBindState
{
    public const int Max = 6;
    public const int Initial = 3;

    public int Charges { get; private set; }

    public void SetInitial(int level) => Charges = Initial;

    public bool OnFreeBindUsed()
    {
        if (Charges <= 0) return false;
        Charges--;
        return true;
    }

    public void OnEnemyKilledInWhiteSlot() =>
        Charges = Math.Min(Max, Charges + 1);

    public void Reset() => Charges = 0;
}
