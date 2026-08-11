using System;
using HutongGames.PlayMaker;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 自定义红/绿模式下的原版蓝血/等离子化门控：
/// - AddBlueHealthQueued 重定向到 MarkedHealthService（同一 healthBlue 值 + 上限钳制）；
/// - Queue/Enter/HitMax 阻断，防止 9 格触发原版等离子化；
/// - 生质液瓶/原版 FSM 在 At Max? 被上限挡掉时，按当前纹章颜色计 1 次溢出。
/// </summary>
public static class MarkedHealthGamePatches
{
    public static Func<bool> IsCustomModeActive { get; set; } = () => false;

    public static Action<int>? RedirectAddBlueHealth { get; set; }

    /// <summary>当前自定义模式蓝血上限（野兽/女巫 8），用于覆盖原版 MAX_BLUE_HEALTH=9。</summary>
    public static Func<int>? CurrentCap { get; set; }

    /// <summary>FSM 在 At Max? 判定 healthBlue 已满并被挡掉时回调（每次 +1，按当前纹章颜色累计）。</summary>
    public static Action<int>? OnBlueHealthDiscardedAtCap { get; set; }

    public static Action<string>? Diagnostic { get; set; }

    private static bool _fsmDiscardWarned;

    public static bool AddBlueHealthQueuedPrefix()
    {
        if (!IsCustomModeActive() || RedirectAddBlueHealth == null) return true;
        RedirectAddBlueHealth(1);
        return false;
    }

    /// <summary>
    /// 自定义模式下把 Blue Health Control FSM 的 MAX_BLUE_HEALTH 读取覆盖为 CurrentCap，
    /// 使野兽/女巫 8 格封顶，且不会在 9 格触发原版等离子化判断；
    /// 同时统计“At Max? 判定已满”的原版 FSM 丢弃次数（生质液瓶路径）。
    /// </summary>
    public static bool GetConstantsValuePrefix(GetConstantsValue __instance)
    {
        if (__instance.variableName == null || __instance.storeValue == null) return true;
        if (!string.Equals(__instance.variableName.Value, "MAX_BLUE_HEALTH", StringComparison.Ordinal)) return true;
        if (!IsCustomModeActive() || CurrentCap == null) return true;

        var cap = CurrentCap();
        __instance.storeValue.SetValue(cap);
        __instance.Finish();
        TryCountFsmDiscard(__instance, cap);
        return false;
    }

    private static void TryCountFsmDiscard(GetConstantsValue instance, int cap)
    {
        try
        {
            var fsm = instance.Fsm;
            if (fsm == null || !string.Equals(fsm.ActiveStateName, "At Max?", StringComparison.Ordinal)) return;

            var playerData = HeroController.instance?.playerData;
            if (playerData == null || playerData.healthBlue < cap) return;
            if (IsPoisonFsm(fsm)) return;

            OnBlueHealthDiscardedAtCap?.Invoke(1);
            Diagnostic?.Invoke(
                $"fsm cap discard: state={fsm.ActiveStateName} healthBlue={playerData.healthBlue} cap={cap}");
        }
        catch (Exception ex)
        {
            if (!_fsmDiscardWarned)
            {
                _fsmDiscardWarned = true;
                Diagnostic?.Invoke($"fsm discard probe failed: {ex.Message}");
            }
        }
    }

    private static bool IsPoisonFsm(Fsm fsm)
    {
        var poison = fsm?.Variables?.FindFsmBool("Is Poison");
        return poison != null && poison.Value;
    }

    public static bool QueueLifeBloodStateQuickPrefix() => !IsCustomModeActive();

    public static bool EnterLifebloodStateQuickPrefix() => !IsCustomModeActive();

    public static bool HitMaxBlueHealthPrefix() => !IsCustomModeActive();
}
